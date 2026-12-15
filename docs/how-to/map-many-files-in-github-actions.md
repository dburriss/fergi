# How to map many files in GitHub Actions, one output each

Use this when one mapping should run over every file a glob matches, for example a deploy file for each service
file, in a single workflow step. It extends [how to run a mapping in GitHub Actions](use-the-github-action.md); the
options are in the [action reference](../reference/github-action.md#for-each).

The example writes `deploy/auth.yaml` and `deploy/billing.yaml` from these files.

`defaults/org.yaml`, shared by every run:

```yaml
owner: platform
replicas: 2
labels:
  team: platform
```

`services/auth.yaml`:

```yaml
name: auth
labels:
  team: identity
```

`services/billing.yaml`:

```yaml
name: billing
replicas: 4
labels:
  team: finance
```

`mappings/deploy.yaml`:

```yaml
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]
  - copy: { from: "service:/name", to: /metadata/name }
  - defaultTo: { to: /kind, value: service }
```

## Steps

1. Set `for-each` to the glob and `for-each-input` to the mapping input each file binds to. Inputs shared by every
   run go in `inputs`. `output` is a template: `{name}` is the matched file's name without its extension.

   ```yaml
   steps:
     - uses: actions/checkout@v5
     - id: map
       uses: dburriss/fergi@v1
       with:
         mapping-file: mappings/deploy.yaml
         for-each: services/*.yaml
         for-each-input: service
         inputs: org=defaults/org.yaml
         output: deploy/{name}.yaml
   ```

   The step runs `fergi` once per file, in path order, in one log group each:

   ```
   ::group::fergi run services/auth.yaml -> deploy/auth.yaml
   org <- defaults/org.yaml
   service <- services/auth.yaml
   wrote deploy/auth.yaml
   ::endgroup::
   ::group::fergi run services/billing.yaml -> deploy/billing.yaml
   org <- defaults/org.yaml
   service <- services/billing.yaml
   wrote deploy/billing.yaml
   ::endgroup::
   for-each: 2 file(s), 0 failed
   ```

   `deploy/auth.yaml`:

   ```yaml
   owner: platform
   replicas: 2
   labels:
     team: identity
   name: auth
   metadata:
     name: auth
   kind: service
   ```

2. Use the files. The step output `output-paths` lists the absolute path of every file written, one per line:

   ```yaml
     - run: echo "${{ steps.map.outputs.output-paths }}"
   ```

## When files are in different folders

If two matched files have the same name, such as `services/*/service.yaml`, they would write the same output and the
step fails before running anything:

```
::error::for-each: more than one file would write the same output (use {dir} in output to keep folders apart): deploy/service.yaml
```

Add `{dir}`, the matched file's folder, to the template: with `output: deploy/{dir}/{name}.yaml`,
`services/a/service.yaml` is written to `deploy/services/a/service.yaml`. Globs support `*` and `?` in any path
segment, not `**`.

## When a file fails

One bad file does not stop the others. Every file is run, the good outputs are written, and the step fails at the
end naming the files that failed. With a `services/broken.yaml` that does not parse, the log ends with:

```
::group::fergi run services/broken.yaml -> deploy/broken.yaml
org <- defaults/org.yaml
service <- services/broken.yaml
services/broken.yaml:1:7: parse: input service: Unclosed flow sequence — missing ']'
::endgroup::
for-each: 3 file(s), 1 failed
::error::fergi failed for: services/broken.yaml
```

For a few different mappings rather than many files, a workflow `matrix` also works, but each entry gets its own
runner and its own download of `fergi`.
