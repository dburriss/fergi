# How to run a mapping from the command line

`fergi` runs a mapping file. Flags and exit codes are in the [CLI reference](../reference/cli.md).

## Install it

The command is `fergi`. Pick one of two ways.

**A binary** (no .NET needed). Each [GitHub Release](https://github.com/dburriss/fergi/releases) has Native AOT builds
(about 6 to 8 MB) for linux-x64, linux-arm64, osx-arm64, osx-x64, win-x64 and win-arm64, named
`fergi-<version>-<rid>.tar.gz` (`.zip` on Windows), and a `SHA256SUMS` file.

```
VERSION=0.2.0-alpha1 RID=linux-x64
curl -fsSLO "https://github.com/dburriss/fergi/releases/download/v$VERSION/fergi-$VERSION-$RID.tar.gz"
curl -fsSLO "https://github.com/dburriss/fergi/releases/download/v$VERSION/SHA256SUMS"
grep "fergi-$VERSION-$RID.tar.gz" SHA256SUMS | shasum -a 256 -c -
tar -xzf "fergi-$VERSION-$RID.tar.gz" && sudo mv fergi /usr/local/bin/
```

On macOS the binary is ad-hoc signed, not notarized. A download in a browser is quarantined by Gatekeeper; clear it
with `xattr -d com.apple.quarantine fergi`. `curl` does not set the flag.

**A dotnet tool.** The package is `Fergi.Tool`. It needs the .NET 10 runtime or newer.

```
dotnet tool install --global Fergi.Tool --prerelease     # while the version is 0.1.0-alpha.*
dotnet tool update --global Fergi.Tool --prerelease
```

From source:

```
dotnet run --project src/Fergi.Cli -c Release -- run ...
dotnet pack src/Fergi.Cli -c Release -o out
dotnet tool install --tool-path tools --add-source out Fergi.Tool --prerelease
```

## Run it

```
fergi validate mapping.yaml
fergi run mapping.yaml -i defaults/org.yaml -i team=teams/energy.yaml -i service=svc/billing.yaml -o deploy/billing.yaml
fergi run catalog.yaml -l repos="repos/*/service.yaml" -o catalog/services.yaml
fergi run mapping.yaml -i org=defaults/org.yaml -o out.yaml --dry-run
```

`--dry-run` prints the changes against the current output and writes nothing.

`fergi --version` prints the package version and the commit it was built from.
