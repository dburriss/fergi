# How to release the Fergi packages

Use this to publish a new version of `Fergi`, `Fergi.Jsonata` and `Fergi.Tool` to NuGet, with the `fergi` binaries
on a GitHub Release. The three packages share one version, `<Version>` in `Directory.Build.props`. Pushing a tag
`v<version>` starts the publishing workflows; nothing is published from your machine. To release the GitHub Action
afterwards, see [how to release the GitHub Action](release-the-github-action.md).

## Steps

1. Make sure `CHANGELOG.md` has the changes under `## [Unreleased]` and the working tree builds and tests (see
   [how to build and test Fergi](build-and-test.md)).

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
