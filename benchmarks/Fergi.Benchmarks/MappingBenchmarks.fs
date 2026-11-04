namespace Fergi.Benchmarks

open BenchmarkDotNet.Attributes
open Fnode
open Fergi
open Fergi.Jsonata
open Fergi.Benchmarks

/// The mapping engine over in-memory documents (`Loader.ofNodes`): reading and writing the mapping file form,
/// validating, and running. No file IO, so this is the engine and nothing around it.
[<MemoryDiagnoser>]
type MappingBenchmarks() =
    let mutable deploy = Unchecked.defaultof<Mapping>
    let mutable withJsonata = Unchecked.defaultof<Mapping>
    let mutable catalog = Unchecked.defaultof<Mapping>
    let mutable deployNode = Null
    let mutable deployYaml = ""
    let mutable deployJson = ""
    let mutable deployFiles = Unchecked.defaultof<Files>
    let mutable catalogFiles = Unchecked.defaultof<Files>
    let mutable load: Loader = fun _ -> Error []

    /// Ports and labels in the service document; also how many service files the `collect` run reads.
    [<Params(10, 1000)>]
    member val Entries = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() =
        deploy <- Workload.readMapping Workload.deployMapping
        withJsonata <- Workload.readMapping Workload.jsonataMapping |> Jsonata.register
        catalog <- Workload.readMapping Workload.catalogMapping
        deployNode <- Mapping.toNode deploy |> Result.defaultWith (fun _ -> failwith "toNode failed")
        deployYaml <- Fnode.Yaml.format.Print deployNode
        deployJson <- Fnode.Json.format.Print deployNode
        deployFiles <- Workload.files "org.yaml" "billing.yaml" "out.yaml"
        let names = [ for i in 1..this.Entries -> sprintf "svc%d.yaml" i ]
        catalogFiles <- { Inputs = Map.empty; InputLists = Map.ofList [ "services", names ]; Output = "catalog.yaml" }
        let docs =
            [ yield "org.yaml", Workload.org
              yield "billing.yaml", Workload.service "billing" this.Entries
              for i in 1..this.Entries -> sprintf "svc%d.yaml" i, Workload.service (sprintf "svc%d" i) 3 ]
        load <- Loader.ofNodes (Map.ofList docs)
        // Fail here, not inside a measurement, if a workload stopped working.
        for name, r in [ "deploy", Fergi.run deploy deployFiles load
                         "jsonata", Fergi.run withJsonata deployFiles load
                         "catalog", Fergi.run catalog catalogFiles load ] do
            match r with
            | Ok _ -> ()
            | Error errs -> failwithf "%s workload failed: %A" name (errs |> List.map (fun e -> e.Message))

    /// The mapping file form, as the CLI reads it (text, then `ofParsed`).
    [<Benchmark>]
    member _.ReadMappingYaml() = Fnode.Yaml.format.Parse deployYaml |> Result.bind Mapping.ofParsed

    [<Benchmark>]
    member _.ReadMappingJson() = Fnode.Json.format.Parse deployJson |> Result.bind Mapping.ofParsed

    [<Benchmark>]
    member _.WriteMapping() = Mapping.toNode deploy

    [<Benchmark>]
    member _.Validate() = Mapping.validate deploy

    [<Benchmark>]
    member _.ValidateJsonata() = Jsonata.validate withJsonata

    /// Layer two documents, then copy, default, rename, drop and a computed value.
    [<Benchmark(Baseline = true)>]
    member _.Run() = Fergi.run deploy deployFiles load

    /// The same run, and the ops that turn an empty output into the result.
    [<Benchmark>]
    member _.Plan() = Fergi.plan deploy deployFiles load

    /// A JSONata computed value and a JSONata ensure on top of the layer.
    [<Benchmark>]
    member _.RunJsonata() = Fergi.run withJsonata deployFiles load

    /// One entry per input file, `Entries` files of three ports each.
    [<Benchmark>]
    member _.RunCollect() = Fergi.run catalog catalogFiles load
