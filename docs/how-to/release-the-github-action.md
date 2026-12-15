# How to release the GitHub Action

Use this to make `dburriss/fergi@v1` run a newer `fergi`. The action does not choose a version at run time:
`action.yml` pins `FERGI_TOOL_VERSION`, the `Fergi.Tool` version whose binaries it downloads, and
`FERGI_MAPPING_VERSION`, the `version:` it adds to inline mappings. Consumers get a change only when the `v1` tag
moves. Why it is pinned is in
[DECISIONS.md](../../DECISIONS.md#the-github-action-pins-the-cli-and-fans-out-with-for-each).

## Steps

1. Release the packages first ([how to release the Fergi packages](release-packages.md)) and wait for the GitHub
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

## When the mapping version changes

A new `FERGI_MAPPING_VERSION` can break inline mappings that rely on the version the action adds, so release it as a
new major: tag `v2` and leave `v1` where it is.
