# How to build and test Fergi

Use this when you have changed the code in this repo and need to check it before a commit or a release. You need the
.NET 10 SDK; the Fable run also needs `bun` (or `node`) and Python 3.12 or newer. The first run of each needs network
to restore tools and packages.

## Steps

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
   [fable.md](../fable.md).

4. If you changed the mapping file form (`Mapping.toNode`, `Mapping.ofNode`) or `docs/mapping.schema.json`, check the
   schema against the library (needs Python 3.10 or newer):

   ```
   scripts/mapping-schema.sh
   ```

5. If you changed anything to do with JSONata, run the conformance suite on .NET, JavaScript and Python (see
   [its README](../../tests/jsonata-conformance/README.md)):

   ```
   scripts/jsonata-conformance.sh
   ```

   To run one runtime: `scripts/jsonata-conformance.sh check js`.

The scripts in `examples/` run each feature against the build; see [examples/README.md](../../examples/README.md).

## Install a local build of the tool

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
