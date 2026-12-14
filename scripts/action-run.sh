#!/usr/bin/env bash
# The run step of the GitHub Action (action.yml): builds the `fergi` command line from the action inputs and runs it.
# Kept as a script so it can be run and checked locally. Works in bash 3.2 (macOS runners): no mapfile, no globstar.
#
# Reads these environment variables (set by action.yml from the action inputs):
#   FERGI_MAPPING_VERSION   the `version:` added to an inline mapping that has none
#   FERGI_MAPPING           inline mapping YAML        } exactly one of the two
#   FERGI_MAPPING_FILE      path to a mapping file     }
#   FERGI_INPUTS            lines of [name=]file       -> -i
#   FERGI_INPUT_LISTS       lines of name=file-or-glob -> -l
#   FERGI_FOR_EACH          lines of globs; one run per matched file
#   FERGI_FOR_EACH_INPUT    the mapping input each matched file binds to
#   FERGI_OUTPUT            output file; with FERGI_FOR_EACH a template that must contain {name} ({dir} is optional)
#   FERGI_DRY_RUN           "true" passes --dry-run
# Run it from the working directory. Writes `output-path` and `output-paths` to $GITHUB_OUTPUT when that is set.
# Reference: docs/reference/github-action.md

set -euo pipefail
export LC_ALL=C
# bash 5.2 treats & in a replacement as the matched text; file names may contain it.
shopt -u patsub_replacement 2>/dev/null || true

die() { echo "::error::$*" >&2; exit 1; }

trim() {
  local s="$1"
  s="${s#"${s%%[![:space:]]*}"}"
  s="${s%"${s##*[![:space:]]}"}"
  printf '%s' "$s"
}

# The working directory as the runner writes it: C:/... under Git Bash on Windows (pwd -W), else $PWD.
cwd="$(pwd -W 2>/dev/null || pwd)"

absolute() {
  local p="${1#./}"
  case "$p" in
    /* | ?:*) printf '%s' "$p" ;;
    *) printf '%s/%s' "$cwd" "$p" ;;
  esac
}

mapping="${FERGI_MAPPING:-}"
mapping_file="${FERGI_MAPPING_FILE:-}"
for_each="${FERGI_FOR_EACH:-}"
for_each_input="$(trim "${FERGI_FOR_EACH_INPUT:-}")"
output="$(trim "${FERGI_OUTPUT:-}")"
dry_run="${FERGI_DRY_RUN:-false}"
github_output="${GITHUB_OUTPUT:-/dev/null}"

[ -n "$output" ] || die "output is required"
if [ -n "$(trim "$mapping")" ] && [ -n "$mapping_file" ]; then
  die "set either mapping or mapping-file, not both"
fi
if [ -z "$(trim "$mapping")" ] && [ -z "$mapping_file" ]; then
  die "set mapping (inline YAML) or mapping-file"
fi
if [ -n "$(trim "$for_each")" ]; then
  [ -n "$for_each_input" ] || die "for-each needs for-each-input (the mapping input each matched file binds to)"
  case "$output" in
    *"{name}"*) ;;
    *) die "with for-each, output must contain {name} (or every run would write the same file): $output" ;;
  esac
elif [ -n "$for_each_input" ]; then
  die "for-each-input is set but for-each is not"
fi

# The mapping: a file as given, or inline YAML written to a temp file. The version line goes after the user's YAML so
# the line numbers in errors still match what they wrote. A mapping that sets its own version keeps it.
if [ -n "$mapping_file" ]; then
  mapping_path="$mapping_file"
else
  [ -n "${FERGI_MAPPING_VERSION:-}" ] || die "FERGI_MAPPING_VERSION is not set"
  tmp_dir="${RUNNER_TEMP:-${TMPDIR:-/tmp}}"
  if command -v cygpath >/dev/null 2>&1; then tmp_dir="$(cygpath -u "$tmp_dir")"; fi
  mapping_path="$(mktemp "$tmp_dir/fergi-mapping.XXXXXX")"
  mv "$mapping_path" "$mapping_path.yaml"
  mapping_path="$mapping_path.yaml"
  printf '%s\n' "$mapping" > "$mapping_path"
  if ! grep -Eq '^version[[:space:]]*:' "$mapping_path"; then
    printf 'version: %s\n' "$FERGI_MAPPING_VERSION" >> "$mapping_path"
  fi
fi

# Shared arguments: -i and -l lines. Globs in -l are left for the CLI to expand.
shared=()
while IFS= read -r line; do
  line="$(trim "$line")"
  [ -n "$line" ] && shared+=(-i "$line")
done <<< "${FERGI_INPUTS:-}"
while IFS= read -r line; do
  line="$(trim "$line")"
  [ -n "$line" ] && shared+=(-l "$line")
done <<< "${FERGI_INPUT_LISTS:-}"

extra=()
[ "$dry_run" = "true" ] && extra+=(--dry-run)

write_outputs() {
  # $@: the paths written (none for a dry run)
  local first="${1:-}"
  {
    if [ -z "$for_each" ]; then echo "output-path=$first"; fi
    echo "output-paths<<FERGI_EOF"
    if [ "$#" -gt 0 ]; then printf '%s\n' "$@"; fi
    echo "FERGI_EOF"
  } >> "$github_output"
}

fergi validate "$mapping_path"

if [ -z "$(trim "$for_each")" ]; then
  fergi run "$mapping_path" ${shared[@]+"${shared[@]}"} -o "$output" ${extra[@]+"${extra[@]}"}
  if [ "$dry_run" = "true" ]; then write_outputs; else write_outputs "$(absolute "$output")"; fi
  exit 0
fi

# for-each: expand the globs here (sorted, files only, no duplicates; no match is an error, as in the CLI).
files=()
while IFS= read -r pattern; do
  pattern="$(trim "$pattern")"
  [ -n "$pattern" ] || continue
  matched=0
  old_ifs="$IFS"; IFS=
  # shellcheck disable=SC2231  # the unquoted expansion is the glob
  for f in $pattern; do
    [ -f "$f" ] || continue
    matched=1
    f="${f#./}"
    seen=0
    for existing in ${files[@]+"${files[@]}"}; do
      [ "$existing" = "$f" ] && seen=1
    done
    [ "$seen" = 1 ] || files+=("$f")
  done
  IFS="$old_ifs"
  [ "$matched" = 1 ] || die "for-each: no file matches $pattern"
done <<< "$for_each"

# Output paths, all computed before the first run so a collision fails up front.
outs=()
for f in "${files[@]}"; do
  base="${f##*/}"
  name="${base%.*}"
  case "$f" in */*) dir="${f%/*}" ;; *) dir="" ;; esac
  o="${output//\{name\}/$name}"
  o="${o//\{dir\}/$dir}"
  while case "$o" in *//*) true ;; *) false ;; esac; do o="${o//\/\//\/}"; done
  outs+=("$o")
done
dupes="$(printf '%s\n' "${outs[@]}" | sort | uniq -d)"
if [ -n "$dupes" ]; then
  die "for-each: more than one file would write the same output (use {dir} in output to keep folders apart): $(echo "$dupes" | tr '\n' ' ')"
fi

# One run per file; keep going after a failure so every bad file is reported, then fail at the end.
failed=()
written=()
i=0
for f in "${files[@]}"; do
  o="${outs[$i]}"
  i=$((i + 1))
  echo "::group::fergi run $f -> $o"
  if fergi run "$mapping_path" ${shared[@]+"${shared[@]}"} -i "$for_each_input=$f" -o "$o" ${extra[@]+"${extra[@]}"}; then
    [ "$dry_run" = "true" ] || written+=("$(absolute "$o")")
  else
    failed+=("$f")
  fi
  echo "::endgroup::"
done

write_outputs ${written[@]+"${written[@]}"}

echo "for-each: ${#files[@]} file(s), ${#failed[@]} failed"
if [ "${#failed[@]}" -gt 0 ]; then
  die "fergi failed for: ${failed[*]}"
fi
