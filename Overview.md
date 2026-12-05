# Engineering Overview

```mermaid
graph TD
	FSM_API["FSM_API"]
	UnityIntegration["Unity Integration (FSM_API)"]
	FSMLayer["FSM Layer<br/>(Behavior Packages)"]
	AnyApp["AnyApp"]
	MyVR["MyVR<br/>(Server Cloud Ecosystem)"]
	Domains["Domains"]
	Experiences["Experiences<br/>(AnyApp Runnable)"]

	FSM_API --> UnityIntegration
	UnityIntegration --> FSMLayer
	FSMLayer --> AnyApp
	AnyApp --> Experiences
	MyVR --> Domains
	Domains --> Experiences
```

## Source-derived FSM diagrams

The `MermaidGenerator` project now analyzes C# source syntax with Roslyn. It does not load or execute an FSM_API assembly.

Run it against a checked-out source tree and supply the exact commit SHA represented by that tree:

```bash
dotnet run --project MermaidGenerator/MermaidGenerator.csproj -- \
  --source-root ../path/to/fsm-api-source \
  --source-repository TrentBest/FSM_API \
  --source-sha <full-40-character-commit-sha> \
  --output artifacts/fsm-graphs.json
```

The command writes:
- `fsm-graphs.json`: renderer-neutral FSM graph data, source spans, captured inert expressions, and diagnostics.
- `fsm-graphs.mmd`: a deterministic Mermaid projection of the extracted graph.

The consumer repository identity is recorded in the graph document and the full 40-character SHA is copied to every provenance span. The graph also records the FSM_API contract revision used to interpret builder semantics: `TrentBest/FSM_API@7fd35ec00ad43762dc780f688f4c64a5f64fff31`. Callers are responsible for ensuring the source directory is an exact checkout of the declared consumer repository and SHA; the CLI validates SHA shape but does not independently verify the checkout. Generated files are local outputs; the validation workflow does not commit or publish them.

### Current extraction boundary

- Supports inline fluent chains ending in `BuildDefinition()`, with factory discovery bound to the pinned direct FSM_API type identities rather than method-name matching alone. Namespace-scoped `using` directives and aliases are resolved only within their declaring namespace; sibling namespace imports cannot authorize an unrelated factory call.
- Recognizes the raw pinned integer-backed API as explicitly unsupported. Separately, it recognizes the exact `SingularityBot.Behavior.BotFsmApi` adapter (including a scoped alias) as a named-state facade over `FSM_API.IntegerBacked`; graph data records the backend identity, and literal states/transitions plus the adapter's `AnyStateIdentifier` are extracted only when the matching source constant is present. Unknown `*FsmApi` wrappers remain unresolved.
- The adapter assigns integer FSM and processing-group IDs at runtime in registration order. Diagrams therefore preserve stable names and backend identity rather than inventing numeric IDs. Literal `const string` fields and transitive constant aliases are resolved across the checked source tree when the reference is unique; ambiguous or runtime values remain unresolved.
- Extracts literal string-backed machine names, state names, processing metadata, initial state, `Transition(...)`, and `AnyTransition(...)`; positional and named arguments are supported.
- Uses the first declared state as the default initial state when no explicit initial state is present, matching the current FSM_API definition-building behavior.
- Captures state callbacks and transition conditions as source text with expression-level source spans. It never executes them.
- Reads and parses each source file once, then reuses the immutable Roslyn syntax snapshot for global symbol-boundary checks and extraction; this avoids repeated file I/O/parsing and keeps all checks on the same source snapshot.
- Resolves `FSM.AnyStateIdentifier` to the pinned FSM_API constant `__ANY_STATE__` only for the fully qualified API symbol or the imported API type when no local `FSM` type/alias shadows it. Other lookalike identifiers remain unresolved.
- Reports helper-split/incomplete chains, integer-backed builders, ambiguous factory identities, unresolved any-state identifiers, nonliteral arguments, parse errors, and unknown transition endpoints.
- Does not fabricate missing states or transitions. Unsupported information remains diagnostic/unresolved.

GUI owns reusable generic source-analysis and renderer-neutral UML contracts; Diagrams owns FSM-specific extraction semantics. GUI.SVG is a renderer integration, not the source of truth for the FSM graph.

Run the fixture suite with:

```bash
dotnet run --project MermaidGenerator/MermaidGenerator.csproj -- --self-test
```

The repository validation workflow builds on .NET 10 and runs these fixture checks. It also sparse-checks out the production `src/SingularityBot` project from `TrentBest/TheSingularityWorkshop.SingularityBot@7f2c1f44e0666ef56c70ccf24e4715382197b2eb`, runs the same extractor against that exact source SHA, and asserts that it produces at least one graph and at least one `BotFsmApi` integer-backed graph. Generated JSON/Mermaid files remain in the runner's temporary directory; they are not committed or published. The extractor is an initial source-analysis slice, not yet a complete interprocedural analyzer or a released reusable consumer tool.
