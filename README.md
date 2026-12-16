![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Renderer/development/docs/assets/moniker.svg)

# Diagrams — the Workshop's source-derived architectural observatory

<https://trentbest.github.io/Diagrams/> — **Enter the live Architectural Observatory.**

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
| **CiAi** | Repository manifests and dependency-graph semantics, governed validation/orchestration, and the separately controlled Pages publication boundary |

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

The validation workflow runs those checks on pushes and pull requests targeting `development`. It also checks out the exact pinned SingularityBot production-source revision `19b0d93134cb1b46465d2cb52f8121c32957ef3c` and verifies that real consumer FSMs are extracted, including graphs identified as `FSM_API.IntegerBacked via BotFsmApi`. The FSM_API factory/builder contract is separately pinned to `7fd35ec00ad43762dc780f688f4c64a5f64fff31`; that pin is deliberate because the source declarations used by the extractor remain unchanged. Before extraction, CI compares the consumer checkout's `git rev-parse HEAD` with the single pinned SHA and passes that observed SHA to the analyzer; the CLI itself validates SHA shape but does not independently verify a checkout.

**Initial implementation validation and publication:** [Actions run #69](https://github.com/TrentBest/Diagrams/actions/runs/48446958966) passed on `84147b7a2a218ecdd5e9b0a7e7a1e5a730a63d14`, including build, extractor fixtures, pinned SingularityBot checkout, real-consumer extraction, Pages artifact assembly/upload, and the CiAi Pages deployment. The deployed artifact contains 21 machines, 73 states, 124 transitions, and 5 explicit diagnostics. Artifact SHA-256: `8e568a1a8a00759c241b601a93962e0735be0ac4e003afcbc8b34a8f622d573c`. The documentation alignment was then revalidated and redeployed by [run #70](https://github.com/TrentBest/Diagrams/actions/runs/48447225054). The source-derived Observatory implementation and Pages deployment baseline passed in [run #86](https://github.com/TrentBest/Diagrams/actions/runs/48675915132), which passed on `e376bf604192d17f05bf01965c523efed767b2db` (build, extractor fixtures, pinned real-consumer extraction, provenance/artifact checks, and the separate CiAi Pages deployment). The public destination is [The Architectural Observatory](https://trentbest.github.io/Diagrams/).

## Extract a consumer source tree

The source directory must be an exact checkout of the repository and commit supplied to the CLI. The CLI validates the full SHA shape and records it as provenance; it does **not** independently prove that the directory matches the declared checkout.

```bash
dotnet run --project MermaidGenerator/MermaidGenerator.csproj -- \
  --source-root ../path/to/consumer-source \
  --source-repository owner/repository \
  --source-sha <full-40-character-commit-sha> \
  --output artifacts/fsm-graphs.json
```

The command writes both `fsm-graphs.json` and the sibling `fsm-graphs.mmd`. Generated files are copied into the validated Pages artifact by the workflow; they are not committed to the repository or written to the consumer repository. The workflow uploads that artifact, then a separate CiAi deployment job publishes it on successful pushes to `development`. Pull-request validation does not deploy. Package publication is unrelated and is not performed.

## Compare two extracted revisions

The CLI can compare two previously generated extraction documents without reopening or executing either consumer assembly:

```bash
dotnet run --project MermaidGenerator/MermaidGenerator.csproj -- \
  --compare-before artifacts/before/fsm-graphs.json \
  --compare-after artifacts/after/fsm-graphs.json \
  --output artifacts/fsm-graph-comparison.json
```

Comparison identity is deliberately conservative: machine name plus runtime-backend identity. A machine is marked added, removed, changed, or unchanged only when that identity is unique on both sides. Duplicate identities are emitted in a separate ambiguity collection with each candidate's source span; they are never paired by array position or guessed continuity. Matched entries retain the complete before/after graph records, including source revisions and spans. Semantic change fields cover process metadata, initial-state declaration/derivation, state names, transitions, captured callback/condition text, and constant-resolution chains. Machine identity is the pair `(name, runtime backend)`, so a backend or name change is conservatively reported as a removal plus an addition rather than a guessed match. The comparison also groups extraction diagnostics by code, severity, message, and source file, reporting added/removed/changed/unchanged evidence with the original before/after records. Ordering is deterministic. This is an FSM snapshot comparison, not a general-purpose graph-diff engine; it does not infer runtime behavior or correlate renamed machines.


## Current limits and next steps

This is an initial syntax-based extraction slice, not a complete C# semantic or interprocedural analyzer.

- Helper-method-split builder chains are reported as unresolved rather than reconstructed.
- The analyzer does not yet use a configured Roslyn compilation/reference set for compiler-grade symbol binding.
- Runtime values, arbitrary wrappers, and unsupported integer-backed builder forms remain explicit diagnostics.
- The pinned FSM_API contract revision and pinned real-consumer fixture must be deliberately reviewed when their source contracts change.
- The browser-based Architectural Observatory and its source-stamped Pages artifact are implemented. The first exact-head artifact has been generated and inspected successfully; successful pushes to `development` now publish it through the shared CiAi Pages deployment workflow. The gallery retains exact source revisions, links graph elements to owning source, and distinguishes verified structure from unresolved evidence. Browser interaction/accessibility acceptance remains a separate review gate.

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

**Active engineering / source-derived FSM diagrams.** The repository is public and GitHub Pages is enabled. The implementation and expanded comparison regression suite passed [run #119](https://github.com/TrentBest/Diagrams/actions/runs/49080120518) on `51fbd705dd014fc4ac77cd8e2637001c7a534609`. The documentation-aligned development head `d90f0bef16d244884821b0b18d810584ea807753` was subsequently validated and deployed by [run #122](https://github.com/TrentBest/Diagrams/actions/runs/49080276544), which passed .NET build, source-extractor fixtures, pinned SingularityBot extraction, Observatory artifact assembly/validation/upload, and the separate CiAi Pages deployment. The comparison remains a CLI/report capability; the Pages UI is a pinned-snapshot inspector, not a revision browser. Subsequent successful pushes to `development` publish through CiAi. No package release is performed. StoryBuilder roster review remains open in [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21); destination-roster acceptance and hands-on browser interaction/accessibility review remain outstanding.

## Latest exact-head verification

The documentation-only follow-up at `4f6eb4b1a3a647d743527e2b9d9aa50e38b4bf52` completed [Diagrams workflow #125](https://github.com/TrentBest/Diagrams/actions/runs/49206831487) successfully. Both the build/fixture/pinned-consumer extraction and Architectural Observatory artifact validation/upload job passed, followed by the separate CiAi Pages deployment job. This is the latest exact-head validation and deployment checkpoint; the implementation/comparison regression proof remains run #119 and the earlier docs-aligned proof remains run #122. Public browser interaction/accessibility acceptance and StoryBuilder's canonical destination/roster acceptance remain separate outstanding gates. No master promotion, release, branch deletion, or StoryBuilder roster mutation occurred.
