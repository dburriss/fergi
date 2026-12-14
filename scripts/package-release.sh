#!/usr/bin/env bash
# Builds the Native AOT `fergi` binaries (AotAnywhere cross-compiles every target from this one machine) and packs each
# as a release asset: fergi-<version>-<rid>.tar.gz (linux, osx) or .zip (win), plus SHA256SUMS in the output folder.
# Used by .github/workflows/publish-gh.yml and runnable locally (bash 3.2).
#
#   scripts/package-release.sh <version> <outdir> [rid ...]     default rids: every release target
#
# macOS binaries: osx-arm64 is ad-hoc signed by the linker (arm64 will not run unsigned code); osx-x64 is unsigned, which
# Intel Macs run. Neither is notarized (DECISIONS.md). Reference: docs/how-to/use-the-cli.md

set -euo pipefail

root="$(cd "$(dirname "$0")/.." && pwd)"
version="${1:?usage: package-release.sh <version> <outdir> [rid ...]}"
out="${2:?usage: package-release.sh <version> <outdir> [rid ...]}"
shift 2
if [ "$#" -gt 0 ]; then rids=("$@"); else rids=(linux-x64 linux-arm64 osx-arm64 osx-x64 win-x64 win-arm64); fi

mkdir -p "$out"
out="$(cd "$out" && pwd)"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

for rid in "${rids[@]}"; do
  echo "::group::publish $rid"
  dotnet publish "$root/src/Fergi.Cli/Fergi.Cli.fsproj" -c Release -r "$rid" -p:FergiAot=true -o "$work/$rid"
  echo "::endgroup::"

  asset="fergi-$version-$rid"
  stage="$work/stage-$rid"
  mkdir -p "$stage"
  case "$rid" in
    win-*)
      cp "$work/$rid/Fergi.Cli.exe" "$stage/fergi.exe"
      (cd "$stage" && zip -q -X "$out/$asset.zip" fergi.exe)
      ;;
    *)
      cp "$work/$rid/Fergi.Cli" "$stage/fergi"
      chmod 755 "$stage/fergi"
      (cd "$stage" && tar -czf "$out/$asset.tar.gz" fergi)
      ;;
  esac
done

cd "$out"
if command -v sha256sum >/dev/null 2>&1; then sum() { sha256sum "$@"; }; else sum() { shasum -a 256 "$@"; }; fi
sum fergi-"$version"-* > SHA256SUMS
cat SHA256SUMS
