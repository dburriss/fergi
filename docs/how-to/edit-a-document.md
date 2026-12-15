# How to edit one document in F#

Use this when you want to change values in a single YAML or JSON document from code, all or nothing: either every
change applies or the document is left as it was. You need the `Fergi` and `Fnode.Yaml` packages. To combine
several documents, see [how to merge documents](merge-documents.md) instead.

The example edits `service.yaml` in place:

```yaml
name: billing
owner: platform
replicas: 1
draft: true
notes: scratch
```

## Steps

1. Describe the changes as `Op` values. The `ops` computation expression builds the list, so it can use `if` and
   `for`:

   ```fsharp
   open Fnode
   open Fergi

   let ptr s = Path.parse s |> Result.defaultWith (fun e -> failwith e.Message)

   let isProd = true

   let changes =
       ops {
           yield Op.Set(ptr "/owner", Str "energy")
           if isProd then yield Op.Set(ptr "/replicas", Int 3L)
           for key in [ "draft"; "notes" ] do
               yield Op.Remove(ptr ("/" + key))
       }
   ```

   The ops are `Set`, `Remove`, `Append`, `Move` and `Test`. A plain list, `[ Op.Set(...); Op.Remove(...) ]`, is the
   same value.

2. Parse the file:

   ```fsharp
   let doc =
       match Fnode.Yaml.format.Parse(System.IO.File.ReadAllText "service.yaml") with
       | Ok parsed -> parsed.Node
       | Error errs -> failwithf "%A" errs
   ```

3. Apply the ops with `Patch.apply` and write the result:

   ```fsharp
   match Patch.apply changes doc with
   | Ok edited -> System.IO.File.WriteAllText("service.yaml", Fnode.Yaml.format.Print edited)
   | Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
   ```

   `service.yaml` is now:

   ```yaml
   name: billing
   owner: energy
   replicas: 3
   ```

If any op fails, `Patch.apply` returns every error and no document, so nothing is written. Running the same ops a
second time fails, because `/draft` and `/notes` are already gone:

```
path.notFound: Path not found at segment 'draft'
path.notFound: Path not found at segment 'notes'
```

## Related

- `Doc.get`, `Doc.set` and `Doc.remove` read or change one value without an op list, and `Patch.diff a b` returns the
  ops that turn `a` into `b`; see the [mapping reference](../reference/mapping.md#document-functions).
- [Two ways to use Fergi](../explanation/two-ways-to-use-it.md) explains the CE and plain forms.
