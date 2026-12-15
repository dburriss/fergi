# GitHub Action reference

`action.yml` at the root of this repo. A composite action: it downloads the Native AOT `fergi` binary for the runner
(`scripts/action-install.sh`), then runs `scripts/action-run.sh`, which builds the [CLI](cli.md) call from the inputs.

To use it, see [how to run a mapping in GitHub Actions](../how-to/use-the-github-action.md).

```yaml
- uses: dburriss/fergi@v1
```

## Inputs

| Input | Default | Meaning |
|---|---|---|
| `mapping` | | The mapping as inline YAML. `version:` is added when the YAML has none. |
| `mapping-file` | | Path to a mapping file (`.yaml`, `.yml`, `.json`). |
| `working-directory` | `.` | The folder the mapping runs in. The mapping file, inputs and output are relative to it. |
| `inputs` | | Single-file inputs, one `[name=]file` per line. Each becomes `-i`. |
| `input-lists` | | List inputs, one `name=file-or-glob` per line. Each becomes `-l`; globs are expanded and sorted by path. |
| `for-each` | | Globs, one per line. The mapping runs once per matched file. |
| `for-each-input` | | The mapping input that each file matched by `for-each` binds to. Required with `for-each`. |
| `output` | | Required. The output file; its extension sets the format. With `for-each`, a template (below). |
| `dry-run` | `false` | `true` passes `--dry-run`: print the changes, write nothing. |

Set exactly one of `mapping` and `mapping-file`. `for-each` and `for-each-input` go together.

## Outputs

| Output | Meaning |
|---|---|
| `output-path` | Absolute path of the file written. Empty with `for-each` and with `dry-run`. |
| `output-paths` | Absolute paths of every file written, one per line. Empty with `dry-run`. |

## `for-each`

- The globs are expanded by the action: `*` and `?` in any path segment, sorted by path, files only, duplicates
  removed. `**` is not supported. A glob with no match is an error.
- Each matched file is passed as `-i <for-each-input>=<file>`. `inputs` and `input-lists` are passed to every run.
- The `output` template replaces `{name}` with the file name without its extension and `{dir}` with the matched
  file's folder as written (relative to `working-directory`; empty for a file in it). `{name}` is required.
  Output folders are created.
- All output paths are computed first. Two files with the same output path are an error before any run.
- Every file is run even if one fails. The step fails at the end and names the files that failed. Outputs of the
  files that succeeded stay on disk and are listed in `output-paths`.

## Errors

The step fails, with an annotation, when: both or neither of `mapping` and `mapping-file` are set; `output` is
empty; `for-each` is set without `for-each-input` (or the reverse); the `for-each` output has no `{name}`; a glob
matches nothing; two files share an output path; or `fergi` exits non-zero (1 for validation or run errors, 2 for
usage; see the [CLI reference](cli.md)).

## Versions

Each release of the action pins the `fergi` version it downloads (`FERGI_TOOL_VERSION` in `action.yml`) and the
mapping `version:` it adds to inline mappings (`FERGI_MAPPING_VERSION`). Neither is an input. Changing either is a
deliberate release step; a change of the mapping version is a new major version of the action. See
[the decision](../../DECISIONS.md) and [how the action is released](../../CONTRIBUTING.md#release-the-github-action).

## Platforms

| Runner | Asset downloaded |
|---|---|
| Linux x64 / arm64 | `fergi-<version>-linux-x64.tar.gz` / `linux-arm64` |
| macOS arm64 / x64 | `fergi-<version>-osx-arm64.tar.gz` / `osx-x64` |
| Windows x64 / arm64 | `fergi-<version>-win-x64.zip` / `win-arm64` |

The assets are on the GitHub Release for the tag `v<version>`, next to a `SHA256SUMS` file; the install step fails if
the asset is missing or its checksum differs. Nothing else is installed, so no .NET is needed. The scripts run in bash
3.2 (macOS) and Git Bash (Windows). `action-test.yml` runs the action on Ubuntu (x64 and arm64), macOS and Windows.
The musl (Alpine) builds are not released.
