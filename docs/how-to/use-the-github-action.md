# How to run a mapping in GitHub Actions

Use this when a workflow should build a file from YAML or JSON files in your repo, for example a deploy file from
org defaults and a service file. The action downloads the `fergi` binary for the runner (Linux, macOS or Windows,
x64 or arm64; no .NET needed) and runs one mapping. Every input and output is in the
[action reference](../reference/github-action.md).

The example uses these files in the repo.

`defaults/org.yaml`:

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

`mappings/deploy.yaml`, which merges the two (later wins), copies the service name to `/metadata/name` and sets
`/kind` if it is missing:

```yaml
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]
  - copy: { from: "service:/name", to: /metadata/name }
  - defaultTo: { to: /kind, value: service }
```

## Steps

1. Add a step that uses `dburriss/fergi@v1` after `actions/checkout`. Bind each mapping input to a file in `inputs`,
   one `name=file` per line, and set `output`. Paths are relative to the repo root.

   ```yaml
   steps:
     - uses: actions/checkout@v5
     - id: map
       uses: dburriss/fergi@v1
       with:
         mapping-file: mappings/deploy.yaml
         inputs: |
           org=defaults/org.yaml
           service=services/billing.yaml
         output: deploy/billing.yaml
   ```

   The step installs `fergi`, validates the mapping, then runs it. The run prints:

   ```
   ok
   org <- defaults/org.yaml
   service <- services/billing.yaml
   wrote deploy/billing.yaml
   ```

   and `deploy/billing.yaml` in the workspace is:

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

2. Use the file. The action writes it in the workspace and does not commit or upload it. Its absolute path is the
   step output `output-path`:

   ```yaml
     - uses: actions/upload-artifact@v4
       with:
         name: deploy
         path: ${{ steps.map.outputs.output-path }}
   ```

If the mapping is invalid, an input is missing, or an `ensure` check fails, the step fails and writes nothing. Errors
are printed as `file:line:col: code: message` where the position is known; with `to: metadata/name` on line 5 of
the mapping: `mappings/deploy.yaml:5:40: path.invalid: Selector must be empty or start with '/': metadata/name`.

## Variations

- **Mapping in the workflow.** Replace `mapping-file` with `mapping` and the YAML of the mapping, without `version:`
  (the action adds it). Set one of the two, not both.

  ```yaml
  - uses: dburriss/fergi@v1
    with:
      mapping: |
        inputs: [org, service]
        rules:
          - layer: [org, service]
          - copy: { from: "service:/name", to: /metadata/name }
          - defaultTo: { to: /kind, value: service }
      inputs: |
        org=defaults/org.yaml
        service=services/billing.yaml
      output: deploy/billing.yaml
  ```

- **Preview only.** `dry-run: true` prints the changes against the existing output and writes nothing.
- **Paths from a subfolder.** `working-directory: services/billing` makes the mapping file, the inputs and the output
  relative to that folder.
- **Many files into one.** `input-lists: services=repos/*/service.yaml` binds a list input; see
  [how to build one document from many files](aggregate-files.md).
- **One output per file.** See [how to map many files in GitHub Actions](map-many-files-in-github-actions.md).

`@v1` follows the latest `v1` release, and each release pins one `fergi` version. To never change, pin a commit SHA
(`dburriss/fergi@<sha>`). See [versions](../reference/github-action.md#versions).
