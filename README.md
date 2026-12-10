![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Renderer/development/docs/assets/moniker.svg)

# Diagrams — the Workshop's source-derived architectural observatory

Diagrams turns selected, explicitly supported source declarations into inspectable graph evidence. Its first domain is finite-state-machine definitions: machines, states, initial-state declarations, transitions, processing metadata, diagnostics, and source provenance.

It is an **active development repository**. Work happens on `development`; `master` remains the release-aligned branch.

## Why this repository exists

The Workshop needs diagrams that explain the system as it is actually implemented—not illustrations that merely resemble an intended architecture.

Diagrams owns the domain-specific semantics for extracting FSM definitions from C# source and projecting that evidence into renderer-neutral graph data and Mermaid. The analyzer uses Roslyn syntax analysis; it does not load or execute the consumer assembly, invoke user callbacks, or infer runtime behavior from arbitrary method names.

## Responsibility boundaries

| Owner | Responsibility |
| --- | --- |
| **Diagrams** | FSM-specific source extraction, graph semantics, provenance, unsupported-syntax diagnostics, deterministic Mermaid projection |
| **GUI** | Reusable semantic GUI model, generic source-analysis/UML contracts, data-card and presentation interactions |
| **Visualize** | General visual scenes, geometry, and visualization artifacts |
| **StoryBuilder** | Narrative framing, visitor journey, authored story, and continuity between destinations |
| **CiAi** | Governed validation/orchestration and the separately controlled Pages publication boundary |

GUI's generic UML/data-card work and Diagrams' FSM-specific extractor are complementary, not competing implementations. GUI.SVG may become an optional renderer integration; it is not the source of truth for the FSM graph and is not a prerequisite for extraction.

## Current implementation

The `MermaidGenerator` .NET 10 CLI currently:

- Extracts inline fluent string-backed FSM builder chains ending in `BuildDefinition()`.
- Recognizes the exact `SingularityBot.Behavior.BotFsmApi` named-state adapter over `FSM_API.IntegerBacked`, including its scoped alias.
- Preserves machine/state/transition metadata, source spans, and constant declaration/use-site provenance.
- Records callbacks and conditions as inert source text; it never executes them.
- Resolves only supported, unambiguous literal constants and transitive aliases.
- Emits explicit diagnostics for dynamic values, ambiguous identities, incomplete/helper-split definitions, unsupported builders, parse errors, and unresolved transition endpoints.
- Emits renderer-neutral JSON and a deterministic Mermaid projection without fabricating missing states or verified edges.

The raw integer-backed FSM_API builder is deliberately unsupported in this initial slice. Unknown wrapper APIs are not treated as supported adapters.

## Build and validate

Requires the .NET 10 SDK.

```bash
dotnet restore Diagrams.sln
dotnet build Diagrams.sln --configuration Release --no-restore
dotnet run --project MermaidGenerator/MermaidGenerator.csproj --configuration Release -- --self-test
```

The validation workflow runs those checks on pushes and pull requests targeting `development`. It also checks out a pinned SingularityBot production-source revision and verifies that real consumer FSMs are extracted, including a graph identified as `FSM_API.IntegerBacked via BotFsmApi`.

Latest successful exact-head analyzer validation before the current Observatory implementation and documentation commits: [Actions run #54](https://github.com/TrentBest/Diagrams/actions/runs/47559039986), successful at `8ae7458e65663790143c4a4ec35796bb39734cd4`. Documentation-triggered runs [#55](https://github.com/TrentBest/Diagrams/actions/runs/48441448577) and [#56](https://github.com/TrentBest/Diagrams/actions/runs/48442227108), plus [#57](https://github.com/TrentBest/Diagrams/actions/runs/48442347149), all failed before executing any job steps (`runner_id: 0`, no runner assigned). Run #56 was retried once and failed the same way. These are GitHub runner-allocation failures, not build/test results; the next exact-head run must complete before the documentation changes are considered validated.

## Extract a consumer source tree

The source directory must be an exact checkout of the repository and commit supplied to the CLI. The CLI validates the full SHA shape and records it as provenance; it does **not** independently prove that the directory matches the declared checkout.

```bash
dotnet run --project MermaidGenerator/MermaidGenerator.csproj -- \
  --source-root ../path/to/consumer-source \
  --source-repository owner/repository \
  --source-sha <full-40-character-commit-sha> \
  --output artifacts/fsm-graphs.json
```

The command writes both `fsm-graphs.json` and the sibling `fsm-graphs.mmd`. Generated files are copied into the validated Pages artifact by the workflow; they are not committed to the repository or written to the consumer repository. Artifact assembly is not deployment.

## Current limits and next steps

This is an initial syntax-based extraction slice, not a complete C# semantic or interprocedural analyzer.

- Helper-method-split builder chains are reported as unresolved rather than reconstructed.
- The analyzer does not yet use a configured Roslyn compilation/reference set for compiler-grade symbol binding.
- Runtime values, arbitrary wrappers, and unsupported integer-backed builder forms remain explicit diagnostics.
- The pinned FSM_API contract revision and pinned real-consumer fixture must be deliberately reviewed when their source contracts change.
- The browser-based Architectural Observatory and its artifact-assembly workflow now exist on `development`. Its first successful exact-head Pages artifact has not yet been verified; publication remains a separate governed action. The gallery must retain exact source revisions, link graph elements to owning source, and distinguish verified structure from unresolved evidence.

The next useful expansion is not "more diagram types at any cost." It is stronger, reviewable source provenance and consumer coverage, followed by an optional renderer adapter once GUI's generic contract is available on an accepted baseline.

## Architecture and evidence

- [Engineering overview and extraction boundary](Overview.md)
- [Architectural Observatory Pages experience brief](docs/PAGES_EXPERIENCE.md)
- [FSM_API overview diagram](FSM_API_Overview.md)
- [Validation workflow](.github/workflows/dotnet.yml)
- [Source extraction work and acceptance criteria](https://github.com/TrentBest/Diagrams/issues/2)
- [GUI reusable UML contract discussion](https://github.com/TrentBest/TheSingularityWorkshop.GUI/issues/46)
- [Workshop ecosystem story vision](https://github.com/TrentBest/StoryBuilder/blob/development/docs/ECOSYSTEM_STORY_VISION.md)

## Status

**Active engineering / source-derived FSM diagrams.** No package release or public Pages deployment is claimed. Narrative placement and a public diagram gallery remain coordination and delivery work, not completed capabilities.
