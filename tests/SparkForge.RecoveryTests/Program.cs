using System.Text;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Schemas;
using SparkForge.Infrastructure.Builders;
using SparkForge.Infrastructure.Diagnostics;
using SparkForge.Infrastructure.Packages;

var tests = new (string Name, Func<Task> Run)[]
{
    ("New document is an empty ZeroSpark shell", TestNewDocument),
    ("JSON duplicate properties are rejected", TestDuplicateProperties),
    ("UTF-16 LE with BOM round-trips", TestUtf16RoundTrip),
    ("Unique entry names are deterministic", TestUniqueEntryNames),
    ("All embedded templates load", TestTemplates),
    ("Customize schema exposes requested animation and move donors", TestCustomizeSchema),
    ("Simple slot matrix is exactly panels 0-2 and slots 0-3", TestSlotMatrix),
    ("Supported slot zero remains supported", TestSupportedSlot),
    ("Slot four is invalid and receives a supported recommendation", TestInvalidSlotFour),
    ("Recommendations never return an out-of-range slot", TestRecommendationRange),
    ("Imported slot four is excluded from occupancy and preserved", TestImportedSlotFourOccupancy),
    ("Graph import preserves slot four without silent correction", TestGraphImportPreservesSlotFour),
    ("Graph validation labels imported slot four unsupported", TestGraphValidation),
    ("Graph generation preserves untouched imported slot four", TestGraphGenerationPreservesSlotFour),
    ("Draft graph slot collisions block export", TestDraftGraphSlotConflict),
    ("Exact Unverum JSON replacement requires explicit approval", TestApprovedPackageJsonUpdate),
    ("Semantic JSON comparison ignores object instance identity", TestSemanticComparison),
    ("Tab headers use a theme-owned readable template", TestThemeOwnedTabHeaders),
    ("Quick Build keeps donor modifiers adjacent and route scrolling isolated", TestQuickBuildInteractionLayout)
};

var failures = new List<string>();
foreach (var test in tests)
{
    try
    {
        await test.Run();
        Console.WriteLine($"PASS {test.Name}");
    }
    catch (Exception ex)
    {
        failures.Add($"{test.Name}: {ex.Message}");
        Console.WriteLine($"FAIL {test.Name}");
    }
}

Console.WriteLine();
Console.WriteLine($"{tests.Length - failures.Count} passed; {failures.Count} failed.");
if (failures.Count > 0)
{
    foreach (var failure in failures)
    {
        Console.Error.WriteLine(failure);
    }

    return 1;
}

return 0;

static Task TestNewDocument()
{
    var documents = new JsonDocumentService();
    var document = documents.CreateNew();
    Assert(documents.IsEmptyShell(document), "A new document was not recognized as an empty shell.");
    Assert(document.Root["ZeroSparkVersion"]?.GetValue<int>() == 1, "ZeroSparkVersion was not initialized to 1.");
    return Task.CompletedTask;
}

static Task TestDuplicateProperties()
{
    var documents = new JsonDocumentService();
    AssertThrows<JsonDocumentFormatException>(
        () => documents.Load(Encoding.UTF8.GetBytes("""{"ZeroSparkVersion":1,"ZeroSparkVersion":1}""")),
        "Duplicate root properties were accepted.");
    return Task.CompletedTask;
}

static Task TestUtf16RoundTrip()
{
    var documents = new JsonDocumentService();
    var payload = Encoding.Unicode.GetBytes("""{"ZeroSparkVersion":1}""");
    var preamble = Encoding.Unicode.GetPreamble();
    var bytes = preamble.Concat(payload).ToArray();
    var document = documents.Load(bytes);
    Assert(document.CharacterEncoding == JsonCharacterEncoding.Utf16LittleEndian, "UTF-16 LE was not detected.");
    Assert(document.HasByteOrderMark, "The UTF-16 BOM was not preserved.");
    var serialized = documents.Serialize(document);
    Assert(serialized.Take(preamble.Length).SequenceEqual(preamble), "Serialization did not preserve the UTF-16 BOM.");
    var reloaded = documents.Load(serialized);
    Assert(JsonSemanticComparer.AreEquivalent(document.Root, reloaded.Root), "UTF-16 serialization changed JSON semantics.");
    return Task.CompletedTask;
}

static Task TestUniqueEntryNames()
{
    var documents = new JsonDocumentService();
    var group = new JsonObject
    {
        ["Entry"] = new JsonObject(),
        ["Entry_2"] = new JsonObject()
    };
    Assert(documents.CreateUniqueEntryName(group, "Entry") == "Entry_3", "The next deterministic suffix was not selected.");
    return Task.CompletedTask;
}

static async Task TestTemplates()
{
    var documents = new JsonDocumentService();
    var templates = new BuiltInTemplateCatalog(documents);
    Assert(templates.Templates.Count == 10, "The embedded template catalog does not contain ten templates.");
    foreach (var descriptor in templates.Templates)
    {
        var result = await templates.CreateDocumentAsync(
            new PackageStarterSource(PackageStarterKind.BuiltInTemplate, descriptor.Id));
        Assert(result.RequiredEntries.Count > 0, $"Template '{descriptor.DisplayName}' did not insert an action entry.");
    }
}

static Task TestCustomizeSchema()
{
    var schema = ZeroSparkActionSchemas.All.Single(item => item.CanonicalName == "CustomizeCharacter");
    var fields = schema.Fields.Select(item => item.JsonName).ToHashSet(StringComparer.Ordinal);
    foreach (var required in new[] { "IntroAnimation", "Blast1", "Blast2", "Ultimate" })
    {
        Assert(fields.Contains(required), $"CustomizeCharacter is missing '{required}'.");
    }

    Assert(
        ZeroSparkActionSchemas.All.SelectMany(item => item.Fields).Any(item => item.JsonName == "CharacterSelectAnimation"),
        "The documented action schemas are missing CharacterSelectAnimation.");
    return Task.CompletedTask;
}

static Task TestSlotMatrix()
{
    var service = new SlotRecommendationService();
    var result = service.Recommend(null, Request(slot: 0));
    Assert(result.Matrix.Count == 12, "The simple occupancy matrix must contain exactly 12 coordinates.");
    Assert(result.Matrix.All(item => item.Panel is >= 0 and <= 2), "The matrix contains an unsupported panel.");
    Assert(result.Matrix.All(item => item.Slot is >= 0 and <= 3), "The matrix contains an unsupported slot.");
    return Task.CompletedTask;
}

static Task TestSupportedSlot()
{
    var result = new SlotRecommendationService().Recommend(null, Request(slot: 0));
    Assert(!result.RequestedIsUnsupported, "Slot 0 was marked unsupported.");
    Assert(result.Recommended == new SlotCoordinate(0, 0), "Slot 0 was not retained when no conflict was known.");
    return Task.CompletedTask;
}

static Task TestInvalidSlotFour()
{
    var result = new SlotRecommendationService().Recommend(null, Request(slot: 4));
    Assert(result.RequestedIsUnsupported, "Slot 4 was treated as a normal slot.");
    Assert(result.Requested.IsUnsupported, "The requested coordinate does not carry the unsupported marker.");
    Assert(result.Recommended is { Slot: >= 0 and <= 3 }, "Slot 4 did not receive a supported recommendation.");
    Assert(result.Message.Contains("invalid or unsupported", StringComparison.OrdinalIgnoreCase), "The slot 4 message is not explicit.");
    return Task.CompletedTask;
}

static Task TestRecommendationRange()
{
    var service = new SlotRecommendationService();
    for (var slot = -3; slot <= 8; slot++)
    {
        var result = service.Recommend(null, Request(slot));
        Assert(result.Recommended is null or { Slot: >= 0 and <= 3 }, $"Requested slot {slot} produced recommendation {result.Recommended?.Slot}.");
    }

    return Task.CompletedTask;
}

static Task TestImportedSlotFourOccupancy()
{
    var imported = Reference(slot: 4);
    var occupied = Reference(slot: 0);
    var snapshot = Snapshot(imported, occupied);
    var result = new SlotRecommendationService().Recommend(snapshot, Request(slot: 0));
    Assert(imported.Slot == 4, "The imported slot was silently rewritten.");
    Assert(result.Matrix.Count(item => item.State != SlotOccupancyState.Free) == 1, "Slot 4 incorrectly contributed to occupancy.");
    Assert(result.Recommended is { Slot: >= 0 and <= 3 }, "The occupied supported slot did not receive a supported alternative.");
    Assert(result.Message.Contains("out-of-range", StringComparison.OrdinalIgnoreCase), "The excluded imported observation was not reported.");
    return Task.CompletedTask;
}

static Task TestGraphImportPreservesSlotFour()
{
    var (_, graph) = ImportSlotFourGraph();
    Assert(graph.Edges.Count == 1, "The transformation entry was not mapped.");
    Assert(graph.Edges[0].Slot == 4, "Graph import silently corrected slot 4.");
    Assert(!graph.Edges[0].IsDirty, "An untouched imported edge was marked dirty.");
    return Task.CompletedTask;
}

static Task TestGraphValidation()
{
    var (service, graph) = ImportSlotFourGraph();
    var finding = service.Validate(graph).SingleOrDefault(item => item.Code == "UNSUPPORTED_SLOT");
    Assert(finding is not null, "Graph validation did not flag slot 4.");
    Assert(finding!.Severity == FindingSeverity.Warning, "Untouched imported slot 4 should be preserved behind a warning.");
    Assert(finding.Message.Contains("invalid or unsupported", StringComparison.OrdinalIgnoreCase), "The graph warning is not explicit.");
    return Task.CompletedTask;
}

static Task TestGraphGenerationPreservesSlotFour()
{
    var (service, graph) = ImportSlotFourGraph();
    var preview = service.Generate(graph);
    var value = (JsonObject)preview.Document.Root["TransformationChain"]!["SetTransformation(Test)"]!;
    Assert(value["SlotNumber"]?.GetValue<int>() == 4, "Graph generation silently rewrote untouched imported slot 4.");
    return Task.CompletedTask;
}

static Task TestDraftGraphSlotConflict()
{
    var documents = new JsonDocumentService();
    var service = new TransformationGraphService(documents);
    var graph = service.Create();
    service.AddNode(graph, Character("0000_00", "Start"));
    service.AddNode(graph, Character("0000_01", "Branch A"));
    service.AddNode(graph, Character("0000_02", "Branch B"));
    service.Connect(graph, "0000_00", "0000_01");
    service.Connect(graph, "0000_00", "0000_02");

    var findings = service.Validate(graph);
    Assert(findings.Any(item => item.Code == "GRAPH_SLOT_CONFLICT" && item.Severity == FindingSeverity.Error),
        "Two branches sharing Panel 0 / Slot 0 were not treated as a blocking conflict.");
    Assert(!service.Generate(graph).IsValid, "A conflicting draft graph was allowed to export.");
    return Task.CompletedTask;
}

static Task TestApprovedPackageJsonUpdate()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var packageRoot = Path.Combine(root, "ExistingPackage");
        Directory.CreateDirectory(packageRoot);
        File.WriteAllText(Path.Combine(packageRoot, "mod.json"), """{"name":"ExistingPackage","version":"1.0.0"}""");
        File.WriteAllText(Path.Combine(packageRoot, "Existing.json"), """{"ZeroSparkVersion":1}""");

        var settings = new SparkForge.Core.Settings.SparkForgeSettings { UnverumModsRoot = root };
        var routing = new PackageRoutingService(settings, new PackageNamePolicy());
        var profile = routing.CreateProfiles(settings).Single(item => item.Mode == PackageOutputMode.Unverum);
        var rejected = routing.BuildPreview(new PackageCreationRequest(
            "ExistingPackage",
            PackageOutputMode.Unverum,
            profile,
            "Existing.json",
            root,
            PackageStarterSource.Empty,
            OverwritePolicy: PackageOverwritePolicy.Reject,
            OpenProjectAutomatically: false));
        Assert(!rejected.IsValid, "An existing package JSON was accepted without approval.");

        var approved = routing.BuildPreview(rejected.Request with { OverwritePolicy = PackageOverwritePolicy.ReplaceJsonOnly });
        Assert(approved.IsValid, "Explicit approval did not allow the exact package JSON update.");
        Assert(approved.Operations.Any(item => item.Contains("Preserve existing package manifest", StringComparison.Ordinal)),
            "The approved update does not state that package files are preserved.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
    return Task.CompletedTask;
}

static Task TestSemanticComparison()
{
    var left = JsonNode.Parse("""{"a":1,"b":{"c":true}}""");
    var right = JsonNode.Parse("""{"a":1,"b":{"c":true}}""");
    Assert(JsonSemanticComparer.AreEquivalent(left, right), "Equivalent JSON nodes were not recognized.");
    return Task.CompletedTask;
}

static Task TestThemeOwnedTabHeaders()
{
    var app = ReadRepositoryFile("src", "SparkForge.App", "App.xaml");
    Assert(app.Contains("<ControlTemplate TargetType=\"{x:Type TabItem}\">", StringComparison.Ordinal),
        "TabItem still relies on the Windows default control template.");
    Assert(app.Contains("TextElement.Foreground=\"{TemplateBinding Foreground}\"", StringComparison.Ordinal),
        "The TabItem template does not explicitly carry the theme foreground into its header.");
    Assert(app.Contains("Property=\"IsSelected\" Value=\"True\">", StringComparison.Ordinal)
           && app.Contains("Property=\"IsKeyboardFocusWithin\" Value=\"True\">", StringComparison.Ordinal),
        "The TabItem template does not cover selected and keyboard-focus states.");
    return Task.CompletedTask;
}

static Task TestQuickBuildInteractionLayout()
{
    var workspace = ReadRepositoryFile("src", "SparkForge.App", "views", "QuickBuildWorkspace.xaml");
    Assert(!workspace.Contains("Header=\"Move-slot substitutions\"", StringComparison.Ordinal),
        "Move substitutions are still buried in a secondary Expander.");
    foreach (var option in new[]
             {
                 "Use this donor's Skill 2",
                 "Use this donor's Skill 1",
                 "Use this donor's Blast 2",
                 "Use this donor's Blast 1",
                 "Use this donor's Ultimate"
             })
    {
        Assert(workspace.Contains(option, StringComparison.Ordinal), $"The adjacent donor option '{option}' is missing.");
    }

    Assert(workspace.Contains("PreviewMouseWheel=\"RouteEditorPreviewMouseWheel\"", StringComparison.Ordinal),
        "The route editor does not isolate its mouse-wheel input.");
    Assert(workspace.Contains("Height=\"500\"", StringComparison.Ordinal),
        "The route editor is not constrained to an independent viewport.");
    return Task.CompletedTask;
}

static string ReadRepositoryFile(params string[] parts)
{
    var directory = new DirectoryInfo(AppContext.BaseDirectory);
    while (directory is not null)
    {
        var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
        if (File.Exists(candidate))
        {
            return File.ReadAllText(candidate);
        }

        directory = directory.Parent;
    }

    throw new FileNotFoundException($"Could not locate repository file '{Path.Combine(parts)}'.");
}

static CharacterRecord Character(string id, string name)
{
    return new CharacterRecord(id, name, null, null, CharacterSource.Manual);
}

static SlotRecommendationRequest Request(int slot)
{
    return new SlotRecommendationRequest("0000_00", null, "0000_01", 0, slot, 2);
}

static TransformationReference Reference(int slot)
{
    return new TransformationReference(
        "fixture.json",
        "Direct",
        "TransformationChain",
        $"SetTransformation(Slot{slot})",
        "0000_00",
        "0000_01",
        null,
        0,
        slot,
        false);
}

static JsonReferenceIndexSnapshot Snapshot(params TransformationReference[] transformations)
{
    return new JsonReferenceIndexSnapshot(
        Array.Empty<IndexedJsonEntry>(),
        Array.Empty<JsonReference>(),
        transformations,
        Array.Empty<string>(),
        1,
        1,
        DateTimeOffset.UtcNow,
        false);
}

static (TransformationGraphService Service, TransformationGraphDocument Graph) ImportSlotFourGraph()
{
    var documents = new JsonDocumentService();
    var document = documents.Load(
        Encoding.UTF8.GetBytes(
            """
            {
              "ZeroSparkVersion": 1,
              "TransformationChain": {
                "SetTransformation(Test)": {
                  "TargetCharacterID": "0000_00",
                  "SlotNumber": 4,
                  "Panel": 0,
                  "SelectAnimationToCopy": 0,
                  "ResultingCharacter": "0000_01",
                  "ConsumeBlastStock": 1,
                  "HPRecovery": 10000
                }
              }
            }
            """));
    var service = new TransformationGraphService(documents);
    return (service, service.Import(document, "fixture.json"));
}

static void Assert(bool condition, string message)
{
    if (!condition)
    {
        throw new InvalidOperationException(message);
    }
}

static void AssertThrows<T>(Action action, string message)
    where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }

    throw new InvalidOperationException(message);
}
