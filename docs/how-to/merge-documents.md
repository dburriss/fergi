# How to merge documents in F#

Use this when you want to layer YAML or JSON documents in code, for example service settings over org-wide defaults,
and control how lists and clashes are merged. You need the `Fergi` and `Fnode.Yaml` packages. To merge files as part
of a mapping instead, use the `layer` rule ([mapping reference](../reference/mapping.md#mapping-rules)).

The example merges `org.yaml` and `service.yaml`, matching ports by name, and writes `merged.yaml`.

`org.yaml`:

```yaml
owner: platform
replicas: 2
ports:
  - name: http
    port: 8080
  - name: metrics
    port: 9090
```

`service.yaml`:

```yaml
name: billing
replicas: 4
ports:
  - name: http
    port: 80
  - name: grpc
    port: 50051
```

## Steps

1. Choose a policy. `Policy.defaults` replaces lists, lets the later document win a clash, and treats a `null` in the
   later document as "delete this key". Here `/ports` is merged item by item, matching on `name`:

   ```fsharp
   open Fnode
   open Fergi

   let ptr s = Path.parse s |> Result.defaultWith (fun e -> failwith e.Message)
   let load (file: string) = Fnode.Yaml.format.Parse(System.IO.File.ReadAllText file)

   let policy =
       Policy.defaults
       |> Policy.withListsBy (ptr "/ports") "name"
   ```

2. Load both files and merge them with `Doc.layers`, earliest first. The `docs` computation expression collects
   errors: with `and!`, a parse error in both files reports both, not only the first. `Doc.layers` returns its
   conflicts as `Conflict` values, so map them to `Error` to keep one error type:

   ```fsharp
   let merged =
       docs {
           let! org = load "org.yaml"
           and! service = load "service.yaml"
           return! Doc.layers policy [ "org", org.Node; "service", service.Node ]
                   |> Result.mapError (List.map Conflict.toError)
       }
   ```

3. Write the result. `Doc.layers` also returns provenance: for each path, the name of the layer its value came from.

   ```fsharp
   match merged with
   | Ok(doc, provenance) ->
       System.IO.File.WriteAllText("merged.yaml", Fnode.Yaml.format.Print doc)
       printfn "/replicas from %s, /ports/1/port from %s" provenance.["/replicas"] provenance.["/ports/1/port"]
   | Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
   ```

   ```
   /replicas from service, /ports/1/port from org
   ```

   `merged.yaml`:

   ```yaml
   owner: platform
   replicas: 4
   ports:
     -
       name: http
       port: 80
     -
       name: metrics
       port: 9090
     -
       name: grpc
       port: 50051
   name: billing
   ```

   `http` is merged, `metrics` is kept from `org.yaml` and `grpc` is added from `service.yaml`.

## Fail on a clash instead

To refuse to guess, add `Policy.withConflict OnConflict.Fail` to the policy. Every clash is reported and no document
comes back. With the files above:

```
merge.conflict: Merge conflict at '/replicas': values differ (left from 'org') (right from 'service')
merge.conflict: Merge conflict at '/ports/0/port': values differ (left from 'org') (right from 'service')
```

The other modes are `OnConflict.LastWins` (the default), `OnConflict.FirstWins` and `OnConflict.Resolve`, which takes
a function and so exists only in code. `Policy.withNullDeletes false` keeps a `null` as a value.

To merge just two documents, `Doc.merge policy org service` returns the merged document without provenance. For when
the order of layers matters (merging is not associative in general), see the [merge law findings](../fergi-spike.md#4-merge-law-findings).
