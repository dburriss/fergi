# How to use JSONata expressions in a mapping

Use this when the built-in functions (`concat`, `join`, `upper` and the others) cannot compute a value you need, or
when you want to check the output with an expression. JSONata works on .NET only, through the `fergi` command line
or the `Fergi.Jsonata` package; it is not available in the Fable (JavaScript, Python) builds. Runtimes disagree on
some JSONata behaviour; see [JSONata across runtimes](../jsonata.md).

The example builds `profile.yaml` from `person.yaml`:

```yaml
first: Ada
last: Lovelace
languages: [fsharp, python]
```

## Steps

1. Write the mapping, `profile-mapping.yaml`. A `compute` rule with `fn: jsonata` takes the expression as its first
   argument and the context (`$`) as its second. `from: "person:"` is the whole `person` document. All arguments
   after the expression are also available as `$args`. An `ensure` entry with `jsonata:` checks the finished output;
   if it is false, the run fails. Quote every expression: unquoted, YAML treats `: `, ` #` and a leading quote,
   `{`, `[` or `&` specially ([details](../jsonata.md#hand-writing-a-mapping-file)).

   ```yaml
   version: 1
   inputs: [person]
   rules:
     - compute:
         to: /fullName
         fn: jsonata
         args:
           - { value: "first & ' ' & last" }
           - { from: "person:" }
     - compute:
         to: /languageCount
         fn: jsonata
         args:
           - { value: "$count(languages)" }
           - { from: "person:" }
   ensure:
     - name: has languages
       jsonata: 'languageCount > 0'
   ```

2. Run it. The `fergi` command line registers `jsonata` for you:

   ```
   fergi run profile-mapping.yaml -i person.yaml -o profile.yaml
   ```

   ```
   person <- person.yaml
   wrote profile.yaml
   ```

3. Read the output, `profile.yaml`:

   ```yaml
   fullName: Ada Lovelace
   languageCount: 2
   ```

   For a person with no `languages`, the `ensure` fails, `fergi` exits with 1 and writes nothing:

   ```
   ensure.failed: ensure has languages: Ensure 'has languages' failed
   ```

## In F#

Add the `Fergi.Jsonata` package (it is published from the release after 0.1.2-beta1) and register the function with
`Jsonata.register` before you run or validate the mapping. Without it, the run fails with
`mapping.functionUnknown: Compute calls unknown function 'jsonata'`.

```fsharp
open Fnode
open Fergi
open Fergi.Jsonata

let built =
    mapping {
        inputs [ "person" ]
        compute "/fullName" "jsonata" [ Lit(Str "first & ' ' & last"); Ptr "person:" ]
        compute "/languageCount" "jsonata" [ Lit(Str "$count(languages)"); Ptr "person:" ]
    }

let load (file: string) = Fnode.Yaml.format.Parse(System.IO.File.ReadAllText file)

let f = files { input "person" "person.yaml"; output "profile.yaml" }

match built |> Result.bind (fun m -> Fergi.run (Jsonata.register m) f load) with
| Ok outputs -> System.IO.File.WriteAllText("profile.yaml", Fnode.Yaml.format.Print outputs.["profile.yaml"])
| Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
```

This writes the same `profile.yaml` as step 3. To check expression syntax before running, see
[how to validate a mapping](validate-a-mapping.md).
