# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Changed

- The `fergi` command line (`Fergi.Tool`) targets net10.0 and needs the .NET 10 runtime, so it can be built as Native AOT
  for every platform from one machine. The `Fergi` library targets are unchanged.
- Fergi depends on the `Fnode.Core`, `Fnode.Json` and `Fnode.Yaml` NuGet packages (0.2.0 or newer) instead of in-repo
  copies; the document core now lives in its own repository.
- The command line is built on Flap instead of Argu. `--version` prints `fergi <version>` and the commit on a second
  line; `--help` and `--version` are flags only (no `help` or `version` command). Usage and help text changed.

### Added

- `fergi completion <shell>` prints a shell completion script.
- `fergi` command line, packaged as the .NET tool `Fergi.Tool` (needs the .NET 8 runtime or newer): `validate` and
  `run` for mapping files, with named inputs, input lists with globs, one output, `--dry-run` and `--version`.
- `Fergi` library: mapping builders, plans, policies and errors with positions, over the `Fnode.Core` document core.
- JSONata computed values and `ensure` predicates for mappings, bundled in `Fergi.Tool` (`Fergi.Jsonata` is not published yet).
- GitHub Action (`action.yml`, `uses: dburriss/fergi@v1`): runs a mapping, inline or from a file, in a working
  directory, with inputs, input lists and one output; `for-each` runs it once per matched file in one step
  (`output` is a `{name}` / `{dir}` template). Each release pins the `fergi` version it installs.
- Releases are tag-driven: a `v*.*.*` tag publishes `Fergi` and `Fergi.Tool` to NuGet through Trusted Publishing.
