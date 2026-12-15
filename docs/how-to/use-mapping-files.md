# How to save and load a mapping file in F#

Use this when a mapping built in F# has to run somewhere else (the `fergi` command line, the GitHub Action, another
program), or when your program reads mappings that someone wrote or generated as files. You need the `Fergi` and
`Fnode.Yaml` packages. To write a mapping file by hand, start from the example in
[how to run a mapping from the command line](use-the-cli.md); the format is in the
[mapping reference](../reference/mapping.md#mapping-file-format).

## Save a mapping to a file

1. Build the mapping:

   ```fsharp
   open Fnode
   open Fergi

   let built =
       mapping {
           inputs [ "org"; "service" ]
           layer [ "org"; "service" ]
           copy "service:/name" "/metadata/name"
           defaultTo "/kind" (Str "service")
       }
   ```

2. Turn it into a node with `Mapping.toNode` and print that as YAML (or JSON with `Fnode.Json.format`):

   ```fsharp
   match built |> Result.bind Mapping.toNode with
   | Ok node -> System.IO.File.WriteAllText("deploy.yaml", Fnode.Yaml.format.Print node)
   | Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
   ```

   `deploy.yaml`:

   ```yaml
   version: 1
   inputs:
     - org
     - service
   rules:
     -
       layer:
         - org
         - service
     -
       copy:
         from: service:/name
         to: /metadata/name
     -
       defaultTo:
         to: /kind
         value: service
   ```

   `fergi run deploy.yaml ...` runs this file as it is.

A mapping that holds code cannot be saved: an `ensure` hook written as an F# function, or a function added with
`Mapping.withFunction`. Each one is reported, for example:

```
mapping.notSerialisable: Ensure hook 'has owner' is a closure, which exists only in the host program, so it cannot be written to a file. Check the result in the program that runs the mapping, or use a jsonata ensure
```

## Load a mapping from a file

1. Parse the file and pass the result to `Mapping.ofParsed`. It keeps the parser's positions, so each error has a
   line and column:

   ```fsharp
   let loaded =
       Fnode.Yaml.format.Parse(System.IO.File.ReadAllText "deploy.yaml")
       |> Result.bind Mapping.ofParsed
   ```

2. Use the mapping, or report the errors:

   ```fsharp
   match loaded with
   | Ok m -> printfn "%d inputs, %d rules" m.Inputs.Length m.Rules.Length
   | Error errs ->
       for e in errs do
           match e.Location with
           | Some span -> eprintfn "deploy.yaml:%d:%d: %s: %s" span.Start.Line span.Start.Column e.Code e.Message
           | None -> eprintfn "deploy.yaml: %s: %s" e.Code e.Message
   ```

   For the file above:

   ```
   2 inputs, 3 rules
   ```

   If line 13 said `to: metadata/name` (no leading `/`):

   ```
   deploy.yaml:13:11: path.invalid: Selector must be empty or start with '/': metadata/name
   ```

3. Before running it, register the functions the file calls by name that are not built in: `Jsonata.register` (from
   `Fergi.Jsonata`) if it uses `jsonata`, and your own with `Mapping.withFunction`. Then run it with `Fergi.run` as
   usual.

Use `Mapping.ofNode` instead when you have a `Node` without positions.

The mapping file does not say which files to read; the `Files` value (or the CLI flags) does that.
