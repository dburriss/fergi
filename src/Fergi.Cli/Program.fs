module Fergi.Cli.Program

open Flap
open Fergi.Cli

/// The root command: `validate` and `run`. `--help` and `--version` are Flap's flags, not commands.
/// The `Io` is closed over by each slice, so the tests can run the whole CLI against a temp directory.
module Cli =
    let root (io: Io) =
        let version, commit = VersionCli.current ()
        Command.create "fergi"
        |> Command.version (VersionCli.text version commit)
        |> Command.disableHelpSubcommand
        |> Command.subcommandRequired
        |> Command.subcommand (ValidateCli.command io)
        |> Command.subcommand (RunCli.command io)
        |> App.ofCommand
        |> App.withCompletionCommand

/// Parse and run. Flap's own output (help, version, usage errors) goes through the same `Io` as the commands' output,
/// so the tests capture all of it. Split from `main` for that reason.
let private lines (write: string -> unit) (s: string) =
    for l in s.TrimEnd('\n').Split '\n' do write l

let run (argv: string[]) (io: Io) : int =
    let flapIo: RunIo =
        { Out = lines io.Out
          Err = lines io.Err
          Exit = fun code -> exit code
          OnInterrupt = fun _ -> ignore
          Env = fun k -> Option.ofObj (System.Environment.GetEnvironmentVariable k)
          OutTty = not System.Console.IsOutputRedirected
          ErrTty = not System.Console.IsErrorRedirected }
    Cli.root io |> App.runWith flapIo (List.ofArray argv)

[<EntryPoint>]
let main argv = run argv Io.real
