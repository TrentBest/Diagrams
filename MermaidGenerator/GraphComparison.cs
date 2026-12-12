using System.Text.Json;
using System.Text.Json.Serialization;

internal static class GraphComparison
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public static int Run(string beforePath, string afterPath, string outputPath)
    {
        if (!File.Exists(beforePath) || !File.Exists(afterPath))
        {
            Console.Error.WriteLine("Both comparison snapshot files must exist.");
            return 2;
        }

        try
        {
            var before = JsonSerializer.Deserialize<ExtractionDocument>(File.ReadAllText(beforePath))
                ?? throw new InvalidDataException("Before snapshot is empty or invalid.");
            var after = JsonSerializer.Deserialize<ExtractionDocument>(File.ReadAllText(afterPath))
                ?? throw new InvalidDataException("After snapshot is empty or invalid.");
            var comparison = Compare(before, after);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
            File.WriteAllText(outputPath, JsonSerializer.Serialize(comparison, JsonOptions) + Environment.NewLine);
            Console.WriteLine($"Compared {before.Machines.Count} before / {after.Machines.Count} after FSM graph(s): " +
                $"{comparison.Machines.Count(m => m.Status == "added")} added, " +
                $"{comparison.Machines.Count(m => m.Status == "removed")} removed, " +
                $"{comparison.Machines.Count(m => m.Status == "changed")} changed, " +
                $"{comparison.Machines.Count(m => m.Status == "unchanged")} unchanged, " +
                $"{comparison.Ambiguities.Count} ambiguous identity group(s).");
            return 0;
        }
        catch (Exception exception) when (exception is IOException or JsonException)
        {
            Console.Error.WriteLine($"Graph comparison failed: {exception.Message}");
            return 2;
        }
    }

    public static GraphComparisonDocument Compare(ExtractionDocument before, ExtractionDocument after)
    {
        var result = new GraphComparisonDocument
        {
            SchemaVersion = "1",
            Before = new SnapshotIdentity { Repository = before.SourceRepository, SourceSha = before.SourceSha },
            After = new SnapshotIdentity { Repository = after.SourceRepository, SourceSha = after.SourceSha }
        };

        var beforeGroups = before.Machines.GroupBy(Identity, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
        var afterGroups = after.Machines.GroupBy(Identity, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        foreach (var key in beforeGroups.Keys.Union(afterGroups.Keys, StringComparer.Ordinal).OrderBy(value => value, StringComparer.Ordinal))
        {
            beforeGroups.TryGetValue(key, out var oldMachines);
            afterGroups.TryGetValue(key, out var newMachines);
            oldMachines ??= [];
            newMachines ??= [];

            if (oldMachines.Count > 1 || newMachines.Count > 1)
            {
                result.Ambiguities.Add(new AmbiguousMachineIdentity
                {
                    Identity = key,
                    BeforeCount = oldMachines.Count,
                    AfterCount = newMachines.Count,
                    BeforeSources = oldMachines.Select(machine => machine.Source).OrderBy(SourceSortKey, StringComparer.Ordinal).ToList(),
                    AfterSources = newMachines.Select(machine => machine.Source).OrderBy(SourceSortKey, StringComparer.Ordinal).ToList()
                });
                continue;
            }

            if (oldMachines.Count == 0)
            {
                result.Machines.Add(new MachineComparison { Identity = key, Name = newMachines[0].Name, Status = "added", After = newMachines[0] });
                continue;
            }
            if (newMachines.Count == 0)
            {
                result.Machines.Add(new MachineComparison { Identity = key, Name = oldMachines[0].Name, Status = "removed", Before = oldMachines[0] });
                continue;
            }

            var oldMachine = oldMachines[0];
            var newMachine = newMachines[0];
            var changes = DescribeChanges(oldMachine, newMachine);
            result.Machines.Add(new MachineComparison
            {
                Identity = key,
                Name = newMachine.Name,
                Status = changes.Count == 0 ? "unchanged" : "changed",
                Changes = changes,
                Before = oldMachine,
                After = newMachine
            });
        }

        result.Machines = result.Machines.OrderBy(machine => machine.Name, StringComparer.Ordinal)
            .ThenBy(machine => machine.Identity, StringComparer.Ordinal).ToList();
        result.Ambiguities = result.Ambiguities.OrderBy(item => item.Identity, StringComparer.Ordinal).ToList();
        result.Diagnostics = CompareDiagnostics(before.Diagnostics, after.Diagnostics);
        return result;
    }

    private static List<DiagnosticComparison> CompareDiagnostics(
        IReadOnlyList<ExtractionDiagnostic> before, IReadOnlyList<ExtractionDiagnostic> after)
    {
        var beforeGroups = before.GroupBy(DiagnosticKey, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
        var afterGroups = after.GroupBy(DiagnosticKey, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
        var result = new List<DiagnosticComparison>();

        foreach (var key in beforeGroups.Keys.Union(afterGroups.Keys, StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal))
        {
            beforeGroups.TryGetValue(key, out var oldItems);
            afterGroups.TryGetValue(key, out var newItems);
            oldItems ??= [];
            newItems ??= [];
            result.Add(new DiagnosticComparison
            {
                Identity = key,
                Status = oldItems.Count == 0 ? "added" : newItems.Count == 0 ? "removed" :
                    oldItems.Count == newItems.Count ? "unchanged" : "changed",
                BeforeCount = oldItems.Count,
                AfterCount = newItems.Count,
                Before = oldItems,
                After = newItems
            });
        }

        return result;
    }

    private static string DiagnosticKey(ExtractionDiagnostic diagnostic) =>
        JsonSerializer.Serialize(new object?[] { diagnostic.Code, diagnostic.Severity, diagnostic.Message,
            diagnostic.Source?.File });

    private static List<string> DescribeChanges(FsmGraph before, FsmGraph after)
    {
        var changes = new List<string>();
        if (before.ProcessRate != after.ProcessRate) changes.Add("processRate");
        if (before.ProcessingGroup != after.ProcessingGroup) changes.Add("processingGroup");
        if (before.RuntimeBackend != after.RuntimeBackend) changes.Add("runtimeBackend");
        if (before.InitialState != after.InitialState) changes.Add("initialState");
        if (before.InitialStateDerivedFrom != after.InitialStateDerivedFrom) changes.Add("initialStateDerivation");

        var beforeStates = before.States.Select(state => state.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        var afterStates = after.States.Select(state => state.Name).OrderBy(name => name, StringComparer.Ordinal).ToArray();
        if (!beforeStates.SequenceEqual(afterStates, StringComparer.Ordinal)) changes.Add("states");

        var beforeTransitions = before.Transitions.Select(TransitionKey).OrderBy(key => key, StringComparer.Ordinal).ToArray();
        var afterTransitions = after.Transitions.Select(TransitionKey).OrderBy(key => key, StringComparer.Ordinal).ToArray();
        if (!beforeTransitions.SequenceEqual(afterTransitions, StringComparer.Ordinal)) changes.Add("transitions");

        if (!CapturedExpressions(before).SequenceEqual(CapturedExpressions(after), StringComparer.Ordinal))
            changes.Add("capturedExpressions");
        if (!ConstantResolutions(before).SequenceEqual(ConstantResolutions(after), StringComparer.Ordinal))
            changes.Add("constantResolutions");
        return changes;
    }

    private static string Identity(FsmGraph machine) =>
        JsonSerializer.Serialize(new[] { machine.Name, machine.RuntimeBackend });

    private static string TransitionKey(FsmTransition transition) =>
        JsonSerializer.Serialize(new object?[] { transition.From, transition.To, transition.IsAnyState, transition.Condition?.Text });

    private static IEnumerable<string> CapturedExpressions(FsmGraph machine) =>
        machine.States.SelectMany(state => new[]
        {
            JsonSerializer.Serialize(new object?[] { state.Name, "onEnter", state.OnEnter?.Text }),
            JsonSerializer.Serialize(new object?[] { state.Name, "onUpdate", state.OnUpdate?.Text }),
            JsonSerializer.Serialize(new object?[] { state.Name, "onExit", state.OnExit?.Text })
        }).Concat(machine.Transitions.Select(transition =>
            JsonSerializer.Serialize(new object?[] { "transition", transition.From, transition.To, transition.Condition?.Text })))
          .OrderBy(value => value, StringComparer.Ordinal);

    private static IEnumerable<string> ConstantResolutions(FsmGraph machine) =>
        machine.ConstantResolutions.Select(resolution =>
            JsonSerializer.Serialize(new object?[] { resolution.Expression, resolution.Value,
                resolution.Declarations.Select(declaration => declaration.QualifiedName).ToArray() }))
            .OrderBy(value => value, StringComparer.Ordinal);

    private static string SourceSortKey(SourceSpan source) =>
        $"{source.File}|{source.StartLine:D8}|{source.StartColumn:D8}|{source.SourceSha}";
}

internal sealed class GraphComparisonDocument
{
    public string SchemaVersion { get; set; } = "1";
    public SnapshotIdentity Before { get; set; } = new();
    public SnapshotIdentity After { get; set; } = new();
    public List<MachineComparison> Machines { get; set; } = [];
    public List<AmbiguousMachineIdentity> Ambiguities { get; set; } = [];
    public List<DiagnosticComparison> Diagnostics { get; set; } = [];
}

internal sealed class SnapshotIdentity
{
    public string Repository { get; set; } = "";
    public string SourceSha { get; set; } = "";
}

internal sealed class MachineComparison
{
    public string Identity { get; set; } = "";
    public string Name { get; set; } = "";
    public string Status { get; set; } = "";
    public List<string> Changes { get; set; } = [];
    public FsmGraph? Before { get; set; }
    public FsmGraph? After { get; set; }
}

internal sealed class AmbiguousMachineIdentity
{
    public string Identity { get; set; } = "";
    public int BeforeCount { get; set; }
    public int AfterCount { get; set; }
    public List<SourceSpan> BeforeSources { get; set; } = [];
    public List<SourceSpan> AfterSources { get; set; } = [];
}

internal sealed class DiagnosticComparison
{
    public string Identity { get; set; } = "";
    public string Status { get; set; } = "";
    public int BeforeCount { get; set; }
    public int AfterCount { get; set; }
    public List<ExtractionDiagnostic> Before { get; set; } = [];
    public List<ExtractionDiagnostic> After { get; set; } = [];
}
