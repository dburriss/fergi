#!/usr/bin/env bash
# Checks the versions pinned in action.yml: FERGI_TOOL_VERSION must have its Native AOT binaries on the GitHub Release
# (the action downloads them: every platform in action-install.sh, listed in the release's SHA256SUMS), and
# FERGI_MAPPING_VERSION must be the `version` const in docs/mapping.schema.json (the line the action adds to inline
# mappings). Needs network. Changing either pin is a deliberate release step (DECISIONS.md).
#
#   scripts/check-action-pin.sh

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
cd "$root"

pin() { grep -E "^[[:space:]]+$1:" action.yml | head -1 | sed -E 's/^[^:]+:[[:space:]]*//; s/"//g; s/[[:space:]]+$//'; }

tool="$(pin FERGI_TOOL_VERSION)"
mapping="$(pin FERGI_MAPPING_VERSION)"
[ -n "$tool" ] && [ -n "$mapping" ] || { echo "could not read the pins from action.yml" >&2; exit 1; }

sums_url="https://github.com/dburriss/fergi/releases/download/v$tool/SHA256SUMS"
if ! sums="$(curl -fsSL --retry 2 "$sums_url")"; then
  echo "FERGI_TOOL_VERSION $tool has no release assets ($sums_url). Release it first (tag v$tool), then bump the pin." >&2
  exit 1
fi
for rid in linux-x64 linux-arm64 osx-x64 osx-arm64 win-x64 win-arm64; do
  if ! printf '%s\n' "$sums" | grep -Eq "fergi-$tool-$rid\.(tar\.gz|zip)\$"; then
    echo "The v$tool release has no fergi-$tool-$rid asset in SHA256SUMS." >&2
    exit 1
  fi
done

schema="$(grep -E '"version"[[:space:]]*:[[:space:]]*\{[[:space:]]*"const"' docs/mapping.schema.json | sed -E 's/.*"const"[[:space:]]*:[[:space:]]*([0-9]+).*/\1/')"
if [ "$schema" != "$mapping" ]; then
  echo "FERGI_MAPPING_VERSION $mapping does not match the schema's version const ($schema)." >&2
  exit 1
fi

echo "ok: the v$tool release has binaries for every platform; mapping version $mapping matches the schema"
