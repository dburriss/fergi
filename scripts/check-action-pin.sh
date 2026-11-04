#!/usr/bin/env bash
# Checks the versions pinned in action.yml: FERGI_TOOL_VERSION must be published on nuget.org (the action installs it
# from there) and FERGI_MAPPING_VERSION must be the `version` const in docs/mapping.schema.json (the line the action
# adds to inline mappings). Needs network. Changing either pin is a deliberate release step (DECISIONS.md).
#
#   scripts/check-action-pin.sh

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

pin() { grep -E "^[[:space:]]+$1:" action.yml | head -1 | sed -E 's/^[^:]+:[[:space:]]*//; s/"//g; s/[[:space:]]+$//'; }

tool="$(pin FERGI_TOOL_VERSION)"
mapping="$(pin FERGI_MAPPING_VERSION)"
[ -n "$tool" ] && [ -n "$mapping" ] || { echo "could not read the pins from action.yml" >&2; exit 1; }

index="$(curl -fsS "https://api.nuget.org/v3-flatcontainer/fergi.tool/index.json")"
lower="$(printf '%s' "$tool" | tr '[:upper:]' '[:lower:]')"
if ! printf '%s' "$index" | tr '[:upper:]' '[:lower:]' | grep -Fq "\"$lower\""; then
  echo "FERGI_TOOL_VERSION $tool is not on nuget.org (Fergi.Tool). Publish it first, then bump the pin." >&2
  exit 1
fi

schema="$(grep -E '"version"[[:space:]]*:[[:space:]]*\{[[:space:]]*"const"' docs/mapping.schema.json | sed -E 's/.*"const"[[:space:]]*:[[:space:]]*([0-9]+).*/\1/')"
if [ "$schema" != "$mapping" ]; then
  echo "FERGI_MAPPING_VERSION $mapping does not match the schema's version const ($schema)." >&2
  exit 1
fi

echo "ok: Fergi.Tool $tool is on nuget.org; mapping version $mapping matches the schema"
