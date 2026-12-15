# How to install the `fergi` command line

Use this when you want to run mapping files from a terminal or a script. Pick one of the three ways below. To run a
mapping once it is installed, see [how to run a mapping from the command line](use-the-cli.md).

## Install a binary (no .NET needed)

Each [GitHub Release](https://github.com/dburriss/fergi/releases) has Native AOT builds for `linux-x64`,
`linux-arm64`, `osx-arm64`, `osx-x64`, `win-x64` and `win-arm64`, named `fergi-<version>-<rid>.tar.gz` (`.zip` on
Windows), next to a `SHA256SUMS` file.

1. Set the version and your platform:

   ```
   VERSION=0.1.2-beta1 RID=osx-arm64
   ```

2. Download the archive and the checksums, and check the archive:

   ```
   curl -fsSLO "https://github.com/dburriss/fergi/releases/download/v$VERSION/fergi-$VERSION-$RID.tar.gz"
   curl -fsSLO "https://github.com/dburriss/fergi/releases/download/v$VERSION/SHA256SUMS"
   grep "fergi-$VERSION-$RID.tar.gz" SHA256SUMS | shasum -a 256 -c -
   ```

   ```
   fergi-0.1.2-beta1-osx-arm64.tar.gz: OK
   ```

3. Unpack it and put `fergi` on your `PATH`:

   ```
   tar -xzf "fergi-$VERSION-$RID.tar.gz" && sudo mv fergi /usr/local/bin/
   ```

4. Check it:

   ```
   fergi --version
   ```

   ```
   fergi 0.1.2-beta1
   commit: 0683288355b572438b25fef311d12c518ddd6efd
   ```

On macOS the binary is ad-hoc signed, not notarized. If you downloaded it in a browser, Gatekeeper quarantines it;
clear that with `xattr -d com.apple.quarantine fergi`. `curl` does not set the flag.

## Install the dotnet tool

The package is `Fergi.Tool` and needs the .NET 10 runtime or newer. It is a pre-release, so pass `--prerelease`.

```
dotnet tool install --global Fergi.Tool --prerelease
fergi --version
```

To update it later: `dotnet tool update --global Fergi.Tool --prerelease`.

## Run it from a checkout

From the repo root, put the arguments after `--`:

```
dotnet run --project src/Fergi.Cli -c Release -- --version
```

To install your local build as a global tool, see
[how to build and test Fergi](build-and-test.md#install-a-local-build-of-the-tool).
