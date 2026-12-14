#!/usr/bin/env bash
# The install step of the GitHub Action (action.yml): downloads the Native AOT `fergi` release asset for this runner,
# checks it against the release's SHA256SUMS and puts it on PATH. Works in bash 3.2 (macOS) and Git Bash (Windows).
#
# Reads these environment variables:
#   FERGI_TOOL_VERSION       the version to install, e.g. 0.2.0 (the release tag is v0.2.0)
#   RUNNER_OS, RUNNER_ARCH   set by GitHub Actions: Linux|macOS|Windows, X64|ARM64
#   RUNNER_TEMP              where the binary goes, in fergi-bin (default: $TMPDIR or /tmp)
#   FERGI_RELEASE_BASE_URL   optional: where the assets are (default: this repo's release for the tag). For local
#                            tests, a file:// folder made by scripts/package-release.sh.
#   FERGI_INSTALL_DIR        optional: install folder (default: $RUNNER_TEMP/fergi-bin)
# Appends the folder to $GITHUB_PATH when that is set. Reference: docs/reference/github-action.md

set -euo pipefail

die() { echo "::error::$*" >&2; exit 1; }

version="${FERGI_TOOL_VERSION:-}"
[ -n "$version" ] || die "FERGI_TOOL_VERSION is not set"
base="${FERGI_RELEASE_BASE_URL:-https://github.com/dburriss/fergi/releases/download/v$version}"
dir="${FERGI_INSTALL_DIR:-${RUNNER_TEMP:-${TMPDIR:-/tmp}}/fergi-bin}"

case "${RUNNER_OS:-}/${RUNNER_ARCH:-}" in
  Linux/X64) rid=linux-x64 ;;
  Linux/ARM64) rid=linux-arm64 ;;
  macOS/ARM64) rid=osx-arm64 ;;
  macOS/X64) rid=osx-x64 ;;
  Windows/X64) rid=win-x64 ;;
  Windows/ARM64) rid=win-arm64 ;;
  *) die "no fergi binary for runner ${RUNNER_OS:-?}/${RUNNER_ARCH:-?} (Linux, macOS and Windows on X64 or ARM64)" ;;
esac
case "$rid" in
  win-*) asset="fergi-$version-$rid.zip" ;;
  *) asset="fergi-$version-$rid.tar.gz" ;;
esac

if command -v sha256sum >/dev/null 2>&1; then
  sha256() { sha256sum "$1" | cut -d' ' -f1; }
else
  sha256() { shasum -a 256 "$1" | cut -d' ' -f1; }
fi

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT

fetch() { curl -fsSL --retry 3 --retry-delay 2 -o "$2" "$1" || die "could not download $1 (is $version a released fergi version with binaries?)"; }
fetch "$base/$asset" "$work/$asset"
fetch "$base/SHA256SUMS" "$work/SHA256SUMS"

# SHA256SUMS lines are "<hash>  <file>" ("<hash> *<file>" in binary mode).
expected="$(awk -v f="$asset" '{n=$2; sub(/^\*/, "", n); if (n == f) print $1}' "$work/SHA256SUMS")"
[ -n "$expected" ] || die "$asset is not listed in SHA256SUMS"
actual="$(sha256 "$work/$asset")"
[ "$expected" = "$actual" ] || die "checksum mismatch for $asset: expected $expected, got $actual"
echo "verified $asset ($actual)"

mkdir -p "$dir"
case "$asset" in
  *.zip)
    if command -v unzip >/dev/null 2>&1; then
      unzip -q -o "$work/$asset" -d "$dir"
    else
      powershell -NoProfile -Command "Expand-Archive -Force -Path '$(cygpath -w "$work/$asset")' -DestinationPath '$(cygpath -w "$dir")'"
    fi
    ;;
  *) tar -xzf "$work/$asset" -C "$dir" ;;
esac

bin="$dir/fergi"
case "$rid" in win-*) bin="$dir/fergi.exe" ;; esac
[ -f "$bin" ] || die "$asset did not contain $(basename "$bin")"
chmod +x "$bin"

path_entry="$dir"
if command -v cygpath >/dev/null 2>&1; then path_entry="$(cygpath -w "$dir")"; fi
if [ -n "${GITHUB_PATH:-}" ]; then echo "$path_entry" >> "$GITHUB_PATH"; fi
"$bin" --version | head -1
