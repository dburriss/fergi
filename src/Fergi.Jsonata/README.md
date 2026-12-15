# Fergi.Jsonata

[JSONata](https://jsonata.org) expressions for [Fergi](https://github.com/dburriss/fergi) mappings: compute a
value with an expression, and check the final document with a JSONata predicate. .NET only; it wraps
[Jsonata.Net.Native](https://github.com/mikhail-barg/jsonata.net.native), which keeps it out of the Fable-safe Fergi core.

Experimental: it is a spike that ships with the pre-release Fergi packages, so the API can still change. The `fergi`
command line already includes it, so you only need this package to use JSONata from F# code.

## Install

```
dotnet add package Fergi.Jsonata --prerelease
```

It depends on `Fergi` and needs .NET 10.

## Use it

Open `Fergi.Jsonata` and the `mapping` builder gets two operations. `$` is all the inputs as one object keyed by
input name, and `$doc` is the output built so far.

```fsharp
open Fnode
open Fergi
open Fergi.Jsonata

let built =
    mapping {
        inputs [ "person" ]
        jsonata "/fullName" "person.first & ' ' & person.last"      // set /fullName to the result
        ensureJsonata "has a name" "$exists(fullName)"              // checked against the final output
    }
```

Both operations register the `jsonata` function, so the mapping runs as it stands. Run it with `Fergi.run`:

```fsharp
let f = files { input "person" "person.yaml"; output "out.yaml" }

match built |> Result.bind (fun m -> Fergi.run m f load) with    // `load` parses a file, see the Fergi README
| Ok outputs -> for KeyValue(file, node) in outputs do System.IO.File.WriteAllText(file, Fnode.Yaml.format.Print node)
| Error errs -> for e in errs do eprintfn "%s: %s" e.Code e.Message
```

Do not use `Fergi.runFiles` here: it takes only the rules, so the registered `jsonata` function is lost and the run
fails with `mapping.functionUnknown`. See the [Fergi README](https://github.com/dburriss/fergi/blob/main/src/Fergi/README.md).

To pick the context yourself, register the function and call it through `compute`. The first argument is the
expression, the second is the context (`$`), and every argument after the expression is also available as `$args`:

```fsharp
let m =
    mapping {
        inputs [ "person" ]
        compute "/fullName" "jsonata" [ Lit(Str "first & ' ' & last"); Ptr "person:" ]   // "person:" is the whole input
    }
    |> Result.map Jsonata.register
```

## Things to know

- An expression that yields nothing (JSONata's undefined) is an error, like a missing source in `copy`, so a typo in
  a path does not silently produce nothing.
- An `ensureJsonata` predicate must return a boolean. An undefined result fails the check with `ensure.failed`.
- `Jsonata.validate` is `Mapping.validate` plus a syntax check of every literal expression, so you can catch bad
  expressions before running.
- `Jsonata.eval expr context vars` calls the evaluator directly.
- JSONata is only a string in the mapping, so a mapping that uses it can still be written to a mapping file.
- Runtimes disagree on some JSONata behaviour, which matters if you compare results with another implementation:
  see [JSONata across runtimes](https://github.com/dburriss/fergi/blob/main/docs/jsonata.md).

## Learn more

- [How to use JSONata expressions](https://github.com/dburriss/fergi/blob/main/docs/how-to/use-jsonata.md)
- [Runnable example](https://github.com/dburriss/fergi/blob/main/examples/09-jsonata.fsx)
- [Fergi on NuGet](https://www.nuget.org/packages/Fergi)

MIT licensed. Source and issues: [github.com/dburriss/fergi](https://github.com/dburriss/fergi).
