# How to build, test and release

## Build and test

```
dotnet build Fergi.slnx -c Release
dotnet test Fergi.slnx -c Release
scripts/fable-test.sh all        # JS (bun) and Python; slow, needs network the first time
```

`examples/readme.fsx` is a runnable script of the library snippets (`dotnet fsi examples/readme.fsx` after a
build). It uses toy data, so a few runs print an error on purpose.

## Release

Releases are tag-driven (`.github/workflows/publish-nuget.yml`, NuGet Trusted Publishing, no API key). The
`Fergi` and `Fergi.Tool` packages share one version, `<Version>` in `Directory.Build.props`.

- `scripts/publish.sh` (interactive; `--dry-run` to rehearse) rolls `CHANGELOG.md`, bumps that version,
  commits, tags `v<version>` and offers to push. The tag push publishes. CI fails if the tag differs from the
  repo version.
- `scripts/install-alpha.sh` packs and installs a local alpha of the tool for trying it out.
- The `Fnode*` packages are released separately.

## Release the GitHub Action

`action.yml` pins the tool it installs: `FERGI_TOOL_VERSION` (a `Fergi.Tool` version on nuget.org) and
`FERGI_MAPPING_VERSION` (the `version:` added to inline mappings). They change only by a deliberate commit, in this
order:

1. Publish the tool (above). The pin can only name a version that is already on nuget.org.
2. Set `FERGI_TOOL_VERSION` in `action.yml` to it and run `scripts/check-action-pin.sh` (needs network; CI runs it
   as the `pin` job in `.github/workflows/action-test.yml`).
3. Tag the action: move the major tag to the release commit (`git tag -f v1 && git push -f origin v1`). There are no
   minor or patch action tags; consumers who need an exact version pin the commit SHA. A change of
   `FERGI_MAPPING_VERSION` can break existing inline mappings, so it is a new major, `v2`, and `v1` stays where it is.
   To roll back, move `v1` to the previous commit.

The action's tags (`v1`, `v2`) and the package tags (`v0.1.1-alpha1`, `v1.0.0`) do not clash: `publish-nuget.yml` runs
only on `v*.*.*`, which a bare major never matches. Package tags must be full semver (`vMAJOR.MINOR.PATCH`, with an
optional `-prerelease`).
