/// The inputs every benchmark runs over. Generated, so the size is a parameter and nothing is checked in:
/// `Entries` is how many ports and labels a service document has (a document of a few dozen lines up to
/// a few thousand).
module Fergi.Benchmarks.Workload

open System
open System.IO
open Fnode
open Fergi

/// The organisation defaults: a handful of scalars and a small list.
let org: Node =
    Obj [ "team", Str "platform"
          "region", Str "eu-west-1"
          "replicas", Int 2L
          "tags", Arr [ Str "managed"; Str "internal" ] ]

/// One service document with `entries` ports and `entries` labels.
let service (name: string) (entries: int) : Node =
    Obj [ "name", Str name
          "owner", Str "billing-team"
          "first", Str "Ada"
          "last", Str "Lovelace"
          "internal", Obj [ "note", Str "not for output" ]
          "ports", Arr [ for i in 1..entries -> Obj [ "name", Str("port" + string i); "port", Int(int64 (8000 + i)) ] ]
          "labels", Obj [ for i in 1..entries -> ("label" + string i, Str("value" + string i)) ] ]

/// Layer org and service, then reshape: the usual rule kinds in one mapping. `listsBy` lets the ports merge by name.
let deployMapping = """
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]
  - listsBy: { path: /ports, key: name }
  - copy: { from: "service:/name", to: /metadata/name }
  - defaultTo: { to: /kind, value: service }
  - rename: { from: /owner, to: /metadata/owner }
  - drop: { path: /internal }
  - compute:
      to: /contact
      fn: join
      args:
        - { value: " " }
        - { from: "service:/first" }
        - { from: "service:/last" }
"""

/// The same mapping plus JSONata: a computed value over the ports and an ensure predicate over the output.
let jsonataMapping = """
version: 1
inputs: [org, service]
rules:
  - layer: [org, service]
  - copy: { from: "service:/name", to: /metadata/name }
  - compute:
      to: /portTotal
      fn: jsonata
      args:
        - { value: "$sum(ports.port)" }
        - { from: "service:" }
ensure:
  - name: has a name
    jsonata: 'metadata.name != null'
"""

/// One entry per service file, sorted by name.
let catalogMapping = """
version: 1
inputs: []
inputLists: [services]
rules:
  - collect:
      input: services
      into: /services
      sortBy: /name
      entry:
        - copy: { from: "services:/name", to: /name }
        - copy: { from: "services:/owner", to: /owner }
        - compute:
            to: /title
            fn: upper
            args:
              - { from: "services:/name" }
"""

/// Read mapping text (YAML) the way the CLI does. A bad mapping stops the benchmark setup, not a measurement.
let readMapping (text: string) : Mapping =
    match Fnode.Yaml.format.Parse text |> Result.bind Mapping.ofParsed with
    | Ok m -> m
    | Error errs -> failwithf "benchmark mapping is invalid: %A" (errs |> List.map (fun e -> e.Message))

/// Where the inputs of a run live, for an in-memory loader or the real file system.
let files (org: string) (service: string) (output: string) : Files =
    { Inputs = Map.ofList [ "org", org; "service", service ]
      InputLists = Map.empty
      Output = output }

/// A scratch folder with the documents written out in both formats, plus mapping files and `count` service
/// files for a list input.
type Workspace =
    { Dir: string
      OrgYaml: string
      ServiceYaml: string
      ServiceJson: string
      DeployMapping: string
      JsonataMapping: string
      CatalogMapping: string
      /// A glob that matches every file in `Services`.
      ServicesGlob: string
      Services: string list
      Out: string }

let createWorkspace (entries: int) (count: int) : Workspace =
    let dir = Path.Combine(Path.GetTempPath(), "fergi-bench-" + Guid.NewGuid().ToString("N"))
    let servicesDir = Path.Combine(dir, "services")
    Directory.CreateDirectory servicesDir |> ignore
    let write (name: string) (text: string) =
        let p = Path.Combine(dir, name)
        File.WriteAllText(p, text)
        p
    let svc = service "billing" entries
    let services =
        [ for i in 1..count ->
              let p = Path.Combine(servicesDir, sprintf "svc%04d.yaml" i)
              File.WriteAllText(p, Fnode.Yaml.format.Print(service (sprintf "svc%04d" i) 3))
              p ]
    { Dir = dir
      OrgYaml = write "org.yaml" (Fnode.Yaml.format.Print org)
      ServiceYaml = write "billing.yaml" (Fnode.Yaml.format.Print svc)
      ServiceJson = write "billing.json" (Fnode.Json.format.Print svc)
      DeployMapping = write "deploy.yaml" deployMapping
      JsonataMapping = write "jsonata.yaml" jsonataMapping
      CatalogMapping = write "catalog.yaml" catalogMapping
      ServicesGlob = Path.Combine(servicesDir, "*.yaml")
      Services = services
      Out = Path.Combine(dir, "out", "result.yaml") }

let deleteWorkspace (w: Workspace) =
    try Directory.Delete(w.Dir, true) with _ -> ()
