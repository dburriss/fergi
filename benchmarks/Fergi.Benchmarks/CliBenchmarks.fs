namespace Fergi.Benchmarks

open System
open System.Diagnostics
open System.IO
open BenchmarkDotNet.Attributes
open BenchmarkDotNet.Engines
open Fergi.Cli
open Fergi.Benchmarks

/// The command line run in this process (`Program.run` with the real file system and the output thrown away):
/// argument parsing, reading the mapping file and inputs, running and writing. Excludes process start and JIT
/// of a cold process; `ColdStartBenchmarks` has those.
[<MemoryDiagnoser>]
type CliBenchmarks() =
    let mutable ws = Unchecked.defaultof<Workload.Workspace>
    let io = { Io.real with Out = ignore; Err = ignore }

    let run (argv: string list) =
        let code = Program.run (Array.ofList argv) io
        if code <> 0 then failwithf "fergi %s exited %d" (String.Join(" ", argv)) code
        code

    /// Ports and labels in the service document.
    [<Params(10, 1000)>]
    member val Entries = 0 with get, set

    /// How many service files `-l` expands to.
    [<Params(10, 200)>]
    member val Services = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() = ws <- Workload.createWorkspace this.Entries this.Services

    [<GlobalCleanup>]
    member _.Cleanup() = Workload.deleteWorkspace ws

    [<Benchmark>]
    member _.Version() = run [ "--version" ]

    [<Benchmark>]
    member _.Validate() = run [ "validate"; ws.DeployMapping ]

    [<Benchmark(Baseline = true)>]
    member _.Run() = run [ "run"; ws.DeployMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceYaml; "-o"; ws.Out ]

    /// A JSON input and a JSON output.
    [<Benchmark>]
    member _.RunJson() =
        run [ "run"; ws.DeployMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceJson; "-o"; Path.ChangeExtension(ws.Out, ".json") ]

    /// Reads the output file back and diffs it against the result, writes nothing.
    [<Benchmark>]
    member _.RunDryRun() =
        run [ "run"; ws.DeployMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceYaml; "-o"; ws.Out; "--dry-run" ]

    [<Benchmark>]
    member _.RunJsonata() =
        run [ "run"; ws.JsonataMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceYaml; "-o"; ws.Out ]

    /// Expands the glob, reads every file, one entry per file.
    [<Benchmark>]
    member _.RunGlobList() = run [ "run"; ws.CatalogMapping; "-l"; "services=" + ws.ServicesGlob; "-o"; ws.Out ]

/// `dotnet Fergi.Cli.dll` started as a new process each time: the cost a script or a CI step pays per call,
/// runtime start and JIT included. Few iterations, since each one is a process.
[<MemoryDiagnoser(false)>]
[<SimpleJob(RunStrategy.Monitoring, launchCount = 1, warmupCount = 2, iterationCount = 15)>]
type ColdStartBenchmarks() =
    let mutable ws = Unchecked.defaultof<Workload.Workspace>
    let mutable cli = ""

    /// The built CLI: `FERGI_CLI_DLL`, else the Release output of this repo's `src/Fergi.Cli`.
    let findCli () =
        match Environment.GetEnvironmentVariable "FERGI_CLI_DLL" with
        | null | "" ->
            let rec up (dir: DirectoryInfo) =
                if isNull dir then failwith "Fergi.slnx not found above the benchmark; set FERGI_CLI_DLL"
                elif File.Exists(Path.Combine(dir.FullName, "Fergi.slnx")) then dir.FullName
                else up dir.Parent
            Path.Combine(up (DirectoryInfo AppContext.BaseDirectory), "src", "Fergi.Cli", "bin", "Release", "net10.0", "Fergi.Cli.dll")
        | p -> p

    let start (args: string list) =
        let psi = ProcessStartInfo("dotnet", RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false)
        psi.ArgumentList.Add cli
        for a in args do psi.ArgumentList.Add a
        use p = Process.Start psi
        p.StandardOutput.ReadToEnd() |> ignore
        p.StandardError.ReadToEnd() |> ignore
        p.WaitForExit()
        if p.ExitCode <> 0 then failwithf "fergi %s exited %d" (String.Join(" ", args)) p.ExitCode
        p.ExitCode

    [<GlobalSetup>]
    member _.Setup() =
        cli <- findCli ()
        if not (File.Exists cli) then failwithf "%s not found: build src/Fergi.Cli in Release first" cli
        ws <- Workload.createWorkspace 10 10

    [<GlobalCleanup>]
    member _.Cleanup() = Workload.deleteWorkspace ws

    /// The floor: the runtime starts, Flap parses, one line is printed.
    [<Benchmark(Baseline = true)>]
    member _.Version() = start [ "--version" ]

    [<Benchmark>]
    member _.Validate() = start [ "validate"; ws.DeployMapping ]

    [<Benchmark>]
    member _.Run() = start [ "run"; ws.DeployMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceYaml; "-o"; ws.Out ]

    /// Loads Jsonata.Net.Native and evaluates two expressions.
    [<Benchmark>]
    member _.RunJsonata() = start [ "run"; ws.JsonataMapping; "-i"; ws.OrgYaml; "-i"; "service=" + ws.ServiceYaml; "-o"; ws.Out ]
