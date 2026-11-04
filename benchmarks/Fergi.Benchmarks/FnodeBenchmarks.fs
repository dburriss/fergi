namespace Fergi.Benchmarks

open BenchmarkDotNet.Attributes
open Fnode
open Fergi.Benchmarks

/// The document layer: text to `Node` and back, for each format. Pure, so this is the cost of the parsers
/// (Flexi.Json, Flexi.Yaml) and the adapters around them, without any file IO.
[<MemoryDiagnoser>]
type FnodeBenchmarks() =
    let mutable node = Null
    let mutable json = ""
    let mutable yaml = ""

    /// Ports and labels in the document (the text is about 100 bytes per entry in JSON).
    [<Params(10, 1000)>]
    member val Entries = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() =
        node <- Workload.service "billing" this.Entries
        json <- Fnode.Json.format.Print node
        yaml <- Fnode.Yaml.format.Print node

    [<Benchmark>]
    member _.ParseJson() = Fnode.Json.format.Parse json

    [<Benchmark>]
    member _.ParseYaml() = Fnode.Yaml.format.Parse yaml

    [<Benchmark>]
    member _.PrintJson() = Fnode.Json.format.Print node

    [<Benchmark>]
    member _.PrintYaml() = Fnode.Yaml.format.Print node
