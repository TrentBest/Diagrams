![The Singularity Workshop animated moniker](https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Renderer/development/docs/assets/moniker.svg)

# The Architectural Observatory — Pages experience brief

**Destination ID (proposed):** `architectural-observatory`  
**Owning repository:** `TrentBest/Diagrams`  
**Technical authority:** Diagrams  
**Narrative / continuity authority:** StoryBuilder  
**Primary interaction mode:** source-inspection cockpit / instrument panel  
**Status:** live public Pages destination deployed; exact-head artifact verified; StoryBuilder roster acceptance and hands-on browser review pending

## Visitor promise

Enter an observatory where architecture is not merely illustrated: supported finite-state machines are extracted from pinned C# source, represented as inspectable graph data, and traced back to the exact declarations that produced them.

The visitor should leave understanding both what the analyzer can prove and what it deliberately refuses to guess.

## What the instrument demonstrates

The current `MermaidGenerator` CLI uses Roslyn syntax analysis to extract a deliberately bounded subset of FSM definitions. It emits renderer-neutral JSON and deterministic Mermaid, retaining source spans, source SHA, constant-resolution provenance, and unresolved diagnostics. It does not load consumer assemblies, execute callbacks, or claim runtime behavior from source text.

The initial consumer proof used the first pinned SingularityBot source fixture:
- Consumer: `TrentBest/TheSingularityWorkshop.SingularityBot`
- Consumer source revision: `7f2c1f44e0666ef56c70ccf24e4715382197b2eb`
- FSM_API contract revision: `TrentBest/FSM_API@7fd35ec00ad43762dc780f688f4c64a5f64fff31`
- Initial implementation validation and deployment: [Diagrams run #69](https://github.com/TrentBest/Diagrams/actions/runs/48446958966), source `84147b7a2a218ecdd5e9b0a7e7a1e5a730a63d14`. The inspected artifact contained 21 machines, 73 states, 124 transitions, and 5 diagnostics. The implementation and expanded comparison regression suite passed [run #119](https://github.com/TrentBest/Diagrams/actions/runs/49080120518) at `51fbd705dd014fc4ac77cd8e2637001c7a534609`. The documentation-aligned development head `d90f0bef16d244884821b0b18d810584ea807753` was subsequently validated and deployed by [run #122](https://github.com/TrentBest/Diagrams/actions/runs/49080276544): .NET build, extractor fixtures, pinned SingularityBot extraction, Observatory assembly/artifact validation, and separate CiAi Pages deployment all passed. This deployment includes the FSM snapshot-comparison CLI and diagnostic-diff contract in the engineering source/docs; the current Observatory UI still displays the validated pinned snapshot and is not a revision browser. The destination is [The Architectural Observatory](https://trentbest.github.io/Diagrams/).

The current pinned consumer snapshot is `TrentBest/TheSingularityWorkshop.SingularityBot@19b0d93134cb1b46465d2cb52f8121c32957ef3c`. The FSM_API builder/factory contract remains pinned to `7fd35ec00ad43762dc780f688f4c64a5f64fff31`; the relevant factory and builder declarations are unchanged at the current API development head, while later runtime changes remain outside this syntax-extraction contract.

Each Pages build generates its data from the checked-out source in that same workflow run. CI verifies the consumer checkout's actual `git rev-parse HEAD` against the single workflow pin and passes that observed SHA to the extractor before stamping the Diagrams source SHA, consumer SHA, API contract SHA, workflow run ID, and run attempt into the artifact. Before displaying the LIVE state, the browser cross-checks the graph's repository, consumer SHA, API contract identity, machine count, and diagnostic count against the companion build-provenance record. A mismatch is shown as a preview/unverified state rather than silently accepted. Do not copy a stale JSON/Mermaid fixture into the site and present it as current.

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
- **Source inspector:** exact file, start/end line and column, and a link to the exact source revision where a stable GitHub URL can be formed.
- **Diagnostic ledger:** code, severity, message, and source location; selecting a diagnostic opens its captured evidence in the inspector. The UI does not infer additional graph associations.
- **Truth contract:** source-derived states and resolved transitions are visually distinct from unresolved evidence; authored narrative remains outside the generated graph.

The current browser projection is a dependency-free SVG graph built directly from the extracted JSON. The companion Mermaid projection, graph JSON, and build-provenance JSON are downloadable from the instrument; the page does not load a Mermaid CDN. The site must not claim a GUI.SVG, Renderer, Visualize, or live FSM runtime integration until that integration exists and is independently validated.

### Revision comparison capability

The extractor now includes a separate CLI path for comparing two saved source-derived graph documents. It reports additions, removals, semantic changes, and unchanged machines only where the `(machine name, runtime backend)` identity is unique on both sides. Duplicate identities remain explicitly ambiguous and include candidate source provenance; no position-based pairing or rename inference is performed. Machine identity is the pair `(name, runtime backend)`, so a name or backend change is conservatively represented as removal plus addition, not an inferred continuity. Each matched comparison retains the complete before/after graph records, so source revisions and spans remain inspectable. Extraction diagnostics are compared separately by code, severity, message, and source file, preserving the original records on both sides. This is an engineering capability, not yet a new Observatory screen: the current Pages experience continues to present the validated pinned snapshot until a deliberate UI design and artifact contract for revision selection is accepted.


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
| Repository dependency manifest and graph semantics | CiAi |
| Generic directed-graph/SVG rendering | GUI |
| Build/test evidence, artifact assembly, publication policy and deployment | Repository workflow / CiAi |
| Browser focus, keyboard, media permissions and local presentation | Pages host |

The shared [StoryBuilder destination register](https://github.com/TrentBest/StoryBuilder/blob/development/site/destinations.json) and [repository experience roster](https://github.com/TrentBest/StoryBuilder/blob/development/docs/REPOSITORY_EXPERIENCE_ROSTER.md) are StoryBuilder-owned. CiAi owns repository manifest/dependency-graph semantics; the current Observatory does not duplicate or render that graph. A future cross-repository view must consume the accepted [CiAi repository graph contract](https://github.com/TrentBest/TheSingularityWorkshop.CiAi/blob/development/docs/REPOSITORY_BUILD_GRAPH.md) and GUI's accepted generic renderer, keeping narrative navigation separate from technical dependency edges. This brief is a repository-owned proposal; it does not edit those records or create a competing canonical schema.

## Artifact and publication gates

The delivery states must remain separate:

1. Analyzer implementation exists.
2. Exact-revision build, fixture tests, and pinned consumer extraction pass.
3. Pages artifact is assembled and inspected.
4. The CiAi deployment job publishes only after the build job succeeds on a `development` push.
5. The public route is observed.
6. Browser interaction and accessibility are independently exercised.

The repository is public and GitHub Pages is enabled. The latest exact-head artifact was assembled, uploaded, and deployed successfully by [run #119](https://github.com/TrentBest/Diagrams/actions/runs/49080120518) on `51fbd705dd014fc4ac77cd8e2637001c7a534609`. The run passed build, fixture tests, pinned consumer extraction, artifact validation, and the separate CiAi deployment job. The artifact carries the same-run source and consumer provenance in `data/build.json`. The public destination is [The Architectural Observatory](https://trentbest.github.io/Diagrams/); this is deployment evidence, not an independent fresh browser observation. Real-browser interaction/accessibility acceptance and StoryBuilder's roster decision remain outstanding; no package release is involved.

## First delivery gate

Remaining acceptance:
- observe the deployed public route and confirm the live page loads its matching `data/build.json`;
- exercise machine selection, state/transition/diagnostic inspection, source links, and the empty-data fallback;
- test keyboard navigation, reduced-motion, narrow layout, and operation without optional external resources;
- obtain StoryBuilder's destination-roster placement and handoff confirmation. The owner brief and current exact-head evidence have been submitted to [StoryBuilder issue #21](https://github.com/TrentBest/StoryBuilder/issues/21); the shared roster remains StoryBuilder-owned.

The repository is already public and Pages-enabled. Successful pushes to `development` trigger the validated artifact deployment; pull-request builds remain non-publishing. This authorization does not extend to package releases, master promotion, or branch deletion.

## Latest exact-head deployment checkpoint

The documentation-only development head `4f6eb4b1a3a647d743527e2b9d9aa50e38b4bf52` passed [Diagrams workflow #125](https://github.com/TrentBest/Diagrams/actions/runs/49206831487). Build, extractor fixtures, pinned SingularityBot extraction, Observatory artifact assembly/validation/upload, and the separate CiAi Pages deployment all passed. This supersedes the prior #122 checkpoint as the latest exact-head deployment evidence; #119 remains the implementation/comparison regression proof. The public destination is deployed, but independent browser interaction/accessibility acceptance and StoryBuilder's canonical destination/roster acceptance remain outstanding. No StoryBuilder-owned records were changed.
