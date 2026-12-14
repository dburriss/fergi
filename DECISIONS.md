# Decisions

A light log of decisions that would be expensive to rediscover. Newest first. Each entry is a few lines:
what we decided, why, what we rejected, and what would make us revisit it. It is not a design document; link
to one when there is one. `STATUS.md` holds the current state and the Next list, and the shorter decisions
that are plain facts about the code.

To add one, copy the shape below and put it at the top. Change `Status` rather than deleting an entry that is
no longer true (`Superseded by <title>`), so the reasoning stays findable.

```

## Fnode is consumed as the Fnode.Core, Fnode.Json and Fnode.Yaml packages, not an in-repo copy
Date: 2026-12-14. Status: Accepted.

Decision: `src/Fnode`, `src/Fnode.Json`, `src/Fnode.Yaml` and their test projects are deleted. Fergi references the
`Fnode.Core`, `Fnode.Json` and `Fnode.Yaml` 0.2.0 packages from NuGet (built from `dburriss/fnode`). The packages ship F#
sources under `fable/`, so the Fable runs still compile them from the package.

Why: the code had moved to its own repository with its own tests and releases; the copy here had fallen behind (0.1.0,
no `Parsed.ScalarText`). One home is easier to keep right.

Rejected:
- **Keeping the in-repo copy**: two homes for the same code, and the tests would run twice.

Costs: a Fnode fix needs a release before we can use it. The Fnode tests no longer run under this repo's Fable harness
(they run in the fnode repo). Assembly `Fnode` is now `Fnode.Core`.

Revisit if: the packages fall behind what Fergi needs.

See: `src/Fergi/Fergi.fsproj`, `docs/fable.md`.

## <short title>
Date: YYYY-MM-DD. Status: Accepted | Spike | Superseded by <title>.
Decision: one or two sentences.
Why: the constraints and the evidence.
Rejected: option, and why not.
Costs: what we accepted by choosing this.
Revisit if: the signals that should reopen it.
See: files, docs or commits.
```

## JSON and YAML libraries are the Flexi.Json and Flexi.Yaml packages, not an in-repo copy
Date: 2026-10-28. Status: Accepted.

Decision: `Fnode.Json` references the `Flexi.Json` 0.1.0 NuGet package and `Fnode.Yaml` references `Flexi.Yaml` 0.1.0.
`src/JsonValue` (the in-repo JSON library, placeholder namespace `Fergi.Json`) and `tests/JsonValue.Tests` are deleted, and
`FSharp.Data.YamlValue` is no longer used. Both packages ship F# sources under `fable/`, so the Fable JS and Python runs
still compile them from the package.

Why: the JSON library was always meant to be a standalone project, and its final name and the YAML package's rename are
settled. One copy in its own repository (with its own tests, including the JSON Test Suite) is easier to keep right than
a copy here that must track it. Fnode only needs the public API (`Parse`, `TryParseWithPositions`, the union cases).

Rejected:
- **Keeping the in-repo copy (project reference) and publishing it from here**: two homes for the same code, a package
  that releases on this repo's schedule, and 323 library tests plus the vendored corpus riding along in this repo.
- **Staying on `FSharp.Data.YamlValue` 0.2.1**: superseded by `Flexi.Yaml`.

Costs: the JSON Test Suite no longer runs in this repo or under our Fable harness (it runs in the `flexi-json` repo). A
library fix now needs a release before we can use it. Both packages require FSharp.Core 10.1.403, so
`Directory.Build.props` still pins `FSharpCoreImplicitPackageVersion` (now 10.1.403). `Flexi.Json` and `Flexi.Yaml` both define
`Pos` and `Span`; no file here opens both.

Revisit if: a package falls behind what Fnode needs, or Fable support in a package breaks.

See: `src/Fnode.Json`, `src/Fnode.Yaml`, `docs/fable.md`.

## The CLI names its inputs with flags; the last argument is not the output
Date: 2026-10-22. Status: Accepted.

Decision: `fergi run <mapping> -i [name=]<file> ... -l name=<file or glob> ... -o <file> [--dry-run]` and
`fergi validate <mapping>`. `-i` binds a single input (`name=file`, or the file name without its extension when
there is no `=`), `-l` appends to a list input (repeat it; the value may be a glob, expanded sorted), `-o` is
exactly one output. JSONata is registered. Output is written through a temp file and a rename, and only after
the whole run succeeded. An output that is also an input or the mapping file is refused.

Why: inputs are named in the mapping and rules read them as `name:/path`, so the CLI has to bind a file to a
name; `Files` has one `Output`. Flags put the destination in the command line explicitly and give input lists
a delimiter.

Rejected:
- **`run mapping in... out` with the last argument as the output**: forgetting one input overwrites it (a glob
  that matches the output does the same), input lists have no end marker, and positional binding by the
  mapping's `inputs` order silently rebinds files when the mapping is reordered.
- **Binding by the mapping's declaration order**: the same silent rebinding.
- **Native AOT with Argu** (tried 2026-10-22, osx-arm64): it builds but fails at runtime. Untrimmed roots lose the
  subcommand unions (`unrecognized argument: 'run'`); with `TrimmerRootAssembly` and an `rd.xml` for `Fergi.Cli`,
  `Argu` and `FSharp.Core` the binary grows to 24 MB and still crashes in FSharp.Core's union reflection
  (`The constructor method 'get_Validate' for the union case could not be found`). Use a self-contained single file
  (about 78 MB, works). AOT would need the hand-rolled parser and a check of JSONata and the YAML adapter.
- **A comma-separated `-l`**: breaks paths with commas; repeating the flag does not.
- **Hand-rolled argument parsing** (what the first cut had): fine for two commands, but it did not scale to
  `--help` per command or more commands, and the other tools in this family (eru) use Argu.

Costs: more typing than the positional form (the derived name keeps the common case short); glob expansion
and the `name=file` rules are ours to maintain (Argu parses the flags, `RunCli.run` checks the values, exit 2);
the Argu dependency, and `--help` / `-h` are mapped to Argu's `help` word because subcommands use `CliPrefix.None`; the CLI is .NET only because of JSONata (it stays out of the Fable
suite like `Fergi.Jsonata`); the executable is `Fergi.Cli` because the `fergi` assembly name clashes with the
`Fergi` project name.

Revisit if: a multi-output mapping is added (`-o` would need a name), a file form for `Files` lands (item 17,
the flags may then read from it), or the CLI is packaged as a tool (then name the command `fergi`).

Structure follows eru's CLI: `Args.fs` (Argu unions), one `<Name>Cli.fs` per command with an active pattern
`(|<Name>Cmd|_|)` and `run io cmd`, and a thin `Program.fs` that dispatches and maps Argu errors to exit 2.

See: `src/Fergi.Cli/`, `tests/Fergi.Cli.Tests/`.

## The CLI parses with Flap, not Argu
Date: 2026-12-14. Status: Accepted.

Decision: `src/Fergi.Cli` uses Flap 0.2.1 (upgraded from 0.1.1 the same day; no code change was needed, and the eru migration guide, re-verified against Flap `70b643c`, still matches the layout). One slice per command
(`ValidateCli`, `RunCli`): typed keys, a pure `map : Context -> Cmd`, and a `command io` with a handler that calls the
existing `run io cmd`. `Program.fs` has a `Cli.root io` module and `run argv io` over `App.runWith`. `--help`/`-h` and
`--version`/`-V` are flags only: the `version` command is gone and Flap's built-in `help` command is disabled
(`Command.disableHelpSubcommand`). `fergi completion <shell>` is new (from `App.withCompletionCommand`).

Why: Argu's union reflection blocks Native AOT (see the CLI entry above). With Flap the AOT build works: 8 MB on
osx-arm64 (against about 78 MB self-contained), and `validate`, `run`, globs and JSONata `ensure` ran from it. Only the
existing FSharp.Core and `Jsonata.Net.Native` trim warnings appear (`IL2104;IL3053`).

Rejected:
- **Keep Argu**: no AOT.
- **Flap's explicit-match style** (`Command.tryParse`, a partial active pattern per slice): keeps the old shape, but we
  would own completion, help/version rendering and exit codes.
- **Writing through `ctx.Out`**: the commands keep using `Io` (so `CliTests` captures everything); `Program.run` builds
  Flap's `RunIo` from the same `Io`, so help, version and usage errors are captured too.

Behaviour changes: `--version` prints `fergi <version>` then `commit: <sha>` (was the bare version); usage errors and help
are Flap's text and layout; `fergi version` and `fergi help` are now usage errors (exit 2); Argu's `ExactlyOnce` on `-o`
is kept by hand (Flap takes the last of a repeated option, so the handler counts `-o` and refuses more than one).
Exit codes are unchanged (0 ok, 1 errors, 2 usage). The updated eru guide says Flap's convention is 2 for a domain rejection too; we keep 1 for mapping and run errors because `docs/reference/cli.md` documents it and scripts may test for it.

Revisit if: Flap's API changes (it is 0.x), or AOT is wired into the release (then add `PublishAot`,
`InvariantGlobalization` and `WarningsNotAsErrors IL2104;IL3053` to a publish profile, and smoke-test Linux and Windows).

See: `src/Fergi.Cli/`, `tests/Fergi.Cli.Tests/`.

## Ensure comes in flavours; the closure flavour is in-process only
Date: 2026-10-16. Status: Accepted (closure and `jsonata` flavours built; `falid` is not).

Decision: `Ensure` has three flavours. `fn` (a closure, `Node -> Result<unit, Error list>`) is for people who
want their own language instead of JSONata or the built-ins; it exists only in the program that runs the
mapping and is never written to a file. The file flavours are `jsonata` (a predicate expression) and `falid`
(a reference to a Falid rules file, which serialises to data like Fergi). A closure hook that throws is
reported as `ensure.failed` instead of taking the run down.

Why: the file form has to stay plain data, so a closure can never be in it, but the programmatic use is worth
keeping as it is. Falid is a separate library that already has a data form, so it fits as its own flavour
rather than being folded into Fergi.

Rejected: registering closures under names so a file can reference them (a file could then name a hook another
program never registered, and `toNode` could no longer refuse a hook it cannot write); replacing closures with
a name registry (breaks the `ensure` builder API for no gain); one declarative check rule for everything (too
small for what Falid does).

`jsonata` (built 2026-10-22): `Ensure` is a list of `(name, EnsureCheck)` where `EnsureCheck = Fn | Jsonata`, so
`falid` is one more case. A file carries `ensure: [ { "name", "jsonata" } ]` (additive, `version` stays 1). `$` is
the final output document only (no inputs), as for closure hooks. The predicate must return a boolean: false,
a non-boolean and no value (undefined, e.g. `owner = 'x'` with no `owner`) all fail with `ensure.failed`.
Core evaluates it through the registered `jsonata` function, so it stays Fable-safe; an entry with no such
function registered is `mapping.functionUnknown` in `validate`, and `Jsonata.validate` checks its syntax.

Costs: three mechanisms to document and validate. A file never carries closure checks, so a mapping that relies
on one runs checked only where the host supplies it.

Revisit if: the `jsonata` and `falid` flavours turn out to need a shared check shape, or hosts keep wanting to
name closures from files.

See: `STATUS.md` items 12, 18, 19, `src/Fergi/Run.fs` (`runEnsure`), `src/Fergi/Mapping.fs` (`toNode`).

## Mapping file format: one-key rules, tagged arguments, the codec in core
Date: 2026-10-15. Status: Accepted.

Decision: a mapping serialises as `{version, inputs, inputLists?, rules}`. A rule is an object with one key
naming the rule; an argument is `{from}`, `{doc}` or `{value}`. `Mapping.toNode` / `ofNode` / `ofParsed` live in
`Fergi` (over `Node`, so Fable-safe). Writing fails with one `mapping.notSerialisable` error per offender
(an `Ensure` hook, a host function, a path that does not read back) instead of dropping them.

Why: the file is the contract for producers in other languages, so it has to be explicit and versioned. One-key
rules map one to one onto the union cases and keep the schema flat. Tagged arguments keep a pointer apart from
a literal string. Failing loudly means a producer learns at write time that the file would not mean the same
thing, rather than at run time.

Rejected: a `type` field inside each rule (`{type: copy, ...}`): same information, more room for a missing or
misspelled tag. Silently dropping hooks and host functions: the written file would run differently from the
mapping. Checking input and function names in `ofNode`: the names are validated at run, and a reader that
needs the registry cannot be a plain decoder; `Mapping.validate` is the place.

Costs: the field names are now a public contract (bump `version` to change them). `Files` has no file form yet.

Revisit if: a producer needs a second file version at once, or the one-key shape is awkward in a language's
type system.

See: `ARCHITECTURE.md` (Mapping file shape), `docs/mapping.schema.json`, `tests/Fergi.Tests/MappingFileTests.fs`.

## Mapping files are generated: no YAML sanitiser, no expression files
Date: 2026-10-15. Status: Accepted.

Decision: the serialised mapping is produced by a program and written through the YAML or JSON printer, so
the writer does the quoting. We do not pre-process hand-written YAML to repair expressions, and we do not
add an `expr-file` key that loads an expression from a separate file. Hand-writing is supported only by
documenting the pitfalls (`docs/jsonata.md`: use a block scalar or quote the whole expression).

Why: JSONata uses characters YAML treats specially (`: `, ` #`, quotes, `{`, a leading `&`). A plain-scalar
` #` silently cuts the expression short, so the dangerous case produces valid but wrong output, not an error.
A text pre-pass would have to guess intent (`#` is also JSONata's positional operator), would shift error
columns, and would turn the files into a YAML dialect that other tools misread. A generating program has none
of these problems.

Rejected:
- **A sanitising pre-pass over the YAML text**: guesses intent, breaks locations, makes a dialect.
- **`expr-file`** (an expression in its own `.jsonata` file): it would avoid the quoting problem and give
  syntax highlighting, but it only matters for hand-written files, which we do not expect.
- **Lint for a plain scalar whose source line contains ` #`**: possible from `Parsed.Locations`, and the
  right fix if hand-written files turn out to be common.

Costs: a hand-written mapping can silently truncate an expression until someone reads the docs.

Revisit if: people write mapping files by hand in practice. Then add the lint first, `expr-file` second.

See: `ARCHITECTURE.md` (mapping file shape), `docs/jsonata.md` (hand-writing a mapping file).

## JSONata is the expression language for computed values in mappings
Date: 2026-10-15. Status: Spike (works on .NET; the Fable JS and Python bindings are not written).

Decision: a mapping that needs to transform a value or combine fields calls a registered function by name.
Simple cases use the built-ins (`concat`, `join`, `upper`, ...). Anything richer uses the `jsonata` function,
whose first argument is a JSONata expression string: `Rule.Compute { Fn = "jsonata"; ... }`. The JSONata
library for each runtime lives in its own package outside the core, and plugs in through `Mapping.Functions`.

Why:
- Mappings must stay plain data so a CLI can run them from a file, so the rule can hold a function *name* and
  a string, never a function value.
- The core must stay Fable-safe (no dependencies, no reflection), so the expression engine cannot live in it.
- JSONata is pure (no IO, no access to the host), was made for reshaping JSON, and has implementations for
  .NET, JS and Python, which are the runtimes we target.
- It works on our `Node` values through a thin conversion, and `Int` stays an exact int64 on .NET.

Rejected:
- **F# functions inside `Rule`**: not serialisable. They stay available through code-registered functions.
- **Named built-in functions only**: kept as the base layer, but too small for real transforms.
- **Jint (JavaScript strings)**: works and can be sandboxed with a timeout, memory and statement limits, but
  it is .NET-only (so it needs its own package like JSONata does), and it puts a second general-purpose
  language in every mapping. Still the escape hatch if JSONata proves too limiting.
- **Interpreting F# (compiler services or FSI)**: heavy, seconds of cold start, runs arbitrary .NET code from
  a mapping file (no sandbox), and cannot run under Fable.
- **Other expression languages (JMESPath, CEL, Liquid)**: named, not evaluated.

Costs:
- The implementations are not identical: 17 of 90 conformance cases differ between .NET, JS and Python.
  Mappings that must behave the same everywhere have to stay in the portable subset in `docs/jsonata.md`.
- JS and Python run forever on a runaway expression unless bounds are set on every evaluation; .NET stops
  recursion itself but has no timeout option.
- The npm `evaluate` is async, so the JS target needs an async variant of the function registry.
- Three libraries to keep in step, with their versions pinned and the suite re-recorded on each bump.

Revisit if: the portable subset proves too small for the mappings people actually write; the .NET port
(`Jsonata.Net.Native`) stops being maintained; the async JS requirement makes the registry unworkable; or users
want general-purpose logic that JSONata expresses badly (then add Jint as an opt-in).

See: `docs/jsonata.md`, `tests/jsonata-conformance/`, `src/Fergi.Jsonata/`, commits `2fa0452` and `5657504`.

## The CLI ships as a dotnet tool (`Fergi.Tool`, command `fergi`)

Decided 2026-10-28. `src/Fergi.Cli` is packed with `PackAsTool` as the NuGet package `Fergi.Tool` with the
command `fergi`. It targets net8.0 and needs the .NET runtime. The published Fergi packages (`Fergi`, `Fergi.Tool`)
share one version (`FergiVersion` in `Directory.Build.props`, `0.1.0-alpha.1`). `Fergi.Jsonata` is not packable: it is a
spike with open items (STATUS items 10 to 12, 15, 16), and the tool bundles it, so publishing it would commit to an API
nobody needs yet. Publish it when a .NET library user wants JSONata in-process.
`fergi --version` reads the assembly informational version and strips the `+commit` suffix.

Why:
- It is the smallest step: one property set, `dotnet tool install` for users who already have .NET, no
  per-platform build matrix, and `eru` already ships this way.
- The tool package bundles its dependencies, so it works without the core packages being published first.
- It gives the `fergi` command name without the assembly name clashing with the `Fergi` library.

Rejected:
- **A self-contained single-file binary first** (about 78 MB, one build per platform, needs a release pipeline
  with checksums). Still possible later as a GitHub release asset for people without .NET.
- **Native AOT** (with Argu): its union reflection fails at runtime even with trimmer roots and an `rd.xml` (tested).
  Superseded: the CLI moved to Flap and AOT works (see "The CLI parses with Flap").
- **A separate version for the CLI**: the CLI and `Fergi` change together, so one number is
  less to explain. The `Fnode*` packages keep their own.

Revisit if: users without .NET need the CLI (add release binaries), or the CLI needs to version apart from the libraries.

## Releases are tag-driven, one tag for the two Fergi packages

Decided 2026-10-28. A `v<version>` tag publishes `Fergi` and `Fergi.Tool` to NuGet through Trusted
Publishing (`.github/workflows/publish-nuget.yml`), following the `eru` and `fsharp-yaml` setup. `<Version>` and
`<PackageReleaseNotes>` live in the first PropertyGroup of `Directory.Build.props` (`FergiVersion` is an alias), where
`scripts/publish.fsx` rewrites them. The workflow checks the tag against that version and fails on a mismatch.

Why:
- Check rather than override: `-p:Version=<tag>` is a global property, so it would also replace `Fnode`'s pinned
  `0.1.0` and make the `Fergi` package depend on a `Fnode` that does not exist.
- One tag for three packages that change together; the `Fnode*` packages are not packable in this repo, so a tag
  scheme for them is not needed here.
- CI runs the Fable and JSONata conformance suites as separate jobs so the quick .NET result is not held up.

Rejected:
- **Self-contained binaries on a GitHub Release now** (`publish-gh.yml` in the skill): tool first, binaries later.
- **Per-package tags** (`fergi-tool-v...`): more to explain for one shared version.

Cost: `publish.fsx` and `install-alpha.fsx` carry one small local change each (see STATUS item 21).

Revisit if: the `Fnode*` packages move into this repo's pack set, or users without .NET need binaries.

## The GitHub Action pins the CLI, and fans out with `for-each`

Decided 2026-11-04. `action.yml` at the repo root is a composite action: set up .NET 8, install `Fergi.Tool` from
NuGet, run `scripts/action-run.sh`. The `fergi` version (`FERGI_TOOL_VERSION`) and the `version:` it adds to inline
mappings (`FERGI_MAPPING_VERSION`) are constants in `action.yml`, not inputs. Consumers choose how current they are
by the action ref (`@v1` floats; a commit SHA does not). The action has only moving major tags, no minor or patch
tags. Changing a pin is a deliberate commit and a move of the major tag; a mapping version change is a new major
(`v2`) because it can break inline mappings. `scripts/check-action-pin.sh` (CI job `pin`) fails if the tool version is not on nuget.org or the
mapping version differs from the schema.

`for-each` + `for-each-input` run the mapping once per matched file inside one step, with `output` as a `{name}` /
`{dir}` template. The point is one runner and one tool install for many output files.

Why:
- A tool version nobody chose can change behaviour under a fixed action ref; a pin makes the ref reproducible, and
  the action is tested against exactly the tool it installs.
- The CLI has one `-o`; a loop in the action is simpler than a multi-output CLI, and keeps the CLI unchanged.
- Shell logic lives in `scripts/action-run.sh`, not inline YAML, so it can be run and tested locally (bash 3.2, as on
  macOS runners).
- Inputs reach the script as environment variables, never spliced into script text.

Rejected:
- **A `tool-version` input**: the version is the maintainer's call, and consumers have the ref.
- **A workflow `matrix` as the way to map many files**: a runner and a tool install per file.
- **A Docker action**: slow to start, no gain over a dotnet tool.
- **Minor and patch action tags (`v1.2.0`)**: they clash with the package tag namespace, and a SHA pin gives
  consumers an exact ref.
- **A separate repo for the action**: the action is a thin wrapper tested against this repo's examples; move it only
  for a Marketplace listing or an independent version line.
- **A `jobs:` list of mappings in one step**: needs a YAML parser in the action; a `matrix` already covers it.

Tags: the action has only major tags (`v1`, `v2`); the packages use full semver tags (`vMAJOR.MINOR.PATCH[-pre]`).
`publish-nuget.yml` triggers on `v*.*.*`, so an action tag never starts a release run. The tool pin stays exact until
`Fergi.Tool` reaches 1.0; with strict semver the action could then pin a range (`--version "1.*"`) and tool patches
would reach `@v1` without an action release.

Revisit if: the action needs a Marketplace listing or its own version line (move it to its own repo), or users need
Windows runners (test and fix the script there).

## The CLI targets net10.0 (the libraries followed, see the AOT entry)

Decided 2026-12-14. `Fergi.Cli` (and the tests and benchmarks that reference it) moved from net8.0 to net10.0.
`Fergi` (netstandard2.0, net8.0) and `Fergi.Jsonata` (net8.0) are unchanged; a net10 app references them.

Why: AotAnywhere (`StuDev.AotAnywhere`) cross-compiles Native AOT for Linux, macOS and Windows from one host with Zig,
which would replace a per-platform release build matrix, and it supports net10.0+ only. AOT binaries are the plan for
the GitHub Action (download one small binary instead of `setup-dotnet` + `dotnet tool install`).

Consequences: the next `Fergi.Tool` release needs the .NET 10 runtime (alpha, so accepted). `action.yml` stays on .NET 8
for the pinned 0.1.1-alpha1 and moves with the pin. CI keeps the .NET 8 runtime for the library test projects.

Rejected:
- **Moving the libraries to net10.0**: no gain, and it would shut out net8 library users.
- **Staying on net8.0**: no cross-compiled AOT, so a runner matrix per platform.

Revisit if: AotAnywhere does not work with the F# CLI (the spike: publish linux-x64 and win-x64 from macOS and run
validate, run, JSONata, YAML and globs), then go back to net8.0.

Update 2026-12-14: the spike passed (see the AOT entry below), and everything else moved to net10.0 as well, because
net8 is out of support. `Fergi` keeps `netstandard2.0` next to `net10.0` for Fable and older consumers. The rejection
of moving the libraries above no longer holds.

## The GitHub Action downloads Native AOT release binaries

Decided 2026-12-14. The CLI is published as Native AOT binaries on each GitHub Release (`publish-gh.yml`, tag
`v*.*.*`): linux-x64, linux-arm64, osx-x64, osx-arm64, win-x64 and win-arm64, as `fergi-<version>-<rid>.tar.gz` (`.zip`
on Windows) with a `SHA256SUMS` file. One ubuntu job builds all of them with AotAnywhere (`StuDev.AotAnywhere`, Zig),
through `scripts/package-release.sh`. The action (`action.yml`) no longer sets up .NET or installs the dotnet tool: it
maps `RUNNER_OS`/`RUNNER_ARCH` to an asset, downloads it for the pinned version, checks the SHA256 and puts it on PATH
(`scripts/action-install.sh`). The `Fergi.Tool` NuGet package stays, as the dotnet tool.

Spike result: AotAnywhere works with the F# CLI. Binaries are 6 to 8 MB. The only warnings are assembly-level IL2104
and IL3053 from FSharp.Core and Jsonata.Net.Native, so the AOT publish turns `TreatWarningsAsErrors` off (the normal
build keeps it). Linux x64, arm64 and musl binaries ran validate, run, JSONata and globs under podman with output
identical to the JIT build. `PublishAot` is conditional on `FergiAot=true`: with `PackAsTool` it would make .NET 10 pack
RID-specific AOT tool packages. `InvariantGlobalization` is on, so Linux needs no ICU. The assembly stays `Fergi.Cli`
(renaming it to `fergi` collides with the `Fergi` library); the release script renames the file.

macOS: osx-arm64 is ad-hoc signed by the linker, osx-x64 is unsigned, and neither is notarized. Developer ID signing needs
an Apple account and secrets, and files fetched by `curl` (the action) carry no quarantine flag, so they run. Browser
downloads need `xattr -d com.apple.quarantine`.

Why:
- The action starts faster and needs no runtime, so no .NET version has to match the CLI's target.
- One machine and one job build every platform, so there is no runner matrix to maintain.
- The checksum file gives the action something to verify.

Rejected:
- **A Docker action**: slow to start, Linux runners only, no gain over a binary.
- **A per-OS runner matrix** (build natively on each OS): three jobs and more maintenance. It is the fallback if
  AotAnywhere stops working with the CLI.
- **Keeping setup-dotnet and the dotnet tool**: needs the .NET 10 runtime installed on every run and a NuGet restore.
- **Developer ID signing and notarization now**: not needed for the action; revisit for end users who download by browser
  (AotAnywhere supports it through `AotAnywhereSignP12File`).
- **Self-contained single-file (JIT) binaries**: about 78 MB against 6 to 8 MB.

Pin: `FERGI_TOOL_VERSION` moves together with the first net10/AOT release. The current pin, 0.1.1-alpha1, is a net8
NuGet-only package with no release assets, so `scripts/check-action-pin.sh` and the action tests fail until that release
exists. `check-action-pin.sh` now checks the release assets instead of NuGet.

Revisit if: AotAnywhere breaks on a new SDK or the F# libraries stop being AOT-friendly (use a per-OS matrix on net10);
users ask for notarized macOS binaries or musl builds.
