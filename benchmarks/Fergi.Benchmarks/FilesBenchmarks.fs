namespace Fergi.Benchmarks

open System.IO
open BenchmarkDotNet.Attributes
open Fnode
open Fergi
open Fergi.Jsonata
open Fergi.Benchmarks

/// Mapping over files on disk: the loader reads and parses each input, the way the CLI wires it, and the
/// result is printed and written. This is the real cost of a run apart from process start.
[<MemoryDiagnoser>]
type FilesBenchmarks() =
    let mutable ws = Unchecked.defaultof<Workload.Workspace>
    let mutable deploy = Unchecked.defaultof<Mapping>
    let mutable catalog = Unchecked.defaultof<Mapping>
    let mutable deployFiles = Unchecked.defaultof<Files>
    let mutable catalogFiles = Unchecked.defaultof<Files>

    let format (file: string) : Format =
        if file.EndsWith ".json" then Fnode.Json.format else Fnode.Yaml.format

    let load: Loader = fun file -> (format file).Parse(File.ReadAllText file)

    /// Ports and labels in the service document.
    [<Params(10, 1000)>]
    member val Entries = 0 with get, set

    /// How many service files the list input reads.
    [<Params(10, 200)>]
    member val Services = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() =
        ws <- Workload.createWorkspace this.Entries this.Services
        deploy <- Workload.readMapping Workload.deployMapping
        catalog <- Workload.readMapping Workload.catalogMapping
        deployFiles <- Workload.files ws.OrgYaml ws.ServiceYaml ws.Out
        catalogFiles <- { Inputs = Map.empty; InputLists = Map.ofList [ "services", ws.Services ]; Output = ws.Out }

    [<GlobalCleanup>]
    member _.Cleanup() = Workload.deleteWorkspace ws

    [<Benchmark>]
    member _.LoadYaml() = load ws.ServiceYaml

    [<Benchmark>]
    member _.LoadJson() = load ws.ServiceJson

    /// Run over two files, no write.
    [<Benchmark(Baseline = true)>]
    member _.RunFromFiles() = Fergi.run deploy deployFiles load

    /// Run over two files and write the YAML result, as `fergi run` does.
    [<Benchmark>]
    member _.RunAndWrite() =
        match Fergi.run deploy deployFiles load with
        | Ok out ->
            Directory.CreateDirectory(Path.GetDirectoryName ws.Out) |> ignore
            File.WriteAllText(ws.Out, Fnode.Yaml.format.Print out.[ws.Out])
        | Error errs -> failwithf "%A" errs

    /// Run over `Services` files read from disk.
    [<Benchmark>]
    member _.RunListFromFiles() = Fergi.run catalog catalogFiles load
