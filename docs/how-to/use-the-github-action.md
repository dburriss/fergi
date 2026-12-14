# How to run a mapping in GitHub Actions

The action downloads the `fergi` command line and runs a mapping over files in your repo. Every input, flag and
output is in the [action reference](../reference/github-action.md); for what the command does, see the
[CLI reference](../reference/cli.md).

It needs a checkout first. It runs on Linux, macOS and Windows runners (x64 or arm64) and needs no .NET on the runner:
it downloads a Native AOT `fergi` binary from the GitHub Release.

```yaml
steps:
  - uses: actions/checkout@v5
  - uses: dburriss/fergi@v1
    with:
      mapping-file: mappings/deploy.yaml
      inputs: |
        org=defaults/org.yaml
        service=svc/billing.yaml
      output: deploy/billing.yaml
```

The step fails if the mapping is invalid, an input is missing, or `ensure` fails. Errors are printed as
`file:line:col: code: message`.

## Pick a version

`@v1` follows the latest `v1` release; there are no minor or patch tags. To never change, pin a commit SHA
(`dburriss/fergi@<sha>`). Each action release pins one `fergi` version, so the same ref always runs the same tool;
there is no input to choose it. The binary is checked against the release's `SHA256SUMS` before it is used.

## Write the mapping inline

Put the mapping in the workflow instead of a file. Leave out `version:`; the action adds it.

```yaml
- uses: dburriss/fergi@v1
  with:
    mapping: |
      inputs: [service]
      rules:
        - copy: { from: "service:/name", to: /metadata/name }
        - defaultTo: { to: /kind, value: service }
    inputs: service=svc/billing.yaml
    output: deploy/billing.yaml
```

Set `mapping` or `mapping-file`, not both. An inline mapping that sets its own `version:` keeps it.

## Run in a folder

Everything is relative to `working-directory`, which is the repo root by default: the mapping file, the inputs and
the output.

```yaml
- uses: dburriss/fergi@v1
  with:
    working-directory: services/billing
    mapping-file: mapping.yaml
    inputs: org=../../defaults/org.yaml
    output: out/deploy.yaml
```

## Build one file from many

`input-lists` binds a list input (`inputLists` in the mapping). Globs are expanded and sorted by path.

```yaml
- uses: dburriss/fergi@v1
  with:
    mapping-file: mappings/catalog.yaml
    input-lists: services=repos/*/service.yaml
    output: catalog/services.yaml
```

## Map many files, one output each

`for-each` runs the mapping once for every file a glob matches, all in the one step on the one runner. Each file
binds to the input named by `for-each-input`. `output` becomes a template: `{name}` is the file name without its
extension, and `{dir}` is the matched file's folder.

```yaml
- uses: dburriss/fergi@v1
  with:
    mapping-file: mappings/service.yaml
    for-each: services/*.yaml
    for-each-input: service
    inputs: org=defaults/org.yaml          # shared by every run
    output: deploy/{name}.yaml
```

`services/auth.yaml` is written to `deploy/auth.yaml`. To keep the folders, use `output: deploy/{dir}/{name}.yaml`.

- **`output` must contain `{name}`.** Otherwise every run would write the same file, and the step fails.
- **Two files that would write the same path fail the step before anything runs.** Add `{dir}` to tell them apart.
- **A glob that matches nothing fails the step.** Globs support `*` and `?` in any path segment, not `**`.
- **One bad file does not stop the others.** Every file is run, the good outputs are written, and the step fails at
  the end naming the files that failed.
- **`output-paths`** lists every file written, one per line.

To run a few different mappings, a workflow `matrix` also works, but each entry gets its own runner and its own
binary download. Use `for-each` when it is many files for one mapping.

## Use the written files

```yaml
- id: map
  uses: dburriss/fergi@v1
  with:
    mapping-file: mappings/service.yaml
    for-each: services/*.yaml
    for-each-input: service
    inputs: org=defaults/org.yaml
    output: deploy/{name}.yaml
- run: echo "${{ steps.map.outputs.output-paths }}"
```

The action writes files in the workspace and does not commit or upload them. Follow it with
`actions/upload-artifact` or a commit step.

## Preview without writing

`dry-run: true` prints the changes against the current output and writes nothing, so the outputs are empty.
