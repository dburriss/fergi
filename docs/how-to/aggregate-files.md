# How to build one document from many files

Use this when you have a variable number of similar files, such as one `service.yaml` per repo, and want one
document with an entry per file, such as a catalog. A mapping declares an input list for the files, and a `collect`
rule (`each` in F#) builds one entry from each file.

The example reads three service files and writes `catalog.yaml`.

## Steps

1. Have the input files. `repos/auth/service.yaml`:

   ```yaml
   name: auth
   owner: identity
   ```

   `repos/billing/service.yaml`:

   ```yaml
   name: billing
   owner: finance
   ```

   `repos/search/service.yaml`:

   ```yaml
   name: search
   owner: discovery
   ```

2. Write the mapping, `mappings/catalog.yaml`. `inputLists` declares the list `services`. The `collect` rule runs
   its `entry` rules once per file, reading from that file with `services:/...`, and puts the entries in an array at
   `/services`, sorted by `/name`:

   ```yaml
   version: 1
   inputs: []
   inputLists: [services]
   rules:
     - set: { to: /kind, value: catalog }
     - collect:
         input: services
         into: /services
         sortBy: /name
         entry:
           - copy: { from: "services:/name", to: /name }
           - copy: { from: "services:/owner", to: /owner }
           - compute: { to: /title, fn: upper, args: [ { from: "services:/name" } ] }
   ```

3. Run it. `-l services=...` adds files to the list. Quote a glob so `fergi` expands it (sorted by path) rather than
   the shell:

   ```
   fergi run mappings/catalog.yaml -l 'services=repos/*/service.yaml' -o catalog.yaml
   ```

   ```
   services <- repos/auth/service.yaml, repos/billing/service.yaml, repos/search/service.yaml
   wrote catalog.yaml
   ```

   You can also repeat `-l` with one file each; the order you give is kept.

4. Read the output, `catalog.yaml`:

   ```yaml
   kind: catalog
   services:
     -
       name: auth
       owner: identity
       title: AUTH
     -
       name: billing
       owner: finance
       title: BILLING
     -
       name: search
       owner: discovery
       title: SEARCH
   ```

Without `sortBy`, the entries follow the order of the files. A `sortBy` field must be present in every entry.

## The same mapping in F#

The `mapping` CE has the same rules: `inputList` declares the list, `each` is `collect`, and the function `r` passed
to it turns a pointer into one that reads from the current file (`r "/name"` is `services:/name`). `sortBy` orders
the entries of the `each` just above it. You list the files yourself; Fergi does not read directories.

```fsharp
open Fnode
open Fergi

let catalog =
    mapping {
        inputList "services"
        set "/kind" (Str "catalog")
        each "services" "/services" (fun r ->
            entry {
                copy (r "/name") "/name"
                copy (r "/owner") "/owner"
                compute "/title" "upper" [ Ptr(r "/name") ]
            })
        sortBy "/name"
    }

let serviceFiles =
    System.IO.Directory.GetFiles("repos", "service.yaml", System.IO.SearchOption.AllDirectories)
    |> Array.sort
    |> List.ofArray

let f =
    files {
        inputList "services" serviceFiles
        output "catalog.yaml"
    }

let load (file: string) = Fnode.Yaml.format.Parse(System.IO.File.ReadAllText file)

match catalog |> Result.bind (fun m -> Fergi.run m f load) with
| Ok outputs ->
    for KeyValue(file, node) in outputs do
        System.IO.File.WriteAllText(file, Fnode.Yaml.format.Print node)
| Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
```

This writes the same `catalog.yaml` as step 4.

## Related

- [Mapping reference](../reference/mapping.md) for the rules an `entry` can use.
- In GitHub Actions, the `input-lists` input does the same as `-l`; see the [action reference](../reference/github-action.md).
- To write one output per file instead of one for all, see
  [how to map many files in GitHub Actions](map-many-files-in-github-actions.md).
