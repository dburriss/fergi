# How to validate a mapping

Use this to catch mistakes in a mapping before you run it over real files, for example after another program has
generated it. Validation reads no inputs. It reports every problem it finds: an input the rules use but the mapping
does not declare, an input list used outside `collect`/`each`, a second `layer`, a function that is not registered,
and, with JSONata registered, a `jsonata` expression that does not parse.

The example checks this mapping file, `mappings/deploy.yaml`. It has two mistakes: it copies from `team`, which is
not one of its inputs, and it calls a function `shout` that does not exist.

```yaml
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]
  - copy: { from: "team:/name", to: /metadata/name }
  - compute: { to: /title, fn: shout, args: [ { from: "service:/name" } ] }
```

## From the command line

1. Run `fergi validate` on the file:

   ```
   fergi validate mappings/deploy.yaml
   ```

   ```
   mappings/deploy.yaml: mapping.inputUnknown: Rule refers to undeclared input 'team'
   mappings/deploy.yaml: mapping.functionUnknown: function shout: Compute calls unknown function 'shout'
   ```

   The exit code is 1. A valid mapping prints `ok` and exits with 0.

2. Fix each problem and run it again until it prints `ok`.

`fergi validate` registers the built-in functions and `jsonata`, so it also checks the syntax of JSONata
expressions.

## From F#

The `mapping` computation expression already rejects an undeclared input when it builds the mapping. `Mapping.validate`
checks the rest.

1. Build or load the mapping. Here it calls the unknown function `shout`:

   ```fsharp
   open Fnode
   open Fergi

   let built =
       mapping {
           inputs [ "org"; "service" ]
           layer [ "org"; "service" ]
           compute "/title" "shout" [ Ptr "service:/name" ]
       }
   ```

2. Register any functions the mapping calls (`Mapping.withFunction`, or `Jsonata.register` for `jsonata`), then
   validate:

   ```fsharp
   match built with
   | Error errs -> for e in errs do printfn "%s: %s" e.Code e.Message
   | Ok m ->
       match Mapping.validate m with
       | [] -> printfn "ok"
       | problems -> for e in problems do printfn "%s: %s" e.Code e.Message
   ```

   ```
   mapping.functionUnknown: Compute calls unknown function 'shout'
   ```

To also check JSONata syntax, open `Fergi.Jsonata` and call `Jsonata.validate (Jsonata.register m)` instead. It returns
the problems of `Mapping.validate` plus one per bad expression. For the unfinished expression
`"first & ' ' & "`:

```
compute.failed: Invalid JSONata expression: S0207: Unexpected end of expression (at position 14)
```

To read a mapping file into a `Mapping` first, see [how to save and load a mapping file](use-mapping-files.md).
