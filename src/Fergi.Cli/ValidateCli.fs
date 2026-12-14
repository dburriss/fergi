module Fergi.Cli.ValidateCli

open Flap
open Fergi.Jsonata
open Fergi.Cli.Shared

type Cmd = { Mapping: string }

let private mapping =
    Arg.create "mapping" |> Arg.positional 1 |> Arg.required
    |> Arg.help "The mapping file to check (.yaml, .yml or .json)." |> Arg.typed Value.string

/// Context -> command. Pure: typed parsers already rejected bad values while Flap parsed.
let map (ctx: Context) : Cmd = { Mapping = Context.get mapping ctx }

/// Mapping only (no files), as `Mapping.validate` is designed for; `Jsonata.validate` adds expression syntax.
let run (io: Io) (cmd: Cmd) : int =
    match loadMapping io cmd.Mapping with
    | Error errs -> reportAll io (Some cmd.Mapping) errs
    | Ok m ->
        match Jsonata.validate m with
        | [] ->
            io.Out "ok"
            0
        | errs -> reportAll io (Some cmd.Mapping) errs

let command (io: Io) =
    Command.create "validate"
    |> Command.about "Check a mapping file without running it."
    |> Command.argKey mapping
    |> Command.handler (fun ctx -> run io (map ctx))
