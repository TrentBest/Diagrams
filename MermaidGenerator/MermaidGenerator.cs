using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class MermaidGenerator
{
    private const string FsmApiContractRepository = "TrentBest/FSM_API";
    private const string FsmApiContractSha = "7fd35ec00ad43762dc780f688f4c64a5f64fff31";
    private const string FsmApiAnyStateIdentifierValue = "__ANY_STATE__";

    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--self-test") return RunSelfTests();
        if (args.Length == 6 && args[0] == "--compare-before" && args[2] == "--compare-after" && args[4] == "--output")
            return GraphComparison.Run(args[1], args[3], args[5]);

        if (!TryReadArguments(args, out var sourceRoot, out var sourceRepository, out var sourceSha, out var outputPath))
        {
            Console.Error.WriteLine("Usage: dotnet run -- --source-root <directory> --source-repository <owner/name> --source-sha <full-commit-sha> [--output <file>]");
            return 2;
        }

        if (!Directory.Exists(sourceRoot))
        {
            Console.Error.WriteLine($"Source directory does not exist: {sourceRoot}");
            return 2;
        }

        var graph = Extract(sourceRoot, sourceRepository, sourceSha);
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
        File.WriteAllText(outputPath, JsonSerializer.Serialize(graph, options) + Environment.NewLine);
        var diagramPath = Path.ChangeExtension(outputPath, ".mmd");
        File.WriteAllText(diagramPath, RenderMermaid(graph));

        Console.WriteLine($"Wrote {graph.Machines.Count} FSM graph(s), {graph.Diagnostics.Count} diagnostic(s), and Mermaid projection to {outputPath}");
        return graph.Diagnostics.Any(d => d.Severity == "error") ? 1 : 0;
    }

    private static string RenderMermaid(ExtractionDocument document)
    {
        var builder = new System.Text.StringBuilder();
        builder.AppendLine("flowchart TD");

        for (var machineIndex = 0; machineIndex < document.Machines.Count; machineIndex++)
        {
            var machine = document.Machines[machineIndex];
            var prefix = $"M{machineIndex}_";
            builder.AppendLine($"  %% {EscapeComment(machine.Name)} | {EscapeComment(machine.Source.File)} | {machine.Source.SourceSha}");

            if (machine.States.Count == 0)
                builder.AppendLine($"  {prefix}EMPTY[\"No literal states extracted\"]");

            for (var stateIndex = 0; stateIndex < machine.States.Count; stateIndex++)
            {
                var state = machine.States[stateIndex];
                builder.AppendLine($"  {prefix}S{stateIndex}[\"{EscapeLabel(state.Name)}\"]");
            }

            var initialIndex = machine.States.FindIndex(state => state.Name == machine.InitialState);
            if (initialIndex >= 0)
                builder.AppendLine($"  {prefix}START(( )) --> {prefix}S{initialIndex}");

            var anyStateUsed = false;
            for (var transitionIndex = 0; transitionIndex < machine.Transitions.Count; transitionIndex++)
            {
                var transition = machine.Transitions[transitionIndex];
                var sourceIndex = transition.IsAnyState && transition.From == "*"
                    ? -1
                    : machine.States.FindIndex(state => state.Name == transition.From);
                var targetIndex = machine.States.FindIndex(state => state.Name == transition.To);
                var sourceIsAnyState = transition.IsAnyState && transition.From == "*";

                string? sourceId = null;
                if (sourceIsAnyState)
                {
                    sourceId = $"{prefix}ANY";
                    if (!anyStateUsed)
                    {
                        builder.AppendLine($"  {sourceId}[\"Any state\"]");
                        anyStateUsed = true;
                    }
                }
                else if (sourceIndex >= 0)
                    sourceId = $"{prefix}S{sourceIndex}";

                var label = transition.Condition is null ? "" : $"|{EscapeLabel(transition.Condition.Text)}|";
                if (sourceId is not null && targetIndex >= 0)
                {
                    builder.AppendLine($"  {sourceId} -->{label} {prefix}S{targetIndex}");
                    continue;
                }

                // Keep incomplete evidence visible without inventing a state or a verified edge.
                var unresolvedId = $"{prefix}UNRESOLVED{transitionIndex}";
                var sourceName = sourceIsAnyState ? "Any state" : transition.From ?? "?";
                var targetName = transition.To ?? "?";
                var transitionDiagnostics = document.Diagnostics
                    .Where(diagnostic => SameSourceSpan(diagnostic.Source, transition.Source))
                    .Select(diagnostic => diagnostic.Code)
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(code => code, StringComparer.Ordinal)
                    .ToArray();
                var sourceLocation = $"{transition.Source.File}:{transition.Source.StartLine}:{transition.Source.StartColumn}";
                var evidenceDetails = transitionDiagnostics.Length == 0
                    ? $"Source: {sourceLocation}"
                    : $"Diagnostics: {string.Join(", ", transitionDiagnostics)} | Source: {sourceLocation}";
                builder.AppendLine($"  {unresolvedId}[\"Unresolved transition: {EscapeLabel(sourceName)} → {EscapeLabel(targetName)} | {EscapeLabel(evidenceDetails)}\"]");
                builder.AppendLine($"  class {unresolvedId} unresolved");
                if (sourceId is not null)
                    builder.AppendLine($"  {sourceId} -.->{label} {unresolvedId}");
                else if (targetIndex >= 0)
                    builder.AppendLine($"  {unresolvedId} -.-> {prefix}S{targetIndex}");
            }
        }

        if (document.Machines.Any(machine => machine.Transitions.Any(transition =>
            !(transition.IsAnyState && transition.From == "*") &&
            machine.States.FindIndex(state => state.Name == transition.From) < 0 ||
            machine.States.FindIndex(state => state.Name == transition.To) < 0)))
            builder.AppendLine("  classDef unresolved stroke-dasharray: 5 5,stroke-width: 2px");

        return builder.ToString();
    }

    private static bool SameSourceSpan(SourceSpan? left, SourceSpan right) =>
        left is not null &&
        left.SourceSha == right.SourceSha &&
        left.File == right.File &&
        left.StartOffset == right.StartOffset &&
        left.Length == right.Length;

    private static string EscapeLabel(string value) =>
        value.Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\"", "#quot;", StringComparison.Ordinal)
            .Replace("\r", "", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Replace("|", "#124;", StringComparison.Ordinal);

    private static string EscapeComment(string value) =>
        value.Replace("\r\n", " ", StringComparison.Ordinal)
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal);

    private static int RunSelfTests()
    {
        var root = Path.Combine(Path.GetTempPath(), "diagrams-fsm-selftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var fixture = """
                using TheSingularityWorkshop.FSM_API;
                using IntegerFsmApi = TheSingularityWorkshop.FSM_API.IntegerBacked.FsmApi;
                using BotFsmApi = SingularityBot.Behavior.BotFsmApi;

                internal static class Fixtures
                {
                    private const string WrapperFsmName = "Wrapper";
                    private const string WrapperWaitingState = "Waiting";
                    private const string WrapperRunningState = "Running";
                    private const string WrapperProcessingGroupAlias = SingularityBot.Behavior.UnitBehaviorCatalog.ProductionProcessingGroup;
                    private const string WrapperProcessingGroup = WrapperProcessingGroupAlias;
                    private const string CyclicStateA = CyclicStateB;
                    private const string CyclicStateB = CyclicStateA;

                    static void Complete()
                    {
                        FsmApi.Create.CreateFiniteStateMachine(fsmName: "TrafficLight", processRate: -1, processingGroup: "Update")
                            .State(name: "Red", onEnter: context => { }, onUpdate: null, onExit: null)
                            .State(name: "Green", onEnter: null, onUpdate: null, onExit: null)
                            .WithInitialState(stateName: "Red")
                            .Transition(from: "Red", to: "Green", condition: context => true)
                            .Transition(from: "Green", to: "Green", condition: context => true)
                            .AnyTransition(to: "Red", condition: context => false)
                            .Transition(from: FSM.AnyStateIdentifier, to: "Red", condition: context => false)
                            .Transition(from: TheSingularityWorkshop.FSM_API.FSM.AnyStateIdentifier, to: "Red", condition: context => false)
                            .BuildDefinition();

                        FsmApi.Create.CreateFiniteStateMachine(processingGroup: "LateUpdate")
                            .State("Default", null, null, null)
                            .BuildDefinition();

                        BotFsmApi.Create.CreateFiniteStateMachine(WrapperFsmName, processRate: -1, processingGroup: WrapperProcessingGroup)
                            .State(WrapperWaitingState, null, null, null)
                            .State(WrapperRunningState, null, null, null)
                            .WithInitialState(WrapperWaitingState)
                            .Transition(fromState: WrapperWaitingState, toState: WrapperRunningState, condition: context => true)
                            .Transition(fromState: WrapperWaitingState, toState: "Missing", condition: context => true)
                            .Transition(BotFsmApi.AnyStateIdentifier, WrapperWaitingState, condition: context => false)
                            .BuildDefinition();

                        MysteryFsmApi.Create.CreateFiniteStateMachine("Unrecognized")
                            .State("A", null, null, null)
                            .BuildDefinition();
                    }

                    static void SplitAcrossHelpers()
                    {
                        var builder = FsmApi.Create.CreateFiniteStateMachine("Split");
                        builder.State("Waiting");
                        builder.BuildDefinition();
                    }

                    static void IntegerBacked()
                    {
                        IntegerFsmApi.Create.CreateFiniteStateMachine(42, 0, 0).BuildDefinition();

                        FsmApi.Create.CreateFiniteStateMachine("CoercedRate", -2, "Update")
                            .State("Idle", null, null, null)
                            .BuildDefinition();
                    }

                    static void DynamicProcessingGroup(string groupName)
                    {
                        BotFsmApi.Create.CreateFiniteStateMachine("DynamicGroup", processingGroup: groupName)
                            .State("Idle", null, null, null)
                            .BuildDefinition();
                    }

                    static void DynamicStateAndPartialTransition(string stateName)
                    {
                        BotFsmApi.Create.CreateFiniteStateMachine("DynamicState")
                            .State(stateName, null, null, null)
                            .State("Known", null, null, null)
                            .Transition(fromState: stateName, toState: "Known", condition: context => true)
                            .BuildDefinition();
                    }
                }

                namespace SingularityBot.Behavior
                {
                    public static class BotFsmApi
                    {
                        public const string AnyStateIdentifier = "__ANY_STATE__";
                    }

                    public static class UnitBehaviorCatalog
                    {
                        public const string ProductionProcessingGroup = "AI";
                    }
                }
                """;
            File.WriteAllText(Path.Combine(root, "Fixtures.cs"), fixture);

            var first = Extract(root, "TrentBest/FSM_API", "0123456789abcdef0123456789abcdef01234567");
            var second = Extract(root, "TrentBest/FSM_API", "0123456789abcdef0123456789abcdef01234567");
            var serializedFirst = JsonSerializer.Serialize(first);
            var serializedSecond = JsonSerializer.Serialize(second);

            if (first.Machines.Count != 6) throw new InvalidOperationException("Expected three direct string-backed FSM_API machines, one BotFsmApi integer adapter, and two explicitly unresolved BotFsmApi adapters; the raw integer builder and unknown wrapper must be excluded.");
            var machine = first.Machines.Single(candidate => candidate.Name == "TrafficLight");
            if (machine.ProcessRate != -1) throw new InvalidOperationException("The -1 every-update process rate must be preserved.");
            if (first.Machines.Single(candidate => candidate.Name == "CoercedRate").ProcessRate != 0)
                throw new InvalidOperationException("Factory process rates below -1 must normalize to zero.");
            var wrapper = first.Machines.Single(candidate => candidate.Name == "Wrapper");
            if (wrapper.RuntimeBackend != "FSM_API.IntegerBacked via BotFsmApi" || wrapper.ProcessRate != -1 || wrapper.ProcessingGroup != "AI")
                throw new InvalidOperationException("The BotFsmApi wrapper must preserve its integer runtime backend and literal factory metadata.");
            var groupProvenance = wrapper.ConstantResolutions.Single(resolution => resolution.Value == "AI");
            if (groupProvenance.Expression != "WrapperProcessingGroup" || groupProvenance.Declarations.Count != 3 ||
                groupProvenance.Declarations[0].QualifiedName != "Fixtures.WrapperProcessingGroup" ||
                groupProvenance.Declarations[1].QualifiedName != "Fixtures.WrapperProcessingGroupAlias" ||
                groupProvenance.Declarations[2].QualifiedName != "SingularityBot.Behavior.UnitBehaviorCatalog.ProductionProcessingGroup" ||
                groupProvenance.UseSite.File != "Fixtures.cs" ||
                groupProvenance.Declarations.Any(declaration => declaration.Source.File != "Fixtures.cs"))
                throw new InvalidOperationException("Transitive constant provenance must retain the exact use site and ordered declaration chain.");
            if (TryGetConstantResolution(
                    SyntaxFactory.ParseExpression("CyclicStateA"),
                    SyntaxFactory.ParseStatement("void Probe() { }"),
                    "Fixtures.cs", "0123456789abcdef0123456789abcdef01234567", fixture,
                    BuildStringConstantIndex([new ParsedSourceFile(fixture,
                        CSharpSyntaxTree.ParseText(fixture), CSharpSyntaxTree.ParseText(fixture).GetRoot(), "Fixtures.cs")]),
                    out _))
                throw new InvalidOperationException("Cyclic constant aliases must not receive provenance.");
            var ambiguousSourceText = """
                internal static class FirstStateCatalog { public const string SharedState = "First"; }
                internal static class SecondStateCatalog { public const string SharedState = "Second"; }
                """;
            var ambiguousTree = CSharpSyntaxTree.ParseText(ambiguousSourceText);
            var ambiguousIndex = BuildStringConstantIndex([
                new ParsedSourceFile(ambiguousSourceText, ambiguousTree, ambiguousTree.GetRoot(), "Ambiguous.cs")
            ]);
            if (TryGetConstantResolution(
                    SyntaxFactory.ParseExpression("SharedState"),
                    SyntaxFactory.ParseStatement("void Probe() { }"),
                    "Ambiguous.cs", "0123456789abcdef0123456789abcdef01234567",
                    ambiguousSourceText, ambiguousIndex, out _))
                throw new InvalidOperationException("Ambiguous constant declarations must not receive provenance.");
            if (wrapper.States.Count != 2 || wrapper.InitialState != "Waiting" || wrapper.Transitions.Count != 3 ||
                !wrapper.Transitions.Any(transition => transition.From == "Waiting" && transition.To == "Running") ||
                !wrapper.Transitions.Any(transition => transition.IsAnyState && transition.From == "*" && transition.To == "Waiting"))
                throw new InvalidOperationException("The BotFsmApi adapter's string-named state and transition contract was not extracted faithfully.");
            var stateAndTransitionProvenance = wrapper.ConstantResolutions
                .Where(resolution => resolution.Expression is "WrapperWaitingState" or "WrapperRunningState")
                .ToList();
            if (stateAndTransitionProvenance.Count != 7 ||
                stateAndTransitionProvenance.Any(resolution =>
                    resolution.UseSite.File != "Fixtures.cs" ||
                    resolution.Declarations.Count != 1 ||
                    resolution.Declarations[0].QualifiedName is not
                        ("Fixtures.WrapperWaitingState" or "Fixtures.WrapperRunningState")))
                throw new InvalidOperationException("State declarations, initial-state selection, and transition endpoints must retain their use sites and declaration provenance.");
            var dynamicGroup = first.Machines.Single(candidate => candidate.Name == "DynamicGroup");
            if (dynamicGroup.ProcessingGroup != "Unresolved" || !first.Diagnostics.Any(diagnostic => diagnostic.Code == "NonLiteralProcessingGroup"))
                throw new InvalidOperationException("A runtime processing-group expression must remain explicitly unresolved rather than defaulting to Update.");
            var dynamicState = first.Machines.Single(candidate => candidate.Name == "DynamicState");
            if (dynamicState.States.Count != 1 || dynamicState.States[0].Name != "Known" ||
                dynamicState.Transitions.Count != 1 || dynamicState.Transitions[0].From is not null ||
                dynamicState.Transitions[0].To != "Known" ||
                !first.Diagnostics.Any(diagnostic => diagnostic.Code == "NonLiteralStateName") ||
                !first.Diagnostics.Any(diagnostic => diagnostic.Code == "NonLiteralTransitionSource"))
                throw new InvalidOperationException("Dynamic state declarations and partially resolved transition sources must remain unresolved without fabricating states or endpoints.");
            var defaults = first.Machines.Single(candidate => candidate.ProcessingGroup == "LateUpdate");
            if (defaults.Name != "UnNamedFSM" || defaults.ProcessRate != 0)
                throw new InvalidOperationException("Named factory arguments must not be mistaken for omitted positional arguments.");
            if (machine.Name != "TrafficLight" || machine.States.Count != 2)
                throw new InvalidOperationException("Traffic-light machine name or state extraction failed.");
            if (machine.InitialState != "Red") throw new InvalidOperationException("Initial-state extraction failed.");
            if (machine.Transitions.Count != 5) throw new InvalidOperationException("Transition extraction failed.");
            if (!machine.Transitions.Any(t => t.From == "Green" && t.To == "Green"))
                throw new InvalidOperationException("Self-transition extraction failed.");
            if (machine.Transitions.Count(t => t.IsAnyState && t.From == "*" && t.To == "Red") != 3)
                throw new InvalidOperationException("AnyTransition and pinned FSM.AnyStateIdentifier must normalize to the same any-state graph semantics.");
            if (first.ApiContractAnyStateIdentifierValue != "__ANY_STATE__")
                throw new InvalidOperationException("Pinned FSM_API any-state constant value was not recorded.");
            if (machine.Transitions.Any(t => t.Condition is null || t.Condition.Source.SourceSha != "0123456789abcdef0123456789abcdef01234567"))
                throw new InvalidOperationException("Condition expressions must retain exact source provenance.");
            if (!first.Diagnostics.Any(d => d.Code == "IncompleteBuilderChain"))
                throw new InvalidOperationException("Helper-split builder must be reported as unresolved.");
            if (!first.Diagnostics.Any(d => d.Code == "UnsupportedIntegerBackedBuilder"))
                throw new InvalidOperationException("Integer-backed builder must be explicitly unsupported.");
            if (!first.Diagnostics.Any(d => d.Code == "UnrecognizedFsmApiWrapper"))
                throw new InvalidOperationException("Custom FSM API wrappers must be reported rather than misclassified as the direct API.");
            if (serializedFirst != serializedSecond)
                throw new InvalidOperationException("Extraction output is not deterministic.");

            var comparison = GraphComparison.Compare(first, second);
            if (comparison.Machines.Count != first.Machines.Count || comparison.Machines.Any(machine => machine.Status != "unchanged"))
                throw new InvalidOperationException("Identical extraction snapshots must compare deterministically as unchanged.");
            if (comparison.Diagnostics.Count != first.Diagnostics.Select(diagnostic =>
                    System.Text.Json.JsonSerializer.Serialize(new object?[] { diagnostic.Code, diagnostic.Severity, diagnostic.Message, diagnostic.Source?.File }))
                    .Distinct(StringComparer.Ordinal).Count() ||
                comparison.Diagnostics.Any(diagnostic => diagnostic.Status != "unchanged"))
                throw new InvalidOperationException("Identical extraction snapshots must preserve diagnostics as unchanged comparison evidence.");
            var duplicateIdentity = new ExtractionDocument { SourceRepository = first.SourceRepository, SourceSha = first.SourceSha,
                Machines = [first.Machines[0], first.Machines[0]] };
            var ambiguousComparison = GraphComparison.Compare(duplicateIdentity, second);
            if (!ambiguousComparison.Ambiguities.Any())
                throw new InvalidOperationException("Duplicate machine identities must be reported as ambiguous, not matched by position.");

            var clonedSnapshot = JsonSerializer.Deserialize<ExtractionDocument>(serializedFirst)
                ?? throw new InvalidOperationException("Could not clone the extraction fixture for comparison tests.");
            var changedSnapshot = new ExtractionDocument
            {
                SourceRepository = clonedSnapshot.SourceRepository,
                SourceSha = "abcdef0123456789abcdef0123456789abcdef01",
                ApiContractRepository = clonedSnapshot.ApiContractRepository,
                ApiContractSha = clonedSnapshot.ApiContractSha,
                ApiContractAnyStateIdentifierValue = clonedSnapshot.ApiContractAnyStateIdentifierValue,
                Machines = clonedSnapshot.Machines,
                Diagnostics = clonedSnapshot.Diagnostics
            };
            var changedTrafficLight = changedSnapshot.Machines.Single(candidate => candidate.Name == "TrafficLight");
            changedTrafficLight.ProcessRate = changedTrafficLight.ProcessRate == -1 ? 0 : -1;
            var removedMachineName = changedSnapshot.Machines[1].Name;
            changedSnapshot.Machines.RemoveAt(1);
            var addedMachine = JsonSerializer.Deserialize<FsmGraph>(JsonSerializer.Serialize(machine))
                ?? throw new InvalidOperationException("Could not clone the added-machine fixture.");
            addedMachine.Name = "AddedComparisonFixture";
            changedSnapshot.Machines.Add(addedMachine);
            if (first.Diagnostics.Count > 0) changedSnapshot.Diagnostics.RemoveAt(0);
            changedSnapshot.Diagnostics.Add(new ExtractionDiagnostic
            {
                Code = "AddedComparisonFixture",
                Severity = "warning",
                Message = "Synthetic diagnostic used only by the comparison self-test.",
                Source = first.Machines[0].Source
            });

            var delta = GraphComparison.Compare(first, changedSnapshot);
            if (!delta.Machines.Any(item => item.Name == "TrafficLight" && item.Status == "changed" &&
                    item.Changes.Contains("processRate", StringComparer.Ordinal)) ||
                !delta.Machines.Any(item => item.Name == removedMachineName && item.Status == "removed") ||
                !delta.Machines.Any(item => item.Name == "AddedComparisonFixture" && item.Status == "added"))
                throw new InvalidOperationException("Comparison must classify semantic machine changes, removals, and additions.");
            if (!delta.Diagnostics.Any(item => item.Status == "added" && item.BeforeCount == 0 && item.AfterCount == 1) ||
                !delta.Diagnostics.Any(item => item.Status == "removed" && item.BeforeCount == 1 && item.AfterCount == 0))
                throw new InvalidOperationException("Comparison must classify added and removed extraction diagnostics.");

            var semanticClone = JsonSerializer.Deserialize<ExtractionDocument>(serializedFirst)
                ?? throw new InvalidOperationException("Could not clone the semantic comparison fixture.");
            var semanticSnapshot = new ExtractionDocument
            {
                SourceRepository = semanticClone.SourceRepository,
                SourceSha = "fedcba9876543210fedcba9876543210fedcba98",
                ApiContractRepository = semanticClone.ApiContractRepository,
                ApiContractSha = semanticClone.ApiContractSha,
                ApiContractAnyStateIdentifierValue = semanticClone.ApiContractAnyStateIdentifierValue,
                Machines = semanticClone.Machines,
                Diagnostics = semanticClone.Diagnostics
            };
            var semanticTrafficLight = semanticSnapshot.Machines.Single(candidate => candidate.Name == "TrafficLight");
            semanticTrafficLight.ProcessingGroup = "LateUpdate";
            semanticTrafficLight.InitialState = "Green";
            semanticTrafficLight.InitialStateDerivedFrom = "comparison fixture override";
            semanticTrafficLight.States[0].Name = "RedRenamed";
            semanticTrafficLight.States[0].OnEnter!.Text = "context => false";
            semanticTrafficLight.Transitions[0].Condition!.Text = "context => false";
            var semanticWrapper = semanticSnapshot.Machines.Single(candidate => candidate.Name == "Wrapper");
            semanticWrapper.ConstantResolutions[0] = semanticWrapper.ConstantResolutions[0] with { Value = "ChangedConstant" };
            var semanticDelta = GraphComparison.Compare(first, semanticSnapshot);
            var semanticChanges = semanticDelta.Machines.Single(item => item.Name == "TrafficLight" && item.Status == "changed").Changes;
            if (!semanticChanges.Contains("processingGroup", StringComparer.Ordinal) ||
                !semanticChanges.Contains("initialState", StringComparer.Ordinal) ||
                !semanticChanges.Contains("initialStateDerivation", StringComparer.Ordinal) ||
                !semanticChanges.Contains("states", StringComparer.Ordinal) ||
                !semanticChanges.Contains("transitions", StringComparer.Ordinal) ||
                !semanticChanges.Contains("capturedExpressions", StringComparer.Ordinal) ||
                !semanticDelta.Machines.Single(item => item.Name == "Wrapper" && item.Status == "changed")
                    .Changes.Contains("constantResolutions", StringComparer.Ordinal))
                throw new InvalidOperationException("Comparison must detect processing, initial-state, state, transition, expression, and constant-resolution changes.");

            var backendClone = JsonSerializer.Deserialize<ExtractionDocument>(serializedFirst)
                ?? throw new InvalidOperationException("Could not clone the backend identity fixture.");
            var backendSnapshot = new ExtractionDocument
            {
                SourceRepository = backendClone.SourceRepository,
                SourceSha = "00112233445566778899aabbccddeeff00112233",
                Machines = backendClone.Machines,
                Diagnostics = backendClone.Diagnostics
            };
            backendSnapshot.Machines.Single(candidate => candidate.Name == "TrafficLight").RuntimeBackend = "DifferentBackend";
            var backendDelta = GraphComparison.Compare(first, backendSnapshot);
            if (!backendDelta.Machines.Any(item => item.Name == "TrafficLight" && item.Status == "removed") ||
                !backendDelta.Machines.Any(item => item.Name == "TrafficLight" && item.Status == "added"))
                throw new InvalidOperationException("A runtime-backend identity change must remain an explicit removal/addition rather than a guessed match.");

            var mermaid = RenderMermaid(first);
            if (!mermaid.Contains("Any state", StringComparison.Ordinal)
                || !mermaid.Contains("TrafficLight", StringComparison.Ordinal) && !mermaid.Contains("Fixtures.cs", StringComparison.Ordinal))
                throw new InvalidOperationException("Mermaid projection is missing expected graph/provenance content.");
            if (!mermaid.Contains("UNRESOLVED", StringComparison.Ordinal) ||
                !mermaid.Contains("Unresolved transition: Waiting → Missing", StringComparison.Ordinal) ||
                !mermaid.Contains("Diagnostics: UnknownTransitionTarget", StringComparison.Ordinal) ||
                !mermaid.Contains("Unresolved transition: ? → Known", StringComparison.Ordinal) ||
                !mermaid.Contains("Diagnostics: NonLiteralTransitionSource", StringComparison.Ordinal) ||
                !mermaid.Contains("Source: Fixtures.cs:", StringComparison.Ordinal) ||
                !mermaid.Contains("M5_UNRESOLVED0 -.-> M5_S0", StringComparison.Ordinal) ||
                !mermaid.Contains("classDef unresolved", StringComparison.Ordinal))
                throw new InvalidOperationException("Unresolved Mermaid evidence must retain exact diagnostic codes/source locations and link only to the known endpoint.");

            if (EscapeLabel("line\r\nbreak") != "line break" ||
                EscapeComment("line\r\nbreak") != "line break")
                throw new InvalidOperationException("Mermaid labels and comments must normalize actual CR/LF control characters.");

            var shadowRoot = Path.Combine(root, "shadow");
            Directory.CreateDirectory(shadowRoot);
            File.WriteAllText(Path.Combine(shadowRoot, "Shadowed.cs"), """
                using TheSingularityWorkshop.FSM_API;
                internal static class FSM { public const string AnyStateIdentifier = "not-the-pinned-value"; }
                internal static class Shadowed
                {
                    static void Define()
                    {
                        FsmApi.Create.CreateFiniteStateMachine("Shadowed")
                            .State("A", null, null, null)
                            .State("B", null, null, null)
                            .Transition(FSM.AnyStateIdentifier, "B", context => true)
                            .BuildDefinition();
                    }
                }
                """);
            var shadowResult = Extract(shadowRoot, "TrentBest/Consumer", "abcdef0123456789abcdef0123456789abcdef01");
            var shadowMachine = shadowResult.Machines.Single();
            if (shadowMachine.Transitions.Single().IsAnyState || shadowMachine.Transitions.Single().From is not null)
                throw new InvalidOperationException("A local FSM type shadow must not be misclassified as the pinned FSM_API constant.");
            if (!shadowResult.Diagnostics.Any(d => d.Code == "UnresolvedAnyStateIdentifier"))
                throw new InvalidOperationException("A shadowed any-state identifier must remain explicitly unresolved.");

            var scopeRoot = Path.Combine(root, "scope");
            Directory.CreateDirectory(scopeRoot);
            File.WriteAllText(Path.Combine(scopeRoot, "ScopedImports.cs"), """
                namespace ImportedNamespace
                {
                    using TheSingularityWorkshop.FSM_API;
                }

                namespace AliasNamespace
                {
                    using Api = TheSingularityWorkshop.FSM_API.FsmApi;
                }

                namespace UnrelatedNamespace
                {
                    internal static class Consumer
                    {
                        static void Define()
                        {
                            FsmApi.Create.CreateFiniteStateMachine("WrongNamespaceImport")
                                .State("A", null, null, null)
                                .BuildDefinition();

                            Api.Create.CreateFiniteStateMachine("WrongAliasImport")
                                .State("A", null, null, null)
                                .BuildDefinition();
                        }
                    }
                }
                """);
            var scopeResult = Extract(scopeRoot, "TrentBest/Consumer", "abcdef0123456789abcdef0123456789abcdef01");
            if (scopeResult.Machines.Count != 0)
                throw new InvalidOperationException("A namespace import or alias in a sibling namespace must not authorize an unrelated FSM factory call.");

            Console.WriteLine("PASS: direct string FSMs, BotFsmApi integer adapter, transitive const strings, dynamic-group refusal, named transitions, pinned adapter any-state mapping, scoped imports, provenance, unsupported paths, shadow rejection, deterministic output, and added/removed/changed graph plus diagnostic comparisons.");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"FAIL: {exception.Message}");
            return 1;
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static bool TryReadArguments(string[] args, out string sourceRoot, out string sourceRepository, out string sourceSha, out string outputPath)
    {
        sourceRoot = "";
        sourceRepository = "";
        sourceSha = "";
        outputPath = "fsm-graphs.json";

        for (var i = 0; i < args.Length; i++)
        {
            if (i + 1 >= args.Length) return false;
            switch (args[i])
            {
                case "--source-root": sourceRoot = args[++i]; break;
                case "--source-repository": sourceRepository = args[++i]; break;
                case "--source-sha": sourceSha = args[++i]; break;
                case "--output": outputPath = args[++i]; break;
                default: return false;
            }
        }

        return !string.IsNullOrWhiteSpace(sourceRoot)
            && !string.IsNullOrWhiteSpace(sourceRepository)
            && !string.IsNullOrWhiteSpace(sourceSha)
            && sourceSha.Length == 40
            && sourceSha.All(Uri.IsHexDigit);
    }

    private static ExtractionDocument Extract(string sourceRoot, string sourceRepository, string sourceSha)
    {
        // Keep operational measurements outside the serialized graph so identical source
        // revisions continue to produce byte-for-byte deterministic graph documents.
        var extractionTimer = System.Diagnostics.Stopwatch.StartNew();
        var document = new ExtractionDocument
        {
            SourceRepository = sourceRepository,
            SourceSha = sourceSha,
            ApiContractRepository = FsmApiContractRepository,
            ApiContractSha = FsmApiContractSha,
            ApiContractAnyStateIdentifierValue = FsmApiAnyStateIdentifierValue
        };
        // Read and parse each source file once. Reusing this immutable snapshot avoids
        // repeated disk I/O and Roslyn parsing during global symbol-boundary checks.
        var sources = Directory.EnumerateFiles(sourceRoot, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                .Any(part => part is "bin" or "obj" or ".git"))
            .OrderBy(path => Path.GetRelativePath(sourceRoot, path), StringComparer.Ordinal)
            .Select(path =>
            {
                var text = File.ReadAllText(path);
                var tree = CSharpSyntaxTree.ParseText(text, path: path);
                var relativePath = Path.GetRelativePath(sourceRoot, path).Replace(Path.DirectorySeparatorChar, '/');
                return new ParsedSourceFile(text, tree, tree.GetRoot(), relativePath);
            })
            .ToArray();
        var syntaxNodeCount = sources.Sum(source => source.Root.DescendantNodesAndSelf().LongCount());
        var stringConstants = BuildStringConstantIndex(sources);
        var hasPotentialFsmShadow = sources.Any(source =>
            source.Root.DescendantNodes().OfType<BaseTypeDeclarationSyntax>()
                .Any(type => type.Identifier.ValueText == "FSM"));
        var hasPinnedBotFsmApiAnyStateIdentifier = sources.Any(source =>
            HasPinnedBotFsmApiAnyStateIdentifier(source.Root));

        foreach (var source in sources)
        {
            var text = source.Text;
            var tree = source.Tree;
            var root = source.Root;
            var relativePath = source.RelativePath;

            foreach (var error in tree.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error))
            {
                document.Diagnostics.Add(new ExtractionDiagnostic
                {
                    Code = "CSharpParseError",
                    Severity = "error",
                    Message = error.GetMessage(CultureInfo.InvariantCulture),
                    Source = MakeSpan(error.Location, relativePath, sourceSha, text)
                });
            }

            var completedFactories = new HashSet<InvocationExpressionSyntax>();
            foreach (var invocation in root.DescendantNodes().OfType<InvocationExpressionSyntax>())
            {
                if (GetInvokedName(invocation) != "BuildDefinition") continue;
                var chain = GetInvocationChain(invocation);
                var factory = chain.FirstOrDefault(call => TryGetFsmApiFactoryKind(call, out _));
                if (factory is null) continue;

                TryGetFsmApiFactoryKind(factory, out var factoryKind);
                completedFactories.Add(factory);
                if (factoryKind == FsmApiFactoryKind.IntegerBacked)
                {
                    document.Diagnostics.Add(new ExtractionDiagnostic
                    {
                        Code = "UnsupportedIntegerBackedBuilder",
                        Severity = "warning",
                        Message = "The pinned FSM_API integer-backed factory is recognized by its API type identity but is intentionally not extracted in this first slice.",
                        Source = MakeSpan(factory.GetLocation(), relativePath, sourceSha, text)
                    });
                    continue;
                }

                var factoryArguments = factory.ArgumentList.Arguments;
                var namedFsmId = factoryArguments.Any(argument => argument.NameColon?.Name.Identifier.ValueText == "fsmID");
                var namedFsmName = factoryArguments.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText == "fsmName");
                var firstPositional = factoryArguments.FirstOrDefault(argument => argument.NameColon is null);
                var identityArgument = namedFsmName ?? firstPositional;
                var numericIdentity = identityArgument?.Expression is LiteralExpressionSyntax numeric
                    && numeric.IsKind(SyntaxKind.NumericLiteralExpression);

                if (namedFsmId || numericIdentity)
                {
                    document.Diagnostics.Add(new ExtractionDiagnostic
                    {
                        Code = "UnresolvedFactoryIdentity",
                        Severity = "warning",
                        Message = "A non-string identity was supplied to the string-backed FSM_API factory. The extractor will not reinterpret an invalid or ambiguous call as another overload.",
                        Source = MakeSpan(factory.GetLocation(), relativePath, sourceSha, text)
                    });
                    continue;
                }

                if (identityArgument is not null && !TryGetString(identityArgument.Expression, invocation, stringConstants, out _))
                {
                    document.Diagnostics.Add(new ExtractionDiagnostic
                    {
                        Code = "UnresolvedFactoryIdentity",
                        Severity = "warning",
                        Message = "The factory identity is not a literal string. The extractor will not guess whether this is a dynamic string-backed name or an integer-backed FSM ID.",
                        Source = MakeSpan(identityArgument.Expression.GetLocation(), relativePath, sourceSha, text)
                    });
                    continue;
                }

                var machine = ParseMachine(chain, factoryKind, relativePath, sourceSha, text, document.Diagnostics, hasPotentialFsmShadow, hasPinnedBotFsmApiAnyStateIdentifier, stringConstants);
                document.Machines.Add(machine);
            }

            foreach (var candidate in root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                         .Where(call => GetInvokedName(call) == "CreateFiniteStateMachine" &&
                             !TryGetFsmApiFactoryKind(call, out _)))
            {
                var receiverType = GetFactoryTypeExpression(candidate);
                if (receiverType?.EndsWith("FsmApi", StringComparison.OrdinalIgnoreCase) == true)
                {
                    document.Diagnostics.Add(new ExtractionDiagnostic
                    {
                        Code = "UnrecognizedFsmApiWrapper",
                        Severity = "warning",
                        Message = $"FSM factory wrapper '{receiverType}' is not the pinned direct FSM_API type. Its builder semantics are not inferred in this extraction slice.",
                        Source = MakeSpan(candidate.GetLocation(), relativePath, sourceSha, text)
                    });
                }
            }

            foreach (var factory in root.DescendantNodes().OfType<InvocationExpressionSyntax>()
                         .Where(call => TryGetFsmApiFactoryKind(call, out _) && !completedFactories.Contains(call)))
            {
                document.Diagnostics.Add(new ExtractionDiagnostic
                {
                    Code = "IncompleteBuilderChain",
                    Severity = "warning",
                    Message = "A factory call was found without a containing BuildDefinition() chain. Helper-split or incomplete builder flows are not followed in this extraction slice.",
                    Source = MakeSpan(factory.GetLocation(), relativePath, sourceSha, text)
                });
            }
        }

        document.Machines = document.Machines
            .OrderBy(machine => machine.Source.File, StringComparer.Ordinal)
            .ThenBy(machine => machine.Source.StartLine)
            .ThenBy(machine => machine.Name, StringComparer.Ordinal)
            .ToList();
        document.Diagnostics = document.Diagnostics
            .OrderBy(d => d.Source?.File, StringComparer.Ordinal)
            .ThenBy(d => d.Source?.StartLine ?? 0)
            .ThenBy(d => d.Code, StringComparer.Ordinal)
            .ToList();
        extractionTimer.Stop();
        Console.WriteLine(
            $"Analysis metrics: source files={sources.Length}; syntax nodes={syntaxNodeCount}; " +
            $"extraction time={extractionTimer.Elapsed.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture)} ms; " +
            $"output graphs={document.Machines.Count}.");
        return document;
    }

    private static Dictionary<string, List<StringConstantDefinition>> BuildStringConstantIndex(
        IReadOnlyList<ParsedSourceFile> sources)
    {
        var index = new Dictionary<string, List<StringConstantDefinition>>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            foreach (var type in source.Root.DescendantNodes().OfType<TypeDeclarationSyntax>())
            {
                var namespaceName = string.Join(".", type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
                    .Reverse().Select(@namespace => @namespace.Name.ToString()));
                var typeName = string.Join(".", type.AncestorsAndSelf().OfType<TypeDeclarationSyntax>()
                    .Reverse().Select(containingType => containingType.Identifier.ValueText));
                var qualifiedTypeName = string.IsNullOrEmpty(namespaceName) ? typeName : namespaceName + "." + typeName;

                foreach (var field in type.Members.OfType<FieldDeclarationSyntax>().Where(field =>
                             field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword)) &&
                             field.Declaration.Type.ToString() is "string" or "System.String"))
                {
                    foreach (var variable in field.Declaration.Variables.Where(variable => variable.Initializer is not null))
                    {
                        var memberName = variable.Identifier.ValueText;
                        var definition = new StringConstantDefinition(qualifiedTypeName + "." + memberName, variable.Initializer!.Value, field, source.RelativePath, source.Text);
                        AddStringConstant(index, definition.QualifiedName, definition);
                        AddStringConstant(index, typeName + "." + memberName, definition);
                        AddStringConstant(index, memberName, definition);
                    }
                }
            }
        }
        return index;
    }

    private static void AddStringConstant(Dictionary<string, List<StringConstantDefinition>> index, string key, StringConstantDefinition definition)
    {
        if (!index.TryGetValue(key, out var definitions))
        {
            definitions = [];
            index.Add(key, definitions);
        }
        if (!definitions.Any(existing => existing.QualifiedName == definition.QualifiedName))
            definitions.Add(definition);
    }

    private static bool TryGetString(ExpressionSyntax expression, SyntaxNode context,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants, out string value) =>
        TryGetString(expression, context, stringConstants, new HashSet<string>(StringComparer.Ordinal), out value);

    private static bool TryGetString(ExpressionSyntax expression, SyntaxNode context,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants, HashSet<string> resolving, out string value)
    {
        if (TryGetString(expression, out value)) return true;
        foreach (var key in GetStringConstantKeys(expression, context))
        {
            if (!stringConstants.TryGetValue(key, out var definitions)) continue;
            var values = new HashSet<string>(StringComparer.Ordinal);
            foreach (var definition in definitions)
            {
                if (!resolving.Add(definition.QualifiedName)) continue;
                if (TryGetString(definition.Expression, definition.Context, stringConstants, resolving, out var resolved))
                    values.Add(resolved);
                resolving.Remove(definition.QualifiedName);
            }
            if (values.Count == 1) { value = values.Single(); return true; }
            if (values.Count > 1) break;
        }
        value = "";
        return false;
    }


    private static bool TryGetConstantResolution(
        ExpressionSyntax expression,
        SyntaxNode context,
        string file,
        string sourceSha,
        string sourceText,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants,
        out StringConstantResolution resolution)
    {
        resolution = null!;
        if (TryGetString(expression, out var literalValue)) return false;

        foreach (var key in GetStringConstantKeys(expression, context))
        {
            if (!stringConstants.TryGetValue(key, out var definitions)) continue;
            if (definitions.Count != 1) return false;

            var definition = definitions[0];
            if (!TryResolveConstantDefinition(definition, sourceSha, stringConstants,
                    new HashSet<string>(StringComparer.Ordinal), out var value, out var declarations))
                return false;

            resolution = new StringConstantResolution(
                expression.ToString(),
                value,
                MakeSpan(expression.GetLocation(), file, sourceSha, sourceText),
                declarations);
            return true;
        }

        return false;
    }

    private static bool TryResolveConstantDefinition(
        StringConstantDefinition definition,
        string sourceSha,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants,
        HashSet<string> resolving,
        out string value,
        out List<ConstantDeclaration> declarations)
    {
        value = "";
        declarations = [];
        if (!resolving.Add(definition.QualifiedName)) return false;

        if (TryGetString(definition.Expression, out value))
        {
            declarations.Add(new ConstantDeclaration(
                definition.QualifiedName,
                MakeSpan(definition.Context.GetLocation(), definition.File, sourceSha, definition.SourceText)));
            resolving.Remove(definition.QualifiedName);
            return true;
        }

        foreach (var key in GetStringConstantKeys(definition.Expression, definition.Context))
        {
            if (!stringConstants.TryGetValue(key, out var candidates)) continue;
            if (candidates.Count != 1) break;
            if (!TryResolveConstantDefinition(candidates[0], sourceSha, stringConstants, resolving,
                    out value, out declarations))
                break;

            declarations.Insert(0, new ConstantDeclaration(
                definition.QualifiedName,
                MakeSpan(definition.Context.GetLocation(), definition.File, sourceSha, definition.SourceText)));
            resolving.Remove(definition.QualifiedName);
            return true;
        }

        resolving.Remove(definition.QualifiedName);
        return false;
    }

    private static IEnumerable<string> GetStringConstantKeys(ExpressionSyntax expression, SyntaxNode context)
    {
        if (expression is IdentifierNameSyntax identifier)
        {
            var containingType = context.AncestorsAndSelf().OfType<TypeDeclarationSyntax>().FirstOrDefault();
            if (containingType is not null)
            {
                var namespaceName = string.Join(".", containingType.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
                    .Reverse().Select(@namespace => @namespace.Name.ToString()));
                var typeName = string.Join(".", containingType.AncestorsAndSelf().OfType<TypeDeclarationSyntax>()
                    .Reverse().Select(type => type.Identifier.ValueText));
                var qualifiedTypeName = string.IsNullOrEmpty(namespaceName) ? typeName : namespaceName + "." + typeName;
                yield return qualifiedTypeName + "." + identifier.Identifier.ValueText;
                yield return typeName + "." + identifier.Identifier.ValueText;
            }
            yield return identifier.Identifier.ValueText;
            yield break;
        }
        if (expression is MemberAccessExpressionSyntax member)
        {
            var text = member.ToString().Replace("global::", "", StringComparison.Ordinal);
            yield return text;
            var parts = text.Split('.');
            if (parts.Length >= 2) yield return parts[^2] + "." + parts[^1];
            yield return parts[^1];
        }
    }

    private static string ResolveProcessingGroup(SeparatedSyntaxList<ArgumentSyntax> arguments,
        InvocationExpressionSyntax factory, string file, string sourceSha, string sourceText,
        List<ExtractionDiagnostic> diagnostics,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants)
    {
        var expression = FindArgument(arguments, 2, "processingGroup");
        if (expression is null) return "Update";
        if (TryGetString(expression, factory, stringConstants, out var group)) return group;
        AddDiagnostic(diagnostics, "NonLiteralProcessingGroup",
            "Processing group is dynamic or ambiguous and remains unresolved; the extractor does not substitute the FSM_API default.",
            expression, file, sourceSha, sourceText);
        return "Unresolved";
    }

    private static string? GetFactoryTypeExpression(InvocationExpressionSyntax invocation) =>
        invocation.Expression is MemberAccessExpressionSyntax factoryMember &&
        factoryMember.Expression is MemberAccessExpressionSyntax createMember &&
        createMember.Name.Identifier.ValueText == "Create"
            ? createMember.Expression.ToString()
            : null;

    private enum FsmApiFactoryKind
    {
        StringBacked,
        IntegerBacked,
        BotIntegerAdapter
    }

    private static bool TryGetFsmApiFactoryKind(
        InvocationExpressionSyntax invocation,
        out FsmApiFactoryKind kind)
    {
        kind = FsmApiFactoryKind.StringBacked;
        if (GetInvokedName(invocation) != "CreateFiniteStateMachine" ||
            invocation.Expression is not MemberAccessExpressionSyntax factoryMember ||
            factoryMember.Expression is not MemberAccessExpressionSyntax createMember ||
            createMember.Name.Identifier.ValueText != "Create")
            return false;

        const string stringType = "TheSingularityWorkshop.FSM_API.FsmApi";
        const string integerType = "TheSingularityWorkshop.FSM_API.IntegerBacked.FsmApi";
        const string botIntegerAdapterType = "SingularityBot.Behavior.BotFsmApi";
        var typeExpression = createMember.Expression.ToString();

        if (typeExpression == stringType) return true;
        if (typeExpression == integerType)
        {
            kind = FsmApiFactoryKind.IntegerBacked;
            return true;
        }
        if (typeExpression == botIntegerAdapterType)
        {
            kind = FsmApiFactoryKind.BotIntegerAdapter;
            return true;
        }

        var imports = GetApplicableUsingDirectives(invocation).ToArray();
        var alias = imports.FirstOrDefault(directive =>
            directive.Alias?.Name.Identifier.ValueText == typeExpression);
        if (alias is not null)
        {
            var target = alias.Name?.ToString();
            if (target == stringType) return true;
            if (target == integerType)
            {
                kind = FsmApiFactoryKind.IntegerBacked;
                return true;
            }
            if (target == botIntegerAdapterType)
            {
                kind = FsmApiFactoryKind.BotIntegerAdapter;
                return true;
            }
            return false;
        }

        if (typeExpression != "FsmApi") return false;

        var hasStringNamespace = imports.Any(directive =>
            directive.Alias is null &&
            directive.Name?.ToString() == "TheSingularityWorkshop.FSM_API");
        var hasIntegerNamespace = imports.Any(directive =>
            directive.Alias is null &&
            directive.Name?.ToString() == "TheSingularityWorkshop.FSM_API.IntegerBacked");

        if (hasStringNamespace == hasIntegerNamespace) return false;
        if (hasIntegerNamespace) kind = FsmApiFactoryKind.IntegerBacked;
        return true;
    }

    private static IReadOnlyList<UsingDirectiveSyntax> GetApplicableUsingDirectives(SyntaxNode node)
    {
        var root = node.SyntaxTree.GetRoot();
        var imports = new List<UsingDirectiveSyntax>();

        if (root is CompilationUnitSyntax compilationUnit)
            imports.AddRange(compilationUnit.Usings);

        // A namespace-scoped using applies only within its own namespace body.
        // Do not let an import in a sibling namespace authorize this call.
        var containingNamespace = node.AncestorsAndSelf()
            .OfType<BaseNamespaceDeclarationSyntax>()
            .FirstOrDefault();
        if (containingNamespace is not null)
            imports.AddRange(containingNamespace.Usings);

        return imports;
    }

    private static FsmGraph ParseMachine(
        IReadOnlyList<InvocationExpressionSyntax> chain,
        FsmApiFactoryKind factoryKind,
        string file,
        string sourceSha,
        string sourceText,
        List<ExtractionDiagnostic> diagnostics,
        bool hasPotentialFsmShadow,
        bool hasPinnedBotFsmApiAnyStateIdentifier,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants)
    {
        var factory = chain.First(call => GetInvokedName(call) == "CreateFiniteStateMachine");
        var factoryArgs = factory.ArgumentList.Arguments;
        var graph = new FsmGraph
        {
            Name = ReadStringArgument(factoryArgs, 0, "fsmName", factory, stringConstants) ?? "UnNamedFSM",
            ProcessRate = NormalizeFactoryProcessRate(ReadIntArgument(factoryArgs, 1, "processRate") ?? 0, factory, file, sourceSha, sourceText, diagnostics),
            ProcessingGroup = ResolveProcessingGroup(factoryArgs, factory, file, sourceSha, sourceText, diagnostics, stringConstants),
            RuntimeBackend = factoryKind == FsmApiFactoryKind.BotIntegerAdapter
                ? "FSM_API.IntegerBacked via BotFsmApi"
                : "FSM_API.StringBacked",
            Source = MakeSpan(factory.GetLocation(), file, sourceSha, sourceText)
        };

        var fsmNameExpression = FindArgument(factoryArgs, 0, "fsmName");
        if (fsmNameExpression is not null && TryGetConstantResolution(fsmNameExpression, factory, file, sourceSha, sourceText, stringConstants, out var nameResolution))
            graph.ConstantResolutions.Add(nameResolution);

        var processingGroupExpression = FindArgument(factoryArgs, 2, "processingGroup");
        if (processingGroupExpression is not null && TryGetConstantResolution(processingGroupExpression, factory, file, sourceSha, sourceText, stringConstants, out var groupResolution))
            graph.ConstantResolutions.Add(groupResolution);

        foreach (var call in chain)
        {
            var name = GetInvokedName(call);
            var arguments = call.ArgumentList.Arguments;

            switch (name)
            {
                case "State":
                    var stateNameExpression = FindArgument(arguments, 0, "name");
                    if (stateNameExpression is null || !TryGetString(stateNameExpression, call, stringConstants, out var stateName))
                    {
                        AddDiagnostic(diagnostics, "NonLiteralStateName", "State names must be string literals in the first extraction slice.", call, file, sourceSha, sourceText);
                        break;
                    }

                    if (TryGetConstantResolution(stateNameExpression!, call, file, sourceSha, sourceText, stringConstants, out var stateResolution))
                        graph.ConstantResolutions.Add(stateResolution);

                    graph.States.Add(new FsmState
                    {
                        Name = stateName,
                        OnEnter = CaptureExpression(arguments, 1, "onEnter", file, sourceSha, sourceText),
                        OnUpdate = CaptureExpression(arguments, 2, "onUpdate", file, sourceSha, sourceText),
                        OnExit = CaptureExpression(arguments, 3, "onExit", file, sourceSha, sourceText),
                        Source = MakeSpan(call.GetLocation(), file, sourceSha, sourceText)
                    });
                    break;

                case "WithInitialState":
                    if (FindArgument(arguments, 0, "stateName") is { } initialExpression && TryGetString(initialExpression, call, stringConstants, out var initial))
                    {
                        graph.InitialState = initial;
                        if (TryGetConstantResolution(initialExpression, call, file, sourceSha, sourceText, stringConstants, out var initialResolution))
                            graph.ConstantResolutions.Add(initialResolution);
                    }
                    else
                        AddDiagnostic(diagnostics, "NonLiteralInitialState", "Initial state must be a string literal to be resolved.", call, file, sourceSha, sourceText);
                    break;

                case "WithProcessRate":
                    if (FindArgument(arguments, 0, "rate") is { } rateExpression && TryGetInt(rateExpression, out var rate))
                        graph.ProcessRate = rate;
                    else
                        AddDiagnostic(diagnostics, "NonLiteralProcessRate", "Process rate is not a supported integer literal.", call, file, sourceSha, sourceText);
                    break;

                case "WithProcessingGroup":
                    if (FindArgument(arguments, 0, "groupName") is { } groupExpression && TryGetString(groupExpression, out var group))
                        graph.ProcessingGroup = group;
                    else
                        AddDiagnostic(diagnostics, "NonLiteralProcessingGroup", "Processing group must be a string literal to be resolved.", call, file, sourceSha, sourceText);
                    break;

                case "Transition":
                    graph.Transitions.Add(ParseTransition(arguments, false, factoryKind, call, file, sourceSha, sourceText, diagnostics, hasPotentialFsmShadow, hasPinnedBotFsmApiAnyStateIdentifier, stringConstants, graph.ConstantResolutions));
                    break;

                case "AnyTransition":
                    graph.Transitions.Add(ParseTransition(arguments, true, factoryKind, call, file, sourceSha, sourceText, diagnostics, hasPotentialFsmShadow, hasPinnedBotFsmApiAnyStateIdentifier, stringConstants, graph.ConstantResolutions));
                    break;

                case "BuildDefinition":
                    break;

                case "Build":
                    AddDiagnostic(diagnostics, "UnsupportedBuildTerminal", "Build() is not treated as BuildDefinition(); this graph requires the explicit definition-building terminal.", call, file, sourceSha, sourceText);
                    break;
            }
        }

        if (graph.InitialState is null && graph.States.Count > 0)
        {
            graph.InitialState = graph.States[0].Name;
            graph.InitialStateDerivedFrom = "FSM_API BuildDefinition default: first declared state";
        }

        if (graph.States.Count == 0)
            diagnostics.Add(new ExtractionDiagnostic
            {
                Code = "NoLiteralStates",
                Severity = "warning",
                Message = "No literal State(...) declarations were extracted; no synthetic state was created.",
                Source = graph.Source
            });

        var stateNames = graph.States.Select(s => s.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var transition in graph.Transitions)
        {
            if (transition.From != "*" && transition.From is not null && !stateNames.Contains(transition.From))
                diagnostics.Add(new ExtractionDiagnostic { Code = "UnknownTransitionSource", Severity = "warning", Message = $"Transition source '{transition.From}' is not a declared literal state.", Source = transition.Source });
            if (transition.To is not null && !stateNames.Contains(transition.To))
                diagnostics.Add(new ExtractionDiagnostic { Code = "UnknownTransitionTarget", Severity = "warning", Message = $"Transition target '{transition.To}' is not a declared literal state.", Source = transition.Source });
        }

        return graph;
    }

    private static int NormalizeFactoryProcessRate(int requestedRate, InvocationExpressionSyntax factory,
        string file, string sourceSha, string sourceText, List<ExtractionDiagnostic> diagnostics)
    {
        if (requestedRate >= -1) return requestedRate;

        AddDiagnostic(diagnostics, "FactoryProcessRateNormalized",
            $"FSM_API normalizes factory processRate {requestedRate} to 0; the graph records the effective value.",
            factory, file, sourceSha, sourceText);
        return 0;
    }

    private static FsmTransition ParseTransition(
        SeparatedSyntaxList<ArgumentSyntax> arguments,
        bool anyState,
        FsmApiFactoryKind factoryKind,
        InvocationExpressionSyntax call,
        string file,
        string sourceSha,
        string sourceText,
        List<ExtractionDiagnostic> diagnostics,
        bool hasPotentialFsmShadow,
        bool hasPinnedBotFsmApiAnyStateIdentifier,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants,
        List<StringConstantResolution> constantResolutions)
    {
        var fromArgumentName = factoryKind == FsmApiFactoryKind.BotIntegerAdapter ? "fromState" : "from";
        var toArgumentName = factoryKind == FsmApiFactoryKind.BotIntegerAdapter ? "toState" : "to";
        var fromExpression = anyState ? null : FindArgument(arguments, 0, fromArgumentName);
        var targetIndex = anyState ? 0 : 1;
        var conditionIndex = anyState ? 1 : 2;
        var targetExpression = FindArgument(arguments, targetIndex, toArgumentName);
        var condition = CaptureExpression(arguments, conditionIndex, "condition", file, sourceSha, sourceText);
        var from = anyState ? "*" : fromExpression is not null && TryGetString(fromExpression, call, stringConstants, out var fromName) ? fromName : null;
        var to = targetExpression is not null && TryGetString(targetExpression, call, stringConstants, out var toName) ? toName : null;

        if (fromExpression is not null &&
            TryGetConstantResolution(fromExpression, call, file, sourceSha, sourceText, stringConstants, out var fromResolution))
            constantResolutions.Add(fromResolution);
        if (targetExpression is not null &&
            TryGetConstantResolution(targetExpression, call, file, sourceSha, sourceText, stringConstants, out var toResolution))
            constantResolutions.Add(toResolution);

        if (!anyState && fromExpression is not null &&
            (factoryKind == FsmApiFactoryKind.BotIntegerAdapter
                ? IsPinnedBotFsmApiAnyStateIdentifier(fromExpression, call, hasPinnedBotFsmApiAnyStateIdentifier)
                : IsPinnedFsmApiAnyStateIdentifier(fromExpression, call, hasPotentialFsmShadow)))
        {
            // The pinned FSM_API contract defines FSM.AnyStateIdentifier as "__ANY_STATE__".
            // FSMBuilder routes that exact constant through its global any-state transition path.
            from = "*";
            anyState = true;
        }
        else if (!anyState && fromExpression is not null &&
            fromExpression.ToString().EndsWith("AnyStateIdentifier", StringComparison.Ordinal))
        {
            from = null;
            AddDiagnostic(diagnostics, "UnresolvedAnyStateIdentifier",
                "The expression resembles an any-state identifier but is not bound to the pinned FSM_API constant; it remains unresolved.",
                call, file, sourceSha, sourceText);
        }
        if (from is null && !anyState)
            AddDiagnostic(diagnostics, "NonLiteralTransitionSource", "Transition source is not a supported string literal.", call, file, sourceSha, sourceText);
        if (to is null)
            AddDiagnostic(diagnostics, "NonLiteralTransitionTarget", "Transition target is not a supported string literal.", call, file, sourceSha, sourceText);

        return new FsmTransition
        {
            From = from,
            To = to,
            IsAnyState = anyState,
            Condition = condition,
            Source = MakeSpan(call.GetLocation(), file, sourceSha, sourceText)
        };
    }

    private static bool IsPinnedBotFsmApiAnyStateIdentifier(
        ExpressionSyntax expression,
        InvocationExpressionSyntax call,
        bool hasPinnedBotFsmApiAnyStateIdentifier)
    {
        const string adapterType = "SingularityBot.Behavior.BotFsmApi";
        const string suffix = ".AnyStateIdentifier";
        var text = expression.ToString();
        if (!hasPinnedBotFsmApiAnyStateIdentifier || !text.EndsWith(suffix, StringComparison.Ordinal))
            return false;

        var qualifier = text[..^suffix.Length];
        if (qualifier == adapterType) return true;

        var imports = GetApplicableUsingDirectives(call);
        var alias = imports.FirstOrDefault(directive =>
            directive.Alias?.Name.Identifier.ValueText == qualifier);
        if (alias is not null)
            return alias.Name?.ToString() == adapterType;

        return qualifier == "BotFsmApi" && imports.Any(directive =>
            directive.Alias is null && directive.Name?.ToString() == "SingularityBot.Behavior");
    }

    private static bool HasPinnedBotFsmApiAnyStateIdentifier(SyntaxNode root)
    {
        return root.DescendantNodes().OfType<ClassDeclarationSyntax>().Any(type =>
            type.Identifier.ValueText == "BotFsmApi" &&
            type.Ancestors().OfType<BaseNamespaceDeclarationSyntax>()
                .Any(@namespace => @namespace.Name.ToString() == "SingularityBot.Behavior") &&
            type.Members.OfType<FieldDeclarationSyntax>().Any(field =>
                field.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword)) &&
                field.Declaration.Type.ToString() == "string" &&
                field.Declaration.Variables.Any(variable =>
                    variable.Identifier.ValueText == "AnyStateIdentifier" &&
                    variable.Initializer is not null &&
                    TryGetString(variable.Initializer.Value, out var value) &&
                    value == FsmApiAnyStateIdentifierValue)));
    }

    private static bool IsPinnedFsmApiAnyStateIdentifier(
        ExpressionSyntax expression,
        InvocationExpressionSyntax call,
        bool hasPotentialFsmShadow)
    {
        const string fullyQualified = "TheSingularityWorkshop.FSM_API.FSM.AnyStateIdentifier";
        var text = expression.ToString();
        if (text == fullyQualified) return !hasPotentialFsmShadow;
        if (text != "FSM.AnyStateIdentifier" || hasPotentialFsmShadow) return false;

        var imports = GetApplicableUsingDirectives(call);
        var hasApiNamespaceImport = imports.Any(importDirective =>
            importDirective.Alias is null &&
            importDirective.Name?.ToString() == "TheSingularityWorkshop.FSM_API");
        var hasFsmAlias = imports.Any(importDirective =>
            importDirective.Alias?.Name.Identifier.ValueText == "FSM");

        return hasApiNamespaceImport && !hasFsmAlias;
    }

    private static CapturedExpression? CaptureExpression(SeparatedSyntaxList<ArgumentSyntax> arguments, int index,
        string argumentName, string file, string sourceSha, string sourceText)
    {
        var expression = FindArgument(arguments, index, argumentName);
        if (expression is null) return null;
        return new CapturedExpression
        {
            Text = expression.ToString(),
            Source = MakeSpan(expression.GetLocation(), file, sourceSha, sourceText)
        };
    }

    private static IReadOnlyList<InvocationExpressionSyntax> GetInvocationChain(InvocationExpressionSyntax terminal)
    {
        var chain = new List<InvocationExpressionSyntax>();
        ExpressionSyntax? current = terminal;
        while (current is InvocationExpressionSyntax invocation)
        {
            chain.Add(invocation);
            current = invocation.Expression is MemberAccessExpressionSyntax member ? member.Expression : null;
        }
        chain.Reverse();
        return chain;
    }

    private static string? GetInvokedName(InvocationExpressionSyntax invocation) =>
        invocation.Expression switch
        {
            IdentifierNameSyntax identifier => identifier.Identifier.ValueText,
            MemberAccessExpressionSyntax member => member.Name.Identifier.ValueText,
            _ => null
        };

    private static string? ReadStringArgument(
        SeparatedSyntaxList<ArgumentSyntax> args,
        int position,
        string name,
        SyntaxNode context,
        IReadOnlyDictionary<string, List<StringConstantDefinition>> stringConstants)
    {
        var expression = FindArgument(args, position, name);
        return expression is not null && TryGetString(expression, context, stringConstants, out var value) ? value : null;
    }

    private static int? ReadIntArgument(SeparatedSyntaxList<ArgumentSyntax> args, int position, string name)
    {
        var expression = FindArgument(args, position, name);
        return expression is not null && TryGetInt(expression, out var value) ? value : null;
    }

    private static ExpressionSyntax? FindArgument(SeparatedSyntaxList<ArgumentSyntax> args, int position, string name)
    {
        var named = args.FirstOrDefault(argument => argument.NameColon?.Name.Identifier.ValueText == name);
        if (named is not null) return named.Expression;

        var positional = args.Where(argument => argument.NameColon is null).Select(argument => argument.Expression).ToArray();
        return positional.Length > position ? positional[position] : null;
    }

    private static bool TryGetString(ExpressionSyntax expression, out string value)
    {
        if (expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.StringLiteralExpression))
        {
            value = literal.Token.ValueText;
            return true;
        }
        value = "";
        return false;
    }

    private static bool TryGetInt(ExpressionSyntax expression, out int value)
    {
        if (expression is LiteralExpressionSyntax literal && literal.IsKind(SyntaxKind.NumericLiteralExpression)
            && int.TryParse(literal.Token.ValueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
            return true;

        if (expression is PrefixUnaryExpressionSyntax unary && unary.IsKind(SyntaxKind.UnaryMinusExpression)
            && unary.Operand is LiteralExpressionSyntax negativeLiteral
            && negativeLiteral.IsKind(SyntaxKind.NumericLiteralExpression)
            && int.TryParse(negativeLiteral.Token.ValueText, NumberStyles.Integer, CultureInfo.InvariantCulture, out var magnitude))
        {
            value = -magnitude;
            return true;
        }

        value = 0;
        return false;
    }

    private static void AddDiagnostic(List<ExtractionDiagnostic> diagnostics, string code, string message,
        SyntaxNode node, string file, string sourceSha, string sourceText) =>
        diagnostics.Add(new ExtractionDiagnostic
        {
            Code = code,
            Severity = "warning",
            Message = message,
            Source = MakeSpan(node.GetLocation(), file, sourceSha, sourceText)
        });

    private static SourceSpan MakeSpan(Location location, string file, string sourceSha, string sourceText)
    {
        var span = location.GetLineSpan();
        var start = span.StartLinePosition;
        var end = span.EndLinePosition;
        return new SourceSpan
        {
            File = file,
            StartLine = start.Line + 1,
            StartColumn = start.Character + 1,
            EndLine = end.Line + 1,
            EndColumn = end.Character + 1,
            StartOffset = location.SourceSpan.Start,
            Length = location.SourceSpan.Length,
            SourceSha = sourceSha
        };
    }
}

internal sealed record ParsedSourceFile(string Text, SyntaxTree Tree, SyntaxNode Root, string RelativePath);
internal sealed record StringConstantDefinition(string QualifiedName, ExpressionSyntax Expression, SyntaxNode Context, string File, string SourceText);
internal sealed record StringConstantResolution(string Expression, string Value, SourceSpan UseSite, List<ConstantDeclaration> Declarations);
internal sealed record ConstantDeclaration(string QualifiedName, SourceSpan Source);

internal sealed class ExtractionDocument
{
    public string SchemaVersion { get; init; } = "1";
    public string SourceRepository { get; init; } = "";
    public string SourceSha { get; init; } = "";
    public string ApiContractRepository { get; init; } = "";
    public string ApiContractSha { get; init; } = "";
    public string ApiContractAnyStateIdentifierValue { get; init; } = "";
    public List<FsmGraph> Machines { get; set; } = [];
    public List<ExtractionDiagnostic> Diagnostics { get; set; } = [];
}

internal sealed class FsmGraph
{
    public string Name { get; set; } = "UnNamedFSM";
    public int ProcessRate { get; set; }
    public string ProcessingGroup { get; set; } = "Update";
    public string RuntimeBackend { get; set; } = "FSM_API.StringBacked";
    public string? InitialState { get; set; }
    public string? InitialStateDerivedFrom { get; set; }
    public SourceSpan Source { get; set; } = new();
    public List<StringConstantResolution> ConstantResolutions { get; set; } = [];
    public List<FsmState> States { get; set; } = [];
    public List<FsmTransition> Transitions { get; set; } = [];
}

internal sealed class FsmState
{
    public string Name { get; set; } = "";
    public CapturedExpression? OnEnter { get; set; }
    public CapturedExpression? OnUpdate { get; set; }
    public CapturedExpression? OnExit { get; set; }
    public SourceSpan Source { get; set; } = new();
}

internal sealed class FsmTransition
{
    public string? From { get; set; }
    public string? To { get; set; }
    public bool IsAnyState { get; set; }
    public CapturedExpression? Condition { get; set; }
    public SourceSpan Source { get; set; } = new();
}

internal sealed class CapturedExpression
{
    public string Text { get; set; } = "";
    public SourceSpan Source { get; set; } = new();
}

internal sealed class ExtractionDiagnostic
{
    public string Code { get; set; } = "";
    public string Severity { get; set; } = "warning";
    public string Message { get; set; } = "";
    public SourceSpan? Source { get; set; }
}

internal sealed class SourceSpan
{
    public string File { get; set; } = "";
    public int StartLine { get; set; }
    public int StartColumn { get; set; }
    public int EndLine { get; set; }
    public int EndColumn { get; set; }
    public int StartOffset { get; set; }
    public int Length { get; set; }
    public string SourceSha { get; set; } = "";
}
