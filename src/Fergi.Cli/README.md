# Fergi.Tool

`fergi` is a command line for mapping and transforming YAML and JSON documents. Describe the transformation in a
mapping file, point it at your input files, and it merges, edits and reshapes them into one output file.

Experimental: it ships as a pre-release, so the flags and the mapping format can still change.

## Install

Needs the .NET 10 runtime or newer.

```
dotnet tool install --global Fergi.Tool --prerelease
fergi --version
```

Update with `dotnet tool update --global Fergi.Tool --prerelease`.

No .NET? Each [GitHub release](https://github.com/dburriss/fergi/releases) has Native AOT binaries for Linux,
macOS and Windows, and the repository has a [GitHub Action](https://github.com/dburriss/fergi/blob/main/docs/how-to/use-the-github-action.md) that runs a mapping in a workflow.

## Quick start

A mapping file lists the input names it uses and the rules to apply, top to bottom.

`mapping.yaml`:

```yaml
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]                              # merge both documents, later wins
  - copy: { from: "service:/name", to: /metadata/name }  # read /name from the "service" input
  - defaultTo: { to: /kind, value: service }           # set /kind only if it is missing
```

`org.yaml`:

```yaml
owner: platform
replicas: 2
```

`billing.yaml`:

```yaml
name: billing
```

Check the mapping, then run it:

```
fergi validate mapping.yaml
fergi run mapping.yaml -i org.yaml -i service=billing.yaml -o deploy/billing.yaml
```

`deploy/billing.yaml` now contains:

```yaml
owner: platform
replicas: 2
name: billing
metadata:
  name: billing
kind: service
```

## Commands

```
fergi validate mapping.yaml
fergi run mapping.yaml [-i [name=]file]... [-l name=file]... -o file [--dry-run]
fergi --version
fergi completion bash
```

- `-i [name=]file` binds one input. Without `name=` the name is the file name without its extension, so
  `org.yaml` binds `org`.
- `-l name=file` adds a file to a list input; repeat it, or use a glob such as `-l "repos=repos/*/service.yaml"`.
  Globs are expanded by `fergi` and sorted by path.
- `-o file` is the single output. It is written only when the whole run succeeds. The format follows the
  extension (`.yaml`, `.yml` or `.json`), and inputs may mix formats.
- `--dry-run` prints the changes against the current output and writes nothing.
- `--help` works on every command.

Errors go to stderr as `file:line:col: code: message`. Exit codes: `0` ok, `1` validation or run errors,
`2` usage.

## Learn more

- [CLI reference](https://github.com/dburriss/fergi/blob/main/docs/reference/cli.md)
- [How to run a mapping from the command line](https://github.com/dburriss/fergi/blob/main/docs/how-to/use-the-cli.md)
- [Mapping file JSON Schema](https://github.com/dburriss/fergi/blob/main/docs/mapping.schema.json) for editor completion and validation
- [Example mappings and data](https://github.com/dburriss/fergi/tree/main/examples/data)
- [Using Fergi as an F# library](https://github.com/dburriss/fergi#readme) (package `Fergi`)

MIT licensed. Source and issues: [github.com/dburriss/fergi](https://github.com/dburriss/fergi).
