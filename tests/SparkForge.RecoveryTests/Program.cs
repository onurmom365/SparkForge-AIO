using System.Text;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Schemas;
using SparkForge.Core.Settings;
using SparkForge.Infrastructure.Builders;
using SparkForge.Infrastructure.Characters;
using SparkForge.Infrastructure.Diagnostics;
using SparkForge.Infrastructure.Packages;

var tests = new (string Name, Func<Task> Run)[]
{
    ("New document is an empty ZeroSpark shell", TestNewDocument),
    ("JSON duplicate properties are rejected", TestDuplicateProperties),
    ("UTF-16 LE with BOM round-trips", TestUtf16RoundTrip),
    ("Unique entry names are deterministic", TestUniqueEntryNames),
    ("All embedded templates load", TestTemplates),
    ("Transformation templates separate chains from reverts", TestTransformationTemplates),
    ("Customize schema exposes requested animation and move donors", TestCustomizeSchema),
    ("Sparse builders omit blank optional move fields", TestSparseCustomizeOutput),
    ("Quick Build composes sections into one document", TestQuickBuildComposition),
    ("Roster classification separates vanilla DLC and mods", TestRosterClassification),
    ("Simple slot matrix is exactly panels 0-2 and slots 0-3", TestSlotMatrix),
    ("Supported slot zero remains supported", TestSupportedSlot),
    ("Slot four is invalid and receives a supported recommendation", TestInvalidSlotFour),
    ("Recommendations never return an out-of-range slot", TestRecommendationRange),
    ("Imported slot four is excluded from occupancy and preserved", TestImportedSlotFourOccupancy),
    ("Graph import preserves slot four without silent correction", TestGraphImportPreservesSlotFour),
    ("Graph validation labels imported slot four unsupported", TestGraphValidation),
    ("Graph generation preserves untouched imported slot four", TestGraphGenerationPreservesSlotFour),
    ("Draft graph slot collisions block export", TestDraftGraphSlotConflict),
    ("Appending a graph route preserves unrelated imported JSON", TestGraphAppendPreservesUnrelatedJson),
    ("JSON references expose their source filename", TestJsonReferenceFileName),
    ("Exact Unverum JSON replacement requires explicit approval", TestApprovedPackageJsonUpdate),
    ("Semantic JSON comparison ignores object instance identity", TestSemanticComparison),
    ("Tab headers use a theme-owned readable template", TestThemeOwnedTabHeaders),
    ("Inline Run bindings to read-only values are explicitly one-way", TestInlineRunBindings),
    ("Startup smoke mode exits through initialization completion", TestStartupSmokeMode),
    ("Quick Build keeps donor modifiers adjacent and route scrolling isolated", TestQuickBuildInteractionLayout),
    ("Chain Wizard exposes guided branches, indexed files, conflicts, and terminal follow-up", TestChainWizardSurface)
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
    Assert(templates.Templates.Count == 11, "The embedded template catalog does not contain eleven templates.");
    foreach (var descriptor in templates.Templates)
    {
        var result = await templates.CreateDocumentAsync(
            new PackageStarterSource(PackageStarterKind.BuiltInTemplate, descriptor.Id));
        Assert(result.RequiredEntries.Count > 0, $"Template '{descriptor.DisplayName}' did not insert an action entry.");
    }
}

static async Task TestTransformationTemplates()
{
    var documents = new JsonDocumentService();
    var templates = new BuiltInTemplateCatalog(documents);
    var chain = await templates.CreateDocumentAsync(
        new PackageStarterSource(PackageStarterKind.BuiltInTemplate, BuiltInTemplateId.TransformationChain));
    var withRevert = await templates.CreateDocumentAsync(
        new PackageStarterSource(PackageStarterKind.BuiltInTemplate, BuiltInTemplateId.TransformationWithRevert));

    Assert(chain.RequiredEntries.Count == 2, "The chain starter must contain two forward transformation entries.");
    Assert(
        chain.RequiredEntries.All(address => !address.EntryName.Contains("Revert", StringComparison.OrdinalIgnoreCase)),
        "The forward chain starter still contains a revert entry.");
    Assert(
        withRevert.RequiredEntries.Count == 2
        && withRevert.RequiredEntries.Any(address => address.EntryName.Contains("Revert", StringComparison.OrdinalIgnoreCase)),
        "The transformation-plus-revert starter does not contain its explicit reverse route.");
    Assert(
        !withRevert.Document.Root.ToJsonString().Contains("\"0000_00\"", StringComparison.Ordinal),
        "The transformation-plus-revert starter carries a real donor ID instead of a blank placeholder.");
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

static Task TestSparseCustomizeOutput()
{
    var builder = new SchemaActionBuilderService(new JsonDocumentService());
    var preview = builder.Build(
        new ActionBuildRequest(
            "CustomizeCharacter",
            "QuickBuild",
            "CustomizeCharacter(Sparse)",
            new Dictionary<string, JsonNode?>
            {
                ["TargetCharacterID"] = "0000_00",
                ["Blast1"] = "0000_01",
                ["Blast2"] = string.Empty,
                ["Ultimate"] = null
            }));

    Assert(preview.IsValid, "The sparse CustomizeCharacter preview was invalid.");
    var entry = preview.Entries.Single().Value;
    Assert(entry["Blast1"]?.GetValue<string>() == "0000_01", "The selected Blast1 donor was not emitted.");
    Assert(!entry.ContainsKey("Blast2"), "Blank Blast2 was emitted instead of being omitted.");
    Assert(!entry.ContainsKey("Ultimate"), "Null Ultimate was emitted instead of being omitted.");
    return Task.CompletedTask;
}

static Task TestQuickBuildComposition()
{
    static BuilderPreview Section(string entryName, string fieldName, string fieldValue)
    {
        var value = new JsonObject
        {
            ["Action"] = "SetUIData",
            ["TargetCharacterID"] = "0000_00",
            [fieldName] = fieldValue
        };
        var entry = new BuiltActionEntry("Combined", entryName, "SetUIData", value);
        var document = new JsonObject
        {
            ["ZeroSparkVersion"] = 1,
            ["Combined"] = new JsonObject { [entryName] = value.DeepClone() }
        };
        return new BuilderPreview(new[] { entry }, document, document.ToJsonString(), Array.Empty<string>(), Array.Empty<string>());
    }

    var session = new QuickBuildSession();
    session.SetGeneratedPreview(Section("CharacterChange", "IconPath", "first"));
    session.CommitGeneratedPreview("Costume / UI", QuickBuildTask.CostumeUi, "0000_00");
    session.SetGeneratedPreview(Section("CharacterChange", "CharacterSelectAnimation", "0000_01"));
    session.CommitGeneratedPreview("Customize", QuickBuildTask.CustomizeCharacter, "0000_00");

    var combined = session.GeneratedPreview;
    Assert(combined is not null && combined.Entries.Count == 2, "Completed sections were not composed into one preview.");
    Assert(combined!.Document["Combined"] is JsonObject group && group.Count == 2, "The combined JSON does not contain both sections.");
    Assert(
        combined.Entries.Select(entry => entry.EntryName).SequenceEqual(new[] { "CharacterChange", "CharacterChange_2" }),
        "Duplicate entry names were not resolved deterministically while composing sections.");
    return Task.CompletedTask;
}

static async Task TestRosterClassification()
{
    var service = new CharacterCatalogService(new JsonDocumentService());
    var catalog = await service.LoadAsync(new SparkForgeSettings());
    Assert(catalog.Characters.Single(item => item.Id == "0000_00").RosterKind == CharacterRosterKind.Vanilla,
        "A base-game character was not tagged Vanilla.");
    Assert(catalog.Characters.Single(item => item.Id == "3000_00").RosterKind == CharacterRosterKind.Dlc,
        "A known released DLC character was not tagged DLC.");
    Assert(service.CreateManual("3999_99", "Future or mod character").RosterKind == CharacterRosterKind.Mod,
        "An unknown/manual character was not tagged Mod.");

    var onlyDlc = service.Search(
        catalog,
        new CharacterSearchQuery(IncludeVanilla: false, IncludeModded: false, IncludeDlc: true, MaximumResults: 2000));
    Assert(onlyDlc.Count > 0 && onlyDlc.All(item => item.RosterKind == CharacterRosterKind.Dlc),
        "The DLC-only character filter returned another roster type.");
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

static Task TestGraphAppendPreservesUnrelatedJson()
{
    var documents = new JsonDocumentService();
    var source = documents.Load(Encoding.UTF8.GetBytes(
        """
        {
          "ZeroSparkVersion": 1,
          "ExistingGroup": {
            "UnrelatedCustomAction": {
              "PrivateField": "keep-me",
              "Nested": { "Value": 42 }
            }
          },
          "TransformationChain": {
            "SetTransformation(Existing)": {
              "TargetCharacterID": "0000_00",
              "Panel": 0,
              "SlotNumber": 0,
              "SelectAnimationToCopy": 0,
              "ResultingCharacter": "0000_01",
              "ConsumeBlastStock": 1,
              "HPRecovery": 10000
            }
          }
        }
        """));
    var service = new TransformationGraphService(documents);
    var graph = service.Import(source, "ConnectionPack.json");
    service.AddNode(graph, Character("0000_02", "Second result"));
    var appended = service.Connect(graph, "0000_01", "0000_02");
    appended.Panel = 0;
    appended.Slot = 1;
    var preview = service.Generate(graph);

    Assert(
        JsonSemanticComparer.AreEquivalent(
            source.Root["ExistingGroup"],
            preview.Document.Root["ExistingGroup"]),
        "Appending a route changed an unrelated imported group.");
    Assert(
        preview.Document.Root["TransformationChain"] is JsonObject group
        && group.ContainsKey("SetTransformation(Existing)")
        && group.Count == 2,
        "The appended route replaced existing transformation content instead of extending it.");
    return Task.CompletedTask;
}

static Task TestJsonReferenceFileName()
{
    var reference = new JsonReference(
        Path.Combine("mods", "ExampleConnectionPack.json"),
        "Custom",
        "Group",
        "SetTransformation(Example)",
        "0000_00",
        "Target",
        "SetTransformation");
    Assert(reference.FileName == "ExampleConnectionPack.json", "The associated-reference filename was not exposed.");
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

static Task TestInlineRunBindings()
{
    foreach (var file in new[]
             {
                 ReadRepositoryFile("src", "SparkForge.App", "MainWindow.xaml"),
                 ReadRepositoryFile("src", "SparkForge.App", "views", "QuickBuildWorkspace.xaml")
             })
    {
        foreach (var line in file.Split('\n').Where(line => line.Contains("<Run", StringComparison.Ordinal)
                                                            && line.Contains("{Binding", StringComparison.Ordinal)))
        {
            Assert(line.Contains("Mode=OneWay", StringComparison.Ordinal),
                $"Inline read-only binding is missing Mode=OneWay: {line.Trim()}");
        }
    }
    return Task.CompletedTask;
}

static Task TestStartupSmokeMode()
{
    var app = ReadRepositoryFile("src", "SparkForge.App", "SparkForge", "App", "App.cs");
    var window = ReadRepositoryFile("src", "SparkForge.App", "SparkForge", "App", "MainWindow.cs");
    Assert(app.Contains("--startup-smoke", StringComparison.Ordinal)
           && app.Contains("mainWindow.StartupCompleted", StringComparison.Ordinal)
           && app.Contains("Shutdown(0)", StringComparison.Ordinal),
        "The app does not expose a deterministic successful startup-smoke exit.");
    Assert(app.Contains("Shutdown(1)", StringComparison.Ordinal)
           && app.Contains("Shutdown(2)", StringComparison.Ordinal),
        "Startup-smoke failures do not return a non-zero exit code.");
    Assert(window.Contains("StartupCompleted?.Invoke", StringComparison.Ordinal),
        "The main window does not signal completion after initialization.");
    return Task.CompletedTask;
}

static Task TestQuickBuildInteractionLayout()
{
    var workspace = ReadRepositoryFile("src", "SparkForge.App", "views", "QuickBuildWorkspace.xaml");
    Assert(workspace.Contains("What would you like to build?", StringComparison.Ordinal),
        "Quick Build does not present the compact task launcher.");
    Assert(!workspace.Contains("Width=\"240\"", StringComparison.Ordinal),
        "Quick Build still contains the old fixed-width navigation rail.");
    Assert(workspace.Contains("Customize more?", StringComparison.Ordinal)
           && workspace.Contains("Done — review &amp; export", StringComparison.Ordinal),
        "Quick Build does not offer one-session follow-on customization.");
    foreach (var fusionStep in new[] { "Next: fusion result", "Next: fusion options", "Create fusion section" })
    {
        Assert(workspace.Contains(fusionStep, StringComparison.Ordinal), $"The Fusion wizard is missing '{fusionStep}'.");
    }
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

static Task TestChainWizardSurface()
{
    var workspace = ReadRepositoryFile("src", "SparkForge.App", "views", "QuickBuildWorkspace.xaml");
    foreach (var required in new[]
             {
                 "Transformation Chain Wizard",
                 "Does this chain branch?",
                 "Straight line",
                 "Branching paths",
                 "Matching files found in configured JSON folders",
                 "Conflict checks include this draft and indexed JSON files",
                 "Ending character to customize next",
                 "AdvancedGraphButtonLabel"
             })
    {
        Assert(workspace.Contains(required, StringComparison.Ordinal), $"The Chain Wizard is missing '{required}'.");
    }
    Assert(
        workspace.Contains("Visibility=\"{Binding ShowAdvancedGraph", StringComparison.Ordinal)
        && workspace.Contains("Visibility=\"{Binding ShowWizardMap", StringComparison.Ordinal),
        "The free-form graph is not separated from the default guided chain surface.");

    var mainWindow = ReadRepositoryFile("src", "SparkForge.App", "MainWindow.xaml");
    Assert(mainWindow.Contains("Header=\"File\"", StringComparison.Ordinal)
           && mainWindow.Contains("Open selected transformation in Chain Wizard", StringComparison.Ordinal),
        "Associated JSON references do not expose filenames and direct Chain Wizard loading.");
    Assert(mainWindow.Contains("CharacterSortChoices", StringComparison.Ordinal),
        "The character catalog does not expose its requested sort choices.");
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
