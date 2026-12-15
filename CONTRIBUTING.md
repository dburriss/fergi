# Contributing to Fergi

This covers working on this repo: building, testing and releasing. To use Fergi, see the [README](README.md). How the
pieces fit is in [ARCHITECTURE.md](ARCHITECTURE.md); current state and decisions are in [STATUS.md](STATUS.md) and
[DECISIONS.md](DECISIONS.md). Coding agents also follow [AGENTS.md](AGENTS.md).

## Build and test

Use this when you have changed the code in this repo and need to check it before a commit or a release. You need the
.NET 10 SDK; the Fable run also needs `bun` (or `node`) and Python 3.12 or newer. The first run of each needs network
to restore tools and packages.

### Steps

1. Build. Expect 0 warnings:

   ```
   dotnet build Fergi.slnx -c Release
   ```

2. Run the .NET tests:

   ```
   dotnet test Fergi.slnx -c Release
   ```

   To run one project: `dotnet test tests/Fergi.Tests -c Release`.

3. Run the shared tests under Fable, on JavaScript and Python. This takes several minutes:

   ```
   scripts/fable-test.sh all
   ```

   To run one target: `scripts/fable-test.sh js` or `scripts/fable-test.sh python`. Setup and troubleshooting are in
   [fable.md](docs/fable.md).

4. If you changed the mapping file form (`Mapping.toNode`, `Mapping.ofNode`) or `docs/mapping.schema.json`, check the
   schema against the library (needs Python 3.10 or newer):

   ```
   scripts/mapping-schema.sh
   ```

5. If you changed anything to do with JSONata, run the conformance suite on .NET, JavaScript and Python (see
   [its README](tests/jsonata-conformance/README.md)):

   ```
   scripts/jsonata-conformance.sh
   ```

   To run one runtime: `scripts/jsonata-conformance.sh check js`.

The scripts in `examples/` run each feature against the build; see [examples/README.md](examples/README.md).

### Install a local build of the tool

To try your changes as the `fergi` command, pack the current source with a patch-bumped alpha version and install it
as a global tool:

```
scripts/install-alpha.sh
```

`scripts/install-alpha.sh --dry-run` prints what it would do. With the version at `0.1.2-beta1`:

```
fsproj version : 0.1.2-beta1
alpha version  : 0.1.3-alpha
```

followed by the `dotnet clean`, `dotnet pack`, `dotnet tool uninstall` and `dotnet tool install` commands it would
run.

## Release the packages

Use this to publish a new version of `Fergi`, `Fergi.Jsonata` and `Fergi.Tool` to NuGet, with the `fergi` binaries
on a GitHub Release. The three packages share one version, `<Version>` in `Directory.Build.props`. Pushing a tag
`v<version>` starts the publishing workflows; nothing is published from your machine. To release the GitHub Action
afterwards, see [release the GitHub Action](#release-the-github-action).

### Steps

1. Make sure `CHANGELOG.md` has the changes under `## [Unreleased]` and the working tree builds and tests (see
   [build and test](#build-and-test)).

2. Rehearse the release. This changes nothing on disk or in git:

   ```
   scripts/publish.sh --dry-run
   ```

3. Run it:

   ```
   scripts/publish.sh
   ```

   It builds and tests, asks for the next version (major, minor or patch, and an optional prerelease suffix such as
   `beta1`), sets `<Version>` and `<PackageReleaseNotes>` in `Directory.Build.props`, commits, tags `v<version>` and
   offers to push. For a stable version it also moves the `Unreleased` entries in `CHANGELOG.md` to a new version
   section; a prerelease leaves them under `Unreleased`.

4. Push the commit and the tag if you did not let the script do it. The tag push runs two workflows:

   - `.github/workflows/publish-nuget.yml` checks that the tag equals `<Version>`, builds, tests, packs the three
     packages and pushes them to nuget.org with Trusted Publishing (no API key is stored).
   - `.github/workflows/publish-gh.yml` builds the Native AOT `fergi` binaries and attaches them, with
     `SHA256SUMS`, to a GitHub Release for the tag.

   Both run only on full semver tags (`vMAJOR.MINOR.PATCH`, with an optional `-prerelease`), so the action's major
   tags such as `v1` never start them.

When there are no `Unreleased` changes, `scripts/publish.sh` offers to retag the latest commit with the current
version instead, which force-pushes the tag if you push.

The `Fnode` packages that Fergi depends on are not released from this repo.

## Release the GitHub Action

Use this to make `dburriss/fergi@v1` run a newer `fergi`. The action does not choose a version at run time:
`action.yml` pins `FERGI_TOOL_VERSION`, the `Fergi.Tool` version whose binaries it downloads, and
`FERGI_MAPPING_VERSION`, the `version:` it adds to inline mappings. Consumers get a change only when the `v1` tag
moves. Why it is pinned is in
[DECISIONS.md](DECISIONS.md#the-github-action-pins-the-cli-and-fans-out-with-for-each).

### Steps

1. Release the packages first ([release the packages](#release-the-packages)) and wait for the GitHub
   Release to have its binaries. The pin can only name a version whose release assets exist.

2. In `action.yml`, set `FERGI_TOOL_VERSION` to that version:

   ```yaml
         env:
           FERGI_TOOL_VERSION: 0.1.2-beta1
           FERGI_MAPPING_VERSION: "1"
   ```

3. Check the pin. This needs network; it checks that the release has an asset for every platform in `SHA256SUMS`
   and that `FERGI_MAPPING_VERSION` matches `docs/mapping.schema.json`:

   ```
   scripts/check-action-pin.sh
   ```

   ```
   ok: the v0.1.2-beta1 release has binaries for every platform; mapping version 1 matches the schema
   ```

   CI runs the same check as the `pin` job in `.github/workflows/action-test.yml`.

4. Commit and push the change, and let `action-test.yml` pass.

5. Move the major tag to that commit:

   ```
   git tag -f v1 && git push -f origin v1
   ```

There are no minor or patch tags for the action; consumers who need an exact version pin a commit SHA. To roll back,
move `v1` to the previous release commit the same way.

### When the mapping version changes

A new `FERGI_MAPPING_VERSION` can break inline mappings that rely on the version the action adds, so release it as a
new major: tag `v2` and leave `v1` where it is.
