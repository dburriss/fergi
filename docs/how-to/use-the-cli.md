# How to run a mapping from the command line

Use this when you have YAML or JSON files and want `fergi` to merge and reshape them into one output file. You need
`fergi` installed ([how to install the command line](install-the-cli.md)). Every flag and exit code is in the
[CLI reference](../reference/cli.md); every rule is in the [mapping reference](../reference/mapping.md).

The example merges org-wide defaults with one service file and writes a deploy file. Run the commands from the
folder that holds the files.

## Steps

1. Have the input files. `defaults/org.yaml`:

   ```yaml
   owner: platform
   replicas: 2
   labels:
     team: platform
   ```

   `services/billing.yaml`:

   ```yaml
   name: billing
   replicas: 4
   labels:
     team: finance
   ```

2. Write the mapping file, `mappings/deploy.yaml`. It names two inputs, `org` and `service`, merges them (later
   wins), copies the service name to `/metadata/name` and sets `/kind` if it is missing:

   ```yaml
   version: 1
   inputs: [org, service]
   rules:
     - layer: [org, service]
     - copy: { from: "service:/name", to: /metadata/name }
     - defaultTo: { to: /kind, value: service }
   ```

3. Check the mapping. This reads no inputs:

   ```
   fergi validate mappings/deploy.yaml
   ```

   ```
   ok
   ```

4. Run it. `-i` binds a file to an input: `-i defaults/org.yaml` binds `org` (the file name without its
   extension), and `-i service=services/billing.yaml` names the input explicitly. `-o` is the file to write:

   ```
   fergi run mappings/deploy.yaml -i defaults/org.yaml -i service=services/billing.yaml -o deploy/billing.yaml
   ```

   ```
   org <- defaults/org.yaml
   service <- services/billing.yaml
   wrote deploy/billing.yaml
   ```

5. Read the output, `deploy/billing.yaml`:

   ```yaml
   owner: platform
   replicas: 4
   labels:
     team: finance
   name: billing
   metadata:
     name: billing
   kind: service
   ```

   The output format follows the extension: `-o deploy/billing.json` writes the same document as JSON. Inputs may
   mix YAML and JSON.

## Preview a change before writing it

Add `--dry-run` to print what would change in the existing output and write nothing. After changing `replicas` in
`services/billing.yaml` to `6`:

```
fergi run mappings/deploy.yaml -i defaults/org.yaml -i service=services/billing.yaml -o deploy/billing.yaml --dry-run
```

```
org <- defaults/org.yaml
service <- services/billing.yaml
set /replicas
1 change(s) to deploy/billing.yaml (dry run, nothing written)
```

## When it fails

`fergi` exits with 1 and writes nothing. Errors go to stderr, with the file, line and column when there is one.
Leaving out the `service` input:

```
mapping.inputMissing: Input 'service' has no entry in Files
```

A mistake in the mapping file, here `to: metadata/name` (no leading `/`) on line 5:

```
mappings/deploy.yaml:5:40: path.invalid: Selector must be empty or start with '/': metadata/name
```

## Related

- To build one file from many (`-l`), see [how to build one document from many files](aggregate-files.md).
- To check a mapping in more detail, see [how to validate a mapping](validate-a-mapping.md).
