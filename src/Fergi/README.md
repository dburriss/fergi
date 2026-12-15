# Fergi

Mapping and transformation for YAML and JSON documents, as an F# library. Describe the transformation as rules,
name the files, and Fergi merges, edits and reshapes them into one output document.

Experimental: it ships as a pre-release, so the API and the mapping format can still change.

Fergi is pure. It never reads or writes a file: you pass in a loader that parses a file name into a document,
and you write the result yourself. It also compiles to JavaScript and Python through Fable.

## Install

```
dotnet add package Fergi --prerelease
dotnet add package Fnode.Yaml      # parsers and printers; add Fnode.Json for JSON
```

Fergi targets `netstandard2.0` and `net10.0`. If you only want to run mappings from a terminal, install the
[`Fergi.Tool`](https://www.nuget.org/packages/Fergi.Tool) command line instead.

## Example

Merge an org-wide defaults file with one service file, and add a few fields.

`defaults/org.yaml`:

```yaml
owner: platform
replicas: 2
```

`svc/billing.yaml`:

```yaml
name: billing
```

```fsharp
open Fnode
open Fergi

// 1. Describe the transformation. Rules run top to bottom; nothing is read yet.
let built =
    mapping {
        inputs [ "org"; "service" ]                 // the names the rules refer to
        layer [ "org"; "service" ]                  // merge both documents, later wins
        copy "service:/name" "/metadata/name"       // read /name from the "service" input
        defaultTo "/kind" (Str "service")           // set /kind only if it is missing
    }

// 2. A loader turns a file name into a parsed document. Fergi never reads files itself.
let load (file: string) =
    Fnode.Yaml.format.Parse(System.IO.File.ReadAllText file)

// 3. Run it: name each input file, say what the output is called, and write the result yourself.
let result =
    built
    |> Result.bind (fun m ->
        Fergi.runFiles [ "org", "defaults/org.yaml"; "service", "svc/billing.yaml" ] "deploy/billing.yaml" m.Rules load)

match result with
| Ok outputs ->
    for KeyValue(file, node) in outputs do
        System.IO.File.WriteAllText(file, Fnode.Yaml.format.Print node)
| Error errs ->
    for e in errs do eprintfn "%s: %s" e.Code e.Message   // bad pointers, load, merge or rule errors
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

`Fergi.runFiles` returns the output documents keyed by the output name and writes nothing. Errors carry a code, a
message and, for files, the line and column. Nothing is returned on error, never a half-built document.

`runFiles` takes only the rules, so it drops input lists, `ensure` checks and any function you registered (such as `jsonata`). For those, build a `files { ... }`
value and call `Fergi.run mapping files load`, as described in the
[mapping reference](https://github.com/dburriss/fergi/blob/main/docs/reference/mapping.md).

## What is in the package

- `mapping { ... }`: layer, copy, rename, set, default, drop, compute and collect rules, checked when built.
- `ops { ... }` with `Patch.apply`: edit one document atomically.
- `Policy` and `Doc.layers`: merge documents, with provenance for where each value came from.
- `Fergi.run`, `Fergi.runFiles`, `Fergi.plan` (a dry run) and `Loader.ofNodes` (an in-memory loader for tests).
- `Mapping.toNode` and `Mapping.ofParsed`: read and write mappings as YAML or JSON files.

JSONata expressions are in the separate [`Fergi.Jsonata`](https://www.nuget.org/packages/Fergi.Jsonata) package (.NET only).

## Learn more

- [Your first mapping](https://github.com/dburriss/fergi/blob/main/docs/tutorials/first-mapping.md)
- [Mapping and library API reference](https://github.com/dburriss/fergi/blob/main/docs/reference/mapping.md)
- [Merge documents](https://github.com/dburriss/fergi/blob/main/docs/how-to/merge-documents.md) and [edit one document](https://github.com/dburriss/fergi/blob/main/docs/how-to/edit-a-document.md)
- [Write and read mapping files](https://github.com/dburriss/fergi/blob/main/docs/how-to/use-mapping-files.md)
- [Fable support](https://github.com/dburriss/fergi/blob/main/docs/fable.md)

MIT licensed. Source and issues: [github.com/dburriss/fergi](https://github.com/dburriss/fergi).
