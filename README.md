# fergi

Experimental mapping and transformation library for YAML and JSON documents (F#, also compiled to JS and
Python through Fable). Nothing is published as stable yet; it ships as alpha packages (`Fergi`, and the CLI
as the dotnet tool `Fergi.Tool` and as Native AOT binaries on GitHub Releases).

Fergi reads documents into one format-neutral tree (`Node`, from the `Fnode` core), merges and edits them,
and builds one output document from several inputs. It never touches the file system: you hand it a
`Loader` and write the result yourself.

## Example

Merge an org-wide defaults file with one service file, and add a few fields. The inputs:

`defaults/org.yaml`:

```yaml
owner: platform
replicas: 2
```

`svc/billing.yaml`:

```yaml
name: billing
```

In F#:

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

// 2. Bind the names to files and choose the output file name.
let f =
    files {
        input "org" "defaults/org.yaml"
        input "service" "svc/billing.yaml"
        output "deploy/billing.yaml"
    }

// 3. A loader turns a file name into a parsed document. Fergi never reads files itself.
let load (file: string) =
    Fnode.Yaml.format.Parse(System.IO.File.ReadAllText file)

// 4. Run it, then write the result yourself.
match built with
| Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message   // bad pointers in the mapping
| Ok m ->
    match Fergi.run m f load with
    | Ok outputs ->
        for KeyValue(file, node) in outputs do
            System.IO.File.WriteAllText(file, Fnode.Yaml.format.Print node)
    | Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message   // load, merge or rule errors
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

`Fergi.run` returns the output documents keyed by the output name and writes nothing. Errors carry a code, a
message and, for files, the line and column. For a step-by-step version see the
[tutorial](docs/tutorials/first-mapping.md); to do the same without code, use the
[CLI](docs/how-to/use-the-cli.md) or the
[GitHub Action](docs/how-to/use-the-github-action.md).

## Documentation

### Tutorials
- [Your first mapping](docs/tutorials/first-mapping.md)

### How-to guides
- [Install the command line](docs/how-to/install-the-cli.md)
- [Run a mapping from the command line](docs/how-to/use-the-cli.md)
- [Build one document from many files](docs/how-to/aggregate-files.md)
- [Validate a mapping](docs/how-to/validate-a-mapping.md)
- [Use JSONata expressions in a mapping](docs/how-to/use-jsonata.md)
- [Run a mapping in GitHub Actions](docs/how-to/use-the-github-action.md)
- [Map many files in GitHub Actions, one output each](docs/how-to/map-many-files-in-github-actions.md)
- [Edit one document in F#](docs/how-to/edit-a-document.md)
- [Merge documents in F#](docs/how-to/merge-documents.md)
- [Save and load a mapping file in F#](docs/how-to/use-mapping-files.md)
- [Build and test Fergi](docs/how-to/build-and-test.md)
- [Release the Fergi packages](docs/how-to/release-packages.md)
- [Release the GitHub Action](docs/how-to/release-the-github-action.md)

### Reference
- [Mapping and library API](docs/reference/mapping.md)
- [CLI](docs/reference/cli.md)
- [GitHub Action](docs/reference/github-action.md)
- [Mapping file JSON Schema](docs/mapping.schema.json)

### Explanation
- [Two ways to use Fergi](docs/explanation/two-ways-to-use-it.md)
- [ARCHITECTURE.md](ARCHITECTURE.md): how the pieces fit and the rules they follow
- [DECISIONS.md](DECISIONS.md): larger decisions and the alternatives rejected
- [Fable support](docs/fable.md) and [JSONata across runtimes](docs/jsonata.md)
- [Spike findings](docs/fergi-spike.md)

### Project
- [benchmarks/README.md](benchmarks/README.md): BenchmarkDotNet suites for parsing, mapping, files and the CLI
- [STATUS.md](STATUS.md): current state and what is next
- [CHANGELOG.md](CHANGELOG.md)

## Packages

- `Fnode.Core`, `Fnode.Yaml`, `Fnode.Json` (NuGet, from [dburriss/fnode](https://github.com/dburriss/fnode)): the tree, JSON-Pointer `Path`, `Error`, `Format` and the format adapters.
- `src/Fergi`: selectors, merge, patch, mappings and the computation expressions.
- `src/Fergi.Jsonata`: optional JSONata expressions (.NET only, a spike).
- `src/Fergi.Cli`: the `fergi` command.
- `action.yml`: the GitHub Action that runs a mapping in a workflow.

## Performance

`benchmarks/Fergi.Benchmarks` has BenchmarkDotNet suites for the document parsers, the mapping engine, mappings
over files and the CLI (in process and as a cold process). On an Apple M5 Pro a mapping over two small documents
runs in about 16 µs in memory and about 85 µs from files; a `fergi run` process takes about 135 ms, nearly all of
it process start. Run them with `dotnet run -c Release --project benchmarks/Fergi.Benchmarks`; details and a
full sample are in [benchmarks/README.md](benchmarks/README.md).
