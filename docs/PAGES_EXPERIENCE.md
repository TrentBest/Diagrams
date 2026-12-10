![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Renderer/development/docs/assets/moniker.svg)

# The Architectural Observatory — Pages experience brief

**Destination ID (proposed):** `architectural-observatory`  
**Owning repository:** `TrentBest/Diagrams`  
**Technical authority:** Diagrams  
**Narrative / continuity authority:** StoryBuilder  
**Primary interaction mode:** source-inspection cockpit / instrument panel  
**Status:** design brief and first browser instrument implemented; first successful Pages artifact not yet verified

## Visitor promise

Enter an observatory where architecture is not merely illustrated: supported finite-state machines are extracted from pinned C# source, represented as inspectable graph data, and traced back to the exact declarations that produced them.

The visitor should leave understanding both what the analyzer can prove and what it deliberately refuses to guess.

## What the instrument demonstrates

The current `MermaidGenerator` CLI uses Roslyn syntax analysis to extract a deliberately bounded subset of FSM definitions. It emits renderer-neutral JSON and deterministic Mermaid, retaining source spans, source SHA, constant-resolution provenance, and unresolved diagnostics. It does not load consumer assemblies, execute callbacks, or claim runtime behavior from source text.

The first consumer proof is the pinned SingularityBot source fixture:
- Consumer: `TrentBest/TheSingularityWorkshop.SingularityBot`
- Consumer source revision: `7f2c1f44e0666ef56c70ccf24e4715382197b2eb`
- FSM_API contract revision: `TrentBest/FSM_API@7fd35ec00ad43762dc780f688f4c64a5f64fff31`
- Last successful exact-head analyzer validation before the current documentation-only commits: [Diagrams run #54](https://github.com/TrentBest/Diagrams/actions/runs/47559039986), source `8ae7458e65663790143c4a4ec35796bb39734cd4`.

A future Pages build must generate its data from the checked-out source in that same workflow run and stamp the actual Diagrams source SHA, consumer SHA, API contract SHA, workflow run ID, and artifact build time into the artifact. Do not copy a stale JSON/Mermaid fixture into the site and present it as current.

## Proposed arrival and handoff

Target the shared StoryBuilder cinematic range of 20–45 seconds, with **Skip / Explore now** available immediately and **Replay arrival** available from the instrument.

1. **Arrival — Observatory threshold.** A quiet, dark architectural chamber resolves around a luminous graph instrument. Establish the repository identity and destination name.
2. **Purpose — diagrams that can answer back.** Contrast an authored architecture sketch with a source-derived graph. Explain that only supported source constructs become verified graph elements.
3. **Composition — the Workshop boundary.** Show the verified distinction between Diagrams' FSM-specific extraction, GUI's generic semantic/source-analysis/UML contracts, Visualize/Renderer's optional visual manifestation, StoryBuilder's narrative continuity, and CiAi's governed publication path. Navigation links are not dependency edges.
4. **Proof — a pinned machine.** Load the graph generated from the pinned SingularityBot checkout. Let visitors select a machine, state, initial-state marker, transition, or diagnostic and reveal its source file, line/column span, source revision, and evidence classification.
5. **Handoff — take the instrument.** Give the visitor control of the source inspector, machine selector, graph projection, and diagnostic ledger. Provide direct links to the owning source and the exact successful validation run.

This is an instrument-led experience, not a forced FPS/RPG. Selecting an element is the meaningful domain interaction.

## Core exploration surface

The first useful screen should contain:

- **Evidence header:** Diagrams source SHA, consumer repository/SHA, FSM_API contract SHA, workflow run, and build/test state.
- **Machine index:** extracted machine names, processing rate/group, runtime backend, and initial-state evidence.
- **Graph projection:** states and directed transitions; unresolved endpoints remain visibly unresolved and are never silently converted into states or verified edges.
- **Source inspector:** exact file, start/end line and column, offsets, and a link to the exact source revision where a stable GitHub URL can be formed.
- **Diagnostic ledger:** code, severity, message, and source location; filtering a diagnostic highlights only the evidence actually associated with it.
- **Truth legend:** source-derived/verified, authored annotation, unresolved diagnostic, and conceptual framing are visually distinct.

The graph is a projection of the extracted JSON. Mermaid may be used as the first renderer, with a readable tabular/list alternative when JavaScript or the Mermaid CDN is unavailable. The site must not claim a GUI.SVG, Renderer, Visualize, or live FSM runtime integration until that integration exists and is independently validated.

## Accessibility and visitor control

- Keyboard-operable machine, state, transition, and diagnostic selection with visible focus.
- Skip and Replay controls; no forced full-screen or pointer lock.
- Reduced-motion mode; animation is decorative and never required to understand graph semantics.
- No autoplay audio. The experience remains complete when muted and when external media/CDN resources are unavailable.
- Responsive inspector layout and a conventional direct link to the source evidence.
- Explicit empty, partial, and unresolved states; do not fabricate successful extraction when no supported machine is found.

## Ownership and boundaries

| Concern | Owner |
| --- | --- |
| FSM source extraction, graph semantics, provenance, diagnostics, Mermaid projection | Diagrams |
| Generic semantic model, source-analysis/UML contracts, data-card interaction | GUI |
| General visualization scenes and rendering backends | Visualize / Renderer |
| Shared story beats, destination identity/roster, visitor continuity and handoff | StoryBuilder |
| Build/test evidence, artifact assembly, publication policy and deployment | Repository workflow / CiAi |
| Browser focus, keyboard, media permissions and local presentation | Pages host |

The shared StoryBuilder destination register and roster are StoryBuilder-owned. This brief is a repository-owned proposal; it does not edit those records or create a competing canonical schema.

## Artifact and publication gates

The delivery states must remain separate:

1. Analyzer implementation exists.
2. Exact-revision build, fixture tests, and pinned consumer extraction pass.
3. Pages artifact is assembled and inspected.
4. Publication is explicitly authorized through the repository's governed workflow.
5. Public route is observed.
6. Browser interaction and accessibility are independently exercised.

The static Pages instrument and artifact-assembly workflow now exist on `development`. The first successful Pages artifact is **not yet verified**. The repository is private and Pages is not enabled. No deployment, public route, or live gallery is claimed.

The documentation/Pages-triggered exact-head validation attempts through run #63 failed before any job step because GitHub assigned no runner (`runner_id: 0`, empty step list). These results do not establish a source/build failure or a passing validation. A successful exact-head validation is required before artifact readiness can be claimed.

## First delivery gate

Before asking for publication configuration:
- complete and exact-head validate the static instrument and generated-data contract;
- generate its data from the pinned consumer source during the Pages build;
- stamp exact source and workflow provenance into the artifact;
- validate graph/source/diagnostic links and the empty-data fallback;
- test keyboard, reduced-motion, narrow layout, and no-CDN fallback;
- assemble and inspect the `github-pages` artifact without deploying it;
- coordinate destination placement and handoff with StoryBuilder.

Only after those gates pass should Diagrams ask for the repository to be made public and Pages publication configured. The deploy action remains a separate, explicit authorization and is not part of ordinary validation.
