module Fergi.Benchmarks.Program

open BenchmarkDotNet.Running

/// `dotnet run -c Release --project benchmarks/Fergi.Benchmarks -- --filter '*MappingBenchmarks*'`
/// (see benchmarks/README.md). With no arguments BenchmarkDotNet lists the benchmarks and asks which to run.
[<EntryPoint>]
let main argv =
    BenchmarkSwitcher.FromAssembly(System.Reflection.Assembly.GetExecutingAssembly()).Run argv |> ignore
    0
