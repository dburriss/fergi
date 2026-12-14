module Fergi.Cli.VersionCli

open System.Reflection

/// Splits an informational version such as "0.1.0-alpha.1+abc123" into (version, commit).
let parseVersion (informational: string) : string * string option =
    match informational.IndexOf '+' with
    | -1 -> informational, None
    | i ->
        let commit = informational.Substring(i + 1)
        informational.Substring(0, i), (if commit = "" then None else Some commit)

/// The package version, from the assembly's informational version (set from `FergiVersion`).
let current () : string * string option =
    Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()
    |> Option.ofObj
    |> Option.map (fun a -> parseVersion a.InformationalVersion)
    |> Option.defaultValue ("unknown", None)

/// What `--version` prints: the version, then `commit: <sha>` when known.
let text (version: string) (commit: string option) : string =
    match commit with
    | Some c -> version + "\ncommit: " + c
    | None -> version
