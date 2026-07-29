using System.Text;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Projects;
using SparkForge.Core.ReferenceData;
using SparkForge.Core.Schemas;
using SparkForge.Core.Settings;
using SparkForge.Infrastructure.Builders;
using SparkForge.Infrastructure.Characters;
using SparkForge.Infrastructure.Diagnostics;
using SparkForge.Infrastructure.Packages;
using SparkForge.Infrastructure.Persistence;
using SparkForge.Infrastructure.Settings;

if (args.Length == 3 && args[0].Equals("--scan-json-roots", StringComparison.Ordinal))
{
    return await ScanJsonRootsAsync(args[1], args[2]);
}
if (args.Length == 8 && args[0].Equals("--scan-catalog", StringComparison.Ordinal))
{
    return await ScanCatalogAsync(args[1], args[2], args[3], args[4], args[5], args[6], args[7]);
}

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
    ("Clone builder preserves a complete baseline while applying selected donor overrides", TestSelectiveCloneOutput),
    ("Loaded JSON detection distinguishes clones, transformations, fusions, and mixed recipes", TestExistingJsonRecipeDetection),
    ("Imported clone editing preserves entry names and unknown fields", TestImportedClonePreservation),
    ("Quick Build composes sections into one document", TestQuickBuildComposition),
    ("Roster classification separates vanilla DLC and mods", TestRosterClassification),
    ("Aura and accessory reference catalogs are complete and guarded", TestReferenceCatalogs),
    ("CSS catalog entries keep names, visibility, and portraits while JSON-only noise stays out", TestCssCatalogPriority),
    ("Legacy catalog visibility migrates to CSS-hidden off", TestCatalogVisibilityMigration),
    ("Portrait matching does not confuse embedded vanilla IDs with mod IDs", TestPortraitExactIdMatching),
    ("Simple slot matrix is exactly panels 0-2 and slots 0-3", TestSlotMatrix),
    ("Supported slot zero remains supported", TestSupportedSlot),
    ("Slot occupancy is scoped to the exact source character ID", TestSourceScopedSlotOccupancy),
    ("Occupied slots recommend the next clockwise choice", TestClockwiseSlotRecommendation),
    ("Editing an imported route ignores its exact Direct/Unverum mirror", TestImportedMirrorFiltering),
    ("Slot four is invalid and receives a supported recommendation", TestInvalidSlotFour),
    ("Recommendations never return an out-of-range slot", TestRecommendationRange),
    ("Imported slot four is excluded from occupancy and preserved", TestImportedSlotFourOccupancy),
    ("Graph import preserves slot four without silent correction", TestGraphImportPreservesSlotFour),
    ("Graph validation labels imported slot four unsupported", TestGraphValidation),
    ("Graph generation preserves untouched imported slot four", TestGraphGenerationPreservesSlotFour),
    ("Draft graph slot collisions block export", TestDraftGraphSlotConflict),
    ("Appending a graph route preserves unrelated imported JSON", TestGraphAppendPreservesUnrelatedJson),
    ("JSON references expose their source filename", TestJsonReferenceFileName),
    ("JSON indexing ignores unrelated non-ZeroSpark data files", TestIndexIgnoresUnrelatedJson),
    ("Diagnostics collapse expected mirrors and coordinate groups", TestDiagnosticAggregation),
    ("Conflict repair previews and restores exactly one backed-up file", TestConflictRepair),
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

static async Task<int> ScanJsonRootsAsync(string directRoot, string unverumRoot)
{
    var documents = new JsonDocumentService();
    var index = await new JsonReferenceIndexService(documents).ScanAsync(new[]
    {
        new JsonScanRoot(directRoot, "Direct"),
        new JsonScanRoot(unverumRoot, "Unverum")
    });
    var diagnostics = new ProjectDiagnosticsService();
    var conflicts = diagnostics.FindConflicts(index);
    var duplicates = diagnostics.FindDuplicates(index);
    Console.WriteLine($"FILES {index.FilesParsed}/{index.FilesDiscovered} WARNINGS {index.Warnings.Count} ENTRIES {index.Entries.Count} TRANSFORMS {index.Transformations.Count}");
    Console.WriteLine($"CONFLICT_COORDINATES {conflicts.Count} CONFIRMED {conflicts.Count(item => item.Severity == FindingSeverity.Error)} POTENTIAL {conflicts.Count(item => item.Severity == FindingSeverity.Warning)}");
    Console.WriteLine($"NON_MIRROR_DUPLICATE_GROUPS {duplicates.Count} SAME_FILE {duplicates.Count(item => item.IsExactSameFileDuplicate)} CROSS_FILE {duplicates.Count(item => !item.IsExactSameFileDuplicate)}");
    Console.WriteLine("TOP_CONFLICTS");
    foreach (var conflict in conflicts.Take(12))
    {
        Console.WriteLine(conflict.Message);
    }
    Console.WriteLine("TOP_DUPLICATES");
    foreach (var duplicate in duplicates.Take(12))
    {
        Console.WriteLine($"{duplicate.Confidence}: {duplicate.Reason} Files: {duplicate.FileSummary}");
    }
    Console.WriteLine("WARNINGS");
    foreach (var warning in index.Warnings.Take(12))
    {
        Console.WriteLine(warning);
    }
    return 0;
}

static async Task<int> ScanCatalogAsync(
    string cssConfig,
    string cssHidden,
    string cssChrono,
    string cssImages,
    string zeroSparkPngs,
    string directRenderer,
    string unverumRenderer)
{
    var settings = new SparkForgeSettings
    {
        CssConfigPath = cssConfig,
        CssHiddenPath = cssHidden,
        CssChronoPath = cssChrono,
        CssImagesFolder = cssImages,
        ZeroSparkPngsFolder = zeroSparkPngs,
        DirectCharacterRendererIconsFolder = directRenderer,
        UnverumCharacterRendererIconsFolder = unverumRenderer
    };
    var service = new CharacterCatalogService(new JsonDocumentService());
    var catalog = await service.LoadAsync(settings);
    var visible = service.Search(catalog, new CharacterSearchQuery(
        IncludeVanilla: true,
        IncludeDlc: true,
        IncludeModded: true,
        IncludeHidden: false,
        IncludeChrono: true,
        MaximumResults: 2000));
    var cssMods = catalog.Characters
        .Where(item => item.RosterKind == CharacterRosterKind.Mod
                       && (item.Sources ?? new[] { item.Source }).Any(source =>
                           source is CharacterSource.CssConfig or CharacterSource.CssHidden or CharacterSource.CssChrono))
        .ToArray();
    var bowser = catalog.Characters.FirstOrDefault(item =>
        item.Id.Equals("S_0555_00_Bowser_Mastaklo", StringComparison.OrdinalIgnoreCase));
    PortraitResolution? bowserPortrait = bowser is null
        ? null
        : await new CharacterPortraitService().ResolveAsync(bowser, settings);
    int unnamedCss = cssMods.Count(item => item.Name == "Unnamed CSS character");
    int jsonOnlyRows = catalog.Characters.Count(item => item.Source == CharacterSource.JsonMod);
    string knownModName = bowser?.Name ?? "missing";
    string knownModPortrait = bowserPortrait?.Selected is null ? "missing" : "resolved";
    Console.WriteLine($"CATALOG_TOTAL {catalog.Characters.Count} VISIBLE {visible.Count}");
    Console.WriteLine($"CSS_MODS {cssMods.Length} CSS_MODS_VISIBLE {visible.Count(item => item.RosterKind == CharacterRosterKind.Mod)}");
    Console.WriteLine($"HIDDEN {catalog.Characters.Count(item => item.IsHidden)} CHRONO {catalog.Characters.Count(item => item.IsChrono)}");
    Console.WriteLine($"UNNAMED_CSS {unnamedCss} JSON_ONLY_ROWS {jsonOnlyRows}");
    Console.WriteLine($"KNOWN_MOD_NAME {knownModName} KNOWN_MOD_PORTRAIT {knownModPortrait}");
    Console.WriteLine($"WARNINGS {catalog.Warnings.Count}");
    foreach (var warning in catalog.Warnings)
    {
        Console.WriteLine(warning);
    }
    return 0;
}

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

static Task TestSelectiveCloneOutput()
{
    var builder = new SchemaActionBuilderService(new JsonDocumentService());
    const string baseId = "0001_42";
    const string cloneId = "C_0001_421";
    var complete = builder.BuildCompleteClone(new CompleteCloneRequest(
        "Clone",
        cloneId,
        baseId,
        "Clone",
        string.Empty,
        5,
        UseOfficialAssetDefaults: true));
    Assert(complete.IsValid, "The complete clone preview was invalid.");
    Assert(complete.Entries.Count == 5,
        "A complete official-character clone did not emit identity, customization, costume, UI, and audio entries.");

    var create = complete.Entries.Single(item => item.ActionName == "CreateCharacter").Value;
    Assert(create["UseShortNameForCopy"]?.GetValue<bool>() == false,
        "The known-good explicit UseShortNameForCopy=false field was omitted.");
    Assert(create["FormName"]?.GetValue<string>() == string.Empty,
        "The known-good explicit blank FormName field was omitted.");
    Assert(create["SamePerson"]?.GetValue<string>() == cloneId,
        "SamePerson does not identify the newly created clone.");

    var completeCustomize = complete.Entries.Single(item => item.ActionName == "CustomizeCharacter").Value;
    string[] requiredDonorFields =
    {
        "AuraFX", "IntroAnimation", "ChargeAnimation", "IdleMovement", "KaiokenAura",
        "NumericStats", "SquareCombo", "KiBlastAnimation", "HoldSquareAttack",
        "FollowUpAttack", "Throw", "Skill1", "Skill2", "Blast1", "Blast2",
        "Ultimate", "WinAnimation"
    };
    Assert(requiredDonorFields.All(field => completeCustomize[field]?.GetValue<string>() == baseId),
        "A complete clone did not retain the base character for every known-good donor-backed field.");
    Assert(completeCustomize["BattleAlwaysAuraKey"]?.GetValue<string>() == string.Empty
           && completeCustomize["AlwaysAuraKey"]?.GetValue<string>() == string.Empty,
        "Known-good explicit blank always-aura fields were omitted.");
    Assert(completeCustomize["GetBlast2ForBlast1"]?.GetValue<bool>() == false
           && completeCustomize["GetUltimateForBlast1"]?.GetValue<bool>() == false
           && completeCustomize["GetBlast1ForBlast2"]?.GetValue<bool>() == false
           && completeCustomize["GetUltimateForBlast2"]?.GetValue<bool>() == false,
        "Known-good explicit false move-routing fields were omitted.");

    var costume = complete.Entries.Single(item => item.ActionName == "SetCostume").Value;
    Assert(costume["SortID"]?.GetValue<int>() == 0
           && costume["OutfitDescription"]?.GetValue<string>() == "null"
           && costume["IconPath"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/ItemThumb/Texture_Preference_Costume/T_UI_Costume_0001_42_000"
           && costume["BPCHRPath"]?.GetValue<string>() ==
              "/Game/SS/Characters/0001/1p/BPCHR_0001_42_00",
        "Official costume defaults were not generated from the base character ID.");

    var ui = complete.Entries.Single(item => item.ActionName == "SetUIData").Value;
    Assert(ui["FaceChip1P"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/FaceChip/P1/T_UI_FaceP1_0001_42_00"
           && ui["FaceChipCharacterSelect1P"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/CharacterThumb/P1/T_UI_ChThumbP1_0001_42_00"
           && ui["FaceChip2P"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/FaceChip/P2/T_UI_FaceP2_0001_42_00"
           && ui["FaceChipCharacterSelect2P"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/CharacterThumb/P2/T_UI_ChThumbP2_0001_42_00"
           && ui["FaceChipTransformation"]?.GetValue<string>() ==
              "/Game/SS/UI/Common/CommonResource/CharacterFormIcon/T_UI_ChFormIcon_0001_42",
        "Official UI defaults were missing or a face chip was incorrectly reused as a CSS portrait.");

    var audio = complete.Entries.Single(item => item.ActionName == "SetAudioFiles").Value;
    Assert(audio["English"]?.GetValue<string>() ==
              "/Game/SS/Sounds/Battle_VOICE/US/BTLCV_0001_42_US"
           && audio["Japanese"]?.GetValue<string>() ==
              "/Game/SS/Sounds/Battle_VOICE/JP/BTLCV_0001_42_JP"
           && audio["SFX"]?.GetValue<string>() ==
              "/Game/SS/Sounds/Battle_SE/BTLSE_0001_42",
        "Official audio defaults were not generated from the base character ID.");

    var selected = builder.BuildCompleteClone(new CompleteCloneRequest(
        "Clone",
        cloneId,
        baseId,
        "Clone",
        string.Empty,
        5,
        CloneWholeCharacter: false,
        CustomizeFields: new Dictionary<string, JsonNode?>
        {
            ["Blast2"] = "0440_00",
            ["IntroAnimation"] = "0780_00",
            ["WinAnimation"] = "0440_00",
            ["GetBlast1ForBlast2"] = true
        },
        UseOfficialAssetDefaults: true,
        CharacterSelectAnimation: "0800_00"));
    var selectedCustomizeEntries = selected.Entries.Where(item => item.ActionName == "CustomizeCharacter").ToArray();
    Assert(selectedCustomizeEntries.Length == 1,
        "Customized clone composition was split into redundant CustomizeCharacter entries.");
    var selectedCustomize = selectedCustomizeEntries[0].Value;
    Assert(selectedCustomize["TargetCharacterID"]?.GetValue<string>() == cloneId
           && selectedCustomize["Blast1"]?.GetValue<string>() == baseId
           && selectedCustomize["Blast2"]?.GetValue<string>() == "0440_00"
           && selectedCustomize["IntroAnimation"]?.GetValue<string>() == "0780_00"
           && selectedCustomize["WinAnimation"]?.GetValue<string>() == "0440_00"
           && selectedCustomize["GetBlast1ForBlast2"]?.GetValue<bool>() == true
           && selectedCustomize["GetUltimateForBlast2"]?.GetValue<bool>() == false,
        "Selected donor changes did not override a complete, explicit base-character clone recipe.");
    Assert(requiredDonorFields.All(selectedCustomize.ContainsKey),
        "Choosing clone customizations removed required unaltered donor fields.");
    Assert(selected.Entries.Any(item => item.ActionName == "SetAudioFiles"),
        "The complete customized clone lost its required official audio entry.");
    var selectedUi = selected.Entries.Single(item => item.ActionName == "SetUIData").Value;
    Assert(selectedUi["CharacterSelectAnimation"]?.GetValue<string>() == "0800_00",
        "A clone character-select animation override was not written to SetUIData.");

    var modClone = builder.BuildCompleteClone(new CompleteCloneRequest(
        "ModClone",
        "S_NEW_MOD",
        "S_BASE_MOD",
        "Mod Clone",
        string.Empty,
        5,
        IconPath: "/Game/Mods/UI/CostumeIcon",
        BlueprintPath: "/Game/Mods/Characters/BPCHR_Mod",
        FaceChip1P: "/Game/Mods/UI/FaceP1",
        FaceChip2P: "/Game/Mods/UI/FaceP2",
        TransformationIcon: "/Game/Mods/UI/FormIcon",
        EnglishAudio: "/Game/Mods/Audio/VoiceUS",
        JapaneseAudio: "/Game/Mods/Audio/VoiceJP",
        SoundEffects: "/Game/Mods/Audio/SFX",
        UseOfficialAssetDefaults: false,
        FaceChipCharacterSelect1P: "/Game/Mods/UI/SelectP1",
        FaceChipCharacterSelect2P: "/Game/Mods/UI/SelectP2"));
    Assert(modClone.IsValid, "A mod clone with complete manual asset paths was invalid.");
    var modUi = modClone.Entries.Single(item => item.ActionName == "SetUIData").Value;
    Assert(modUi["FaceChip1P"]?.GetValue<string>() == "/Game/Mods/UI/FaceP1"
           && modUi["FaceChipCharacterSelect1P"]?.GetValue<string>() == "/Game/Mods/UI/SelectP1"
           && modUi["FaceChip2P"]?.GetValue<string>() == "/Game/Mods/UI/FaceP2"
           && modUi["FaceChipCharacterSelect2P"]?.GetValue<string>() == "/Game/Mods/UI/SelectP2",
        "Manual mod image paths were not kept distinct.");
    var modAudio = modClone.Entries.Single(item => item.ActionName == "SetAudioFiles").Value;
    Assert(modAudio["English"]?.GetValue<string>() == "/Game/Mods/Audio/VoiceUS"
           && modAudio["Japanese"]?.GetValue<string>() == "/Game/Mods/Audio/VoiceJP"
           && modAudio["SFX"]?.GetValue<string>() == "/Game/Mods/Audio/SFX",
        "Manual mod audio paths were not preserved.");
    return Task.CompletedTask;
}

static Task TestExistingJsonRecipeDetection()
{
    var documents = new JsonDocumentService();
    SparkForgeJsonDocument clone = documents.Load(Encoding.UTF8.GetBytes(
        """
        {
          "ZeroSparkVersion": 1,
          "Clone": {
            "CreateCharacter(Test)": {
              "NewCharacterID": "S_TEST",
              "BaseCharacterID": "0021_20"
            },
            "CustomizeCharacter(Test)": {
              "TargetCharacterID": "S_TEST"
            }
          }
        }
        """));
    ExistingJsonRecipeDetection cloneDetection = ExistingJsonRecipeDetector.Detect(clone);
    Assert(cloneDetection.Kind == ExistingJsonRecipeKind.Clone
           && cloneDetection.CreateCharacterCount == 1,
        "A single CreateCharacter recipe was not detected as a clone.");

    SparkForgeJsonDocument fusion = documents.Load(Encoding.UTF8.GetBytes(
        """
        {
          "ZeroSparkVersion": 1,
          "Fusion": {
            "SetTransformation(Participant1)": {
              "TargetCharacterID": "0300_00",
              "SupportCharacter": "0310_00",
              "ResultingCharacter": "0320_00"
            },
            "SetTransformation(Participant2)": {
              "TargetCharacterID": "0310_00",
              "SupportCharacter": "0300_00",
              "ResultingCharacter": "0320_00"
            }
          }
        }
        """));
    ExistingJsonRecipeDetection fusionDetection = ExistingJsonRecipeDetector.Detect(fusion);
    Assert(fusionDetection.Kind == ExistingJsonRecipeKind.Fusion
           && fusionDetection.FusionRouteCount == 2,
        "Reciprocal support-character routes were not detected as a fusion.");

    SparkForgeJsonDocument mixed = documents.Load(Encoding.UTF8.GetBytes(
        """
        {
          "ZeroSparkVersion": 1,
          "Mixed": {
            "CreateCharacter(Clone)": {
              "NewCharacterID": "S_TEST",
              "BaseCharacterID": "0021_20"
            },
            "SetTransformation(Route)": {
              "TargetCharacterID": "0021_20",
              "ResultingCharacter": "S_TEST"
            }
          }
        }
        """));
    ExistingJsonRecipeDetection mixedDetection = ExistingJsonRecipeDetector.Detect(mixed);
    Assert(mixedDetection.Kind == ExistingJsonRecipeKind.Mixed
           && mixedDetection.HasCloneRecipe
           && mixedDetection.HasConnectionRecipe
           && mixedDetection.IsAmbiguous,
        "A file containing clone and connection recipes was not presented as mixed.");
    return Task.CompletedTask;
}

static Task TestImportedClonePreservation()
{
    var builder = new SchemaActionBuilderService(new JsonDocumentService());
    var sourceEntries = new CompleteCloneSourceEntries(
        new CompleteCloneSourceEntry(
            "CreateCharacter(ExistingClone)",
            new JsonObject
            {
                ["NewCharacterID"] = "S_EXISTING",
                ["BaseCharacterID"] = "0021_20",
                ["UnknownCreateFlag"] = "preserve-me"
            }),
        new CompleteCloneSourceEntry(
            "CustomizeCharacter(ExistingClone)",
            new JsonObject
            {
                ["TargetCharacterID"] = "S_EXISTING",
                ["Blast1"] = "0021_20",
                ["UnknownCustomizeField"] = 42
            }),
        new CompleteCloneSourceEntry(
            "SetCostume(ExistingClone)",
            new JsonObject
            {
                ["TargetCharacterID"] = "S_EXISTING",
                ["UnknownCostumeField"] = true
            }),
        new CompleteCloneSourceEntry(
            "SetUIData(ExistingClone)",
            new JsonObject
            {
                ["TargetCharacterID"] = "S_EXISTING",
                ["UnknownUiField"] = "keep"
            }),
        new CompleteCloneSourceEntry(
            "SetAudioFiles(ExistingClone)",
            new JsonObject
            {
                ["TargetCharacterID"] = "S_EXISTING",
                ["UnknownAudioField"] = "keep"
            }));
    BuilderPreview preview = builder.BuildCompleteClone(new CompleteCloneRequest(
        "Clone",
        "S_EXISTING",
        "0021_20",
        "Edited Clone",
        string.Empty,
        7,
        CloneWholeCharacter: false,
        CustomizeFields: new Dictionary<string, JsonNode?>
        {
            ["Blast2"] = "0440_00"
        },
        UseOfficialAssetDefaults: true,
        SourceEntries: sourceEntries));

    Assert(preview.IsValid, "The imported clone preview was invalid.");
    BuiltActionEntry create = preview.Entries.Single(item => item.ActionName == "CreateCharacter");
    BuiltActionEntry customize = preview.Entries.Single(item => item.ActionName == "CustomizeCharacter");
    Assert(create.EntryName == "CreateCharacter(ExistingClone)"
           && customize.EntryName == "CustomizeCharacter(ExistingClone)",
        "Imported clone entry names were replaced instead of updated in place.");
    Assert(create.Value["UnknownCreateFlag"]?.GetValue<string>() == "preserve-me"
           && customize.Value["UnknownCustomizeField"]?.GetValue<int>() == 42,
        "Unknown imported clone fields were lost.");
    Assert(create.Value["Name"]?.GetValue<string>() == "Edited Clone"
           && create.Value["DP"]?.GetValue<int>() == 7
           && customize.Value["Blast2"]?.GetValue<string>() == "0440_00",
        "Guided clone edits did not override the intended known fields.");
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

static Task TestReferenceCatalogs()
{
    Assert(KnownAuraKeys.All.Count == 31, "The complete aura reference must contain exactly 31 keys.");
    Assert(KnownAuraKeys.All.Select(item => item.Value).Distinct(StringComparer.Ordinal).Count() == 31,
        "The aura reference contains duplicate exact keys.");
    Assert(KnownAuraKeys.All.All(item => !string.IsNullOrWhiteSpace(item.Description)),
        "Every known aura key must have a user-facing effect description.");
    Assert(KnownAuraKeys.All.Any(item => item.Value == "ギャリック用チャージオーラ"
                                        && item.Label.Contains("Galick Gun", StringComparison.Ordinal)),
        "The Galick Gun aura did not receive a corrected, searchable English label.");
    Assert(KnownAuraKeys.All.Any(item => item.Value == "汎用オーラレベル３(Waist_Aurアタッチ）"
                                        && item.Description.Contains("no visual description", StringComparison.OrdinalIgnoreCase)),
        "An undocumented attachment variant was presented without an uncertainty description.");
    Assert(!KnownAuraKeys.All.Any(item => item.Value == "汎用オーラレベル５"),
        "The unsupported general-purpose aura level 5 remains in the built-in catalog.");

    Assert(KnownAccessories.All.Count == 8, "The accessory reference must contain exactly eight IDs.");
    Assert(KnownAccessories.All.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() == 8,
        "The accessory reference contains duplicate IDs.");
    Assert(KnownAccessories.All.Count(item => item.IsDevelopmentOnly) == 3,
        "Development-only accessories are not clearly classified.");

    var accessory = ZeroSparkActionSchemas.FindByJsonName("SetAccesory");
    Assert(accessory is not null
           && accessory.Fields.Single(item => item.JsonName == "ItemID").HelpText.Contains("Resources", StringComparison.Ordinal)
           && accessory.Fields.Single(item => item.JsonName == "AccesoryCall").ExperimentalOrDependencyNotes?.Contains("does not prove", StringComparison.Ordinal) == true,
        "Accessory IDs are exposed without the required unverified-field-mapping warning.");
    return Task.CompletedTask;
}

static async Task TestCssCatalogPriority()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    var images = Path.Combine(root, "images");
    Directory.CreateDirectory(root);
    Directory.CreateDirectory(images);
    try
    {
        var cssConfig = Path.Combine(root, "config.json");
        var cssHidden = Path.Combine(root, "config_hidden.json");
        await File.WriteAllTextAsync(
            cssConfig,
            """
            {
              "Slot Info 1": {
                "characterId": "S_0555_00_Bowser_Mastaklo",
                "sortId": 1014,
                "name": "Bowser Made by Mastaklo"
              }
            }
            """);
        await File.WriteAllTextAsync(
            cssHidden,
            """
            {
              "Slot Info 2": {
                "characterId": "S_9999_00_Hidden",
                "sortId": 1015,
                "name": "Intentionally Hidden Mod"
              }
            }
            """);
        await File.WriteAllTextAsync(
            Path.Combine(root, "CombineDuplicatedAndAdapted.json"),
            """
            {
              "ZeroSparkVersion": 1,
              "Combined": {
                "SetTransformation(Noise)": {
                  "TargetCharacterID": "A0534_56_13",
                  "ResultingCharacter": "9991_00",
                  "Panel": 0,
                  "SlotNumber": 0
                }
              }
            }
            """);
        var portraitPath = Path.Combine(images, "S_0555_00_Bowser_Mastaklo.png");
        await File.WriteAllBytesAsync(portraitPath, Array.Empty<byte>());

        var service = new CharacterCatalogService(new JsonDocumentService());
        var settings = new SparkForgeSettings
        {
            CssConfigPath = cssConfig,
            CssHiddenPath = cssHidden,
            CssImagesFolder = images,
            ZeroSparkJsonFolder = root,
            PreviewSourcePriority = new[] { PreviewSource.CssOrganizer }
        };
        var catalog = await service.LoadAsync(settings);
        var mod = catalog.Characters.Single(item => item.Id == "S_0555_00_Bowser_Mastaklo");
        Assert(mod.Name == "Bowser Made by Mastaklo", "The camel-case CSS name was not preserved.");
        Assert(mod.SortOrder == 1014, "The camel-case CSS sortId was not read.");
        Assert(!mod.IsHidden, "A normal CSS mod was incorrectly classified as hidden.");
        Assert(mod.RosterKind == CharacterRosterKind.Mod && mod.Source == CharacterSource.CssConfig,
            "A normal CSS mod lost its catalog identity.");
        Assert(
            service.Search(catalog, new CharacterSearchQuery(IncludeHidden: false, MaximumResults: 2000))
                .Any(item => item.Id == mod.Id),
            "A normal CSS mod disappeared when hidden characters were disabled.");
        Assert(
            !service.Search(catalog, new CharacterSearchQuery(IncludeHidden: false, MaximumResults: 2000))
                .Any(item => item.Id == "S_9999_00_Hidden"),
            "The CSS hidden catalog was visible by default.");
        Assert(!catalog.Characters.Any(item => item.Id is "A0534_56_13" or "9991_00"),
            "JSON-only utility IDs polluted the character roster.");
        var portrait = await new CharacterPortraitService().ResolveAsync(mod, settings);
        Assert(portrait.Selected?.Path == portraitPath, "The CSS mod's exact portrait was not resolved.");
        Assert(!new SparkForgeSettings().ShowHiddenCharacters, "Hidden characters are not disabled by default.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

static async Task TestCatalogVisibilityMigration()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var settingsPath = Path.Combine(root, "settings.json");
        await File.WriteAllTextAsync(
            settingsPath,
            """
            {
              "Version": 1,
              "ShowHiddenCharacters": true
            }
            """);
        var location = new SettingsLocation(
            root,
            settingsPath,
            Path.Combine(root, "Cache"),
            Path.Combine(root, "Workspace"),
            Path.Combine(root, "Logs"),
            PortableMode: false);
        using var store = new JsonSettingsStore(location);
        var settings = await store.LoadAsync();
        Assert(settings.Version == 2, "The settings schema was not migrated.");
        Assert(!settings.ShowHiddenCharacters,
            "The old combined hidden/unidentified toggle leaked into the new CSS-hidden preference.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

static async Task TestPortraitExactIdMatching()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    var zeroSpark = Path.Combine(root, "ZeroSpark");
    var css = Path.Combine(root, "Css");
    Directory.CreateDirectory(zeroSpark);
    Directory.CreateDirectory(css);
    try
    {
        var modPortrait = Path.Combine(zeroSpark, "CSSIconP1_S_0000_11_LENON_25_2911.png");
        var vanillaPortrait = Path.Combine(css, "0000_11.png");
        await File.WriteAllBytesAsync(modPortrait, Array.Empty<byte>());
        await File.WriteAllBytesAsync(vanillaPortrait, Array.Empty<byte>());
        var settings = new SparkForgeSettings
        {
            ZeroSparkPngsFolder = zeroSpark,
            CssImagesFolder = css,
            PreviewSourcePriority = new[] { PreviewSource.ZeroSparkPng, PreviewSource.CssOrganizer },
            SelectedPngIconType = PngIconType.Any
        };
        var service = new CharacterPortraitService();
        var vanilla = await service.ResolveAsync(Character("0000_11", "Goku (Z - Mid) Super Saiyan"), settings);
        var mod = await service.ResolveAsync(Character("S_0000_11_LENON_25_2911", "Modded Goku"), settings);

        Assert(vanilla.Selected?.Path == Path.GetFullPath(vanillaPortrait),
            "A mod portrait containing the vanilla ID outranked the exact vanilla portrait.");
        Assert(mod.Selected?.Path == Path.GetFullPath(modPortrait),
            "The exact mod ID no longer resolves through a supported icon prefix.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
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

static Task TestSourceScopedSlotOccupancy()
{
    var gamma1 = new TransformationReference(
        "Gamma 3.json",
        "Direct",
        "Gamma 3",
        "SetTransformation(Gamma 1)",
        "3020_00",
        "S_3030_00_23",
        "3030_00",
        2,
        0,
        false);
    var snapshot = Snapshot(gamma1);
    var result = new SlotRecommendationService().Recommend(
        snapshot,
        new SlotRecommendationRequest("3030_00", "3020_00", "S_3030_00_23", 2, 0));

    Assert(!result.RequestedIsOccupied,
        "Gamma 1 occupancy was incorrectly applied to Gamma 2 merely because Panel and Slot matched.");
    Assert(result.Recommended == new SlotCoordinate(2, 0),
        "A different source character did not retain its valid matching coordinate.");
    var differentPartner = new SlotRecommendationService().Recommend(
        snapshot,
        new SlotRecommendationRequest("3020_00", "9999_00", "S_OTHER", 2, 0));
    Assert(!differentPartner.RequestedIsOccupied,
        "A fusion route with a different support/partner ID was treated as the same activation context.");
    var samePartner = new SlotRecommendationService().Recommend(
        snapshot,
        new SlotRecommendationRequest("3020_00", "3030_00", "S_3030_00_23", 2, 0));
    Assert(samePartner.RequestedIsOccupied,
        "A route with the same source and support/partner IDs was not detected.");
    return Task.CompletedTask;
}

static Task TestClockwiseSlotRecommendation()
{
    var slot0 = Reference(slot: 0);
    var slot1 = Reference(slot: 1) with { EntryName = "SetTransformation(Slot1)" };
    var service = new SlotRecommendationService();
    var afterZero = service.Recommend(Snapshot(slot0), Request(slot: 0));
    Assert(afterZero.Recommended == new SlotCoordinate(0, 1),
        "Slot 0 did not advance clockwise to Slot 1.");
    var afterOne = service.Recommend(Snapshot(slot0, slot1), Request(slot: 1));
    Assert(afterOne.Recommended == new SlotCoordinate(0, 2),
        "Slot 1 did not advance clockwise to Slot 2.");
    return Task.CompletedTask;
}

static Task TestSupportedSlot()
{
    var result = new SlotRecommendationService().Recommend(null, Request(slot: 0));
    Assert(!result.RequestedIsUnsupported, "Slot 0 was marked unsupported.");
    Assert(result.Recommended == new SlotCoordinate(0, 0), "Slot 0 was not retained when no conflict was known.");
    return Task.CompletedTask;
}

static Task TestImportedMirrorFiltering()
{
    var directPath = Path.Combine("Direct", "Gamma 3.json");
    var unverumPath = Path.Combine("Unverum", "Gamma 3.json");
    var competingPath = Path.Combine("Direct", "Other", "Gamma 3.json");
    var value = new JsonObject
    {
        ["TargetCharacterID"] = "3020_00",
        ["SupportCharacter"] = "3030_00",
        ["Panel"] = 2,
        ["SlotNumber"] = 0,
        ["ResultingCharacter"] = "S_3030_00_23"
    };
    const string group = "Gamma 3";
    const string entryName = "SetTransformation(Gamma 3)";
    TransformationReference Route(string path, string bucket) => new(
        path,
        bucket,
        group,
        entryName,
        "3020_00",
        "S_3030_00_23",
        "3030_00",
        2,
        0,
        false);
    IndexedJsonEntry Entry(string path, string bucket) => new(
        path,
        bucket,
        group,
        entryName,
        "SetTransformation",
        (JsonObject)value.DeepClone());
    var snapshot = new JsonReferenceIndexSnapshot(
        new[] { Entry(directPath, "Direct"), Entry(unverumPath, "Unverum"), Entry(competingPath, "Direct") },
        Array.Empty<JsonReference>(),
        new[] { Route(directPath, "Direct"), Route(unverumPath, "Unverum"), Route(competingPath, "Direct") },
        Array.Empty<string>(),
        3,
        3,
        DateTimeOffset.UtcNow,
        false);
    var edge = new TransformationGraphEdge
    {
        SourceNodeId = "3020_00",
        ResultNodeId = "S_3030_00_23",
        SupportCharacterId = "3030_00",
        OriginalPath = directPath,
        OriginalGroupName = group,
        OriginalEntryName = entryName,
        OriginalValue = (JsonObject)value.DeepClone()
    };

    var filtered = JsonReferenceIndexFilters.ExcludingImportedRouteAndExactMirrors(snapshot, edge);
    Assert(filtered.Transformations.Count == 1 && filtered.Transformations[0].Path == competingPath,
        "The imported route filter did not remove exactly the edited route and its cross-source mirror, or hid a same-source competitor.");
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

static async Task TestIndexIgnoresUnrelatedJson()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        await File.WriteAllTextAsync(
            Path.Combine(root, "Connection.json"),
            """{"ZeroSparkVersion":1,"Connection":{"SetTransformation(Test)":{"TargetCharacterID":"0000_00","Panel":0,"SlotNumber":0,"ResultingCharacter":"0000_01"}}}""");
        await File.WriteAllTextAsync(
            Path.Combine(root, "ColorPreset.json"),
            """{"presetName":"Color","meshes":{"cloth":{"color":"red"}}}""");
        await File.WriteAllTextAsync(Path.Combine(root, "Database.json"), """[{"id":"not-zerospark"}]""");

        var index = await new JsonReferenceIndexService(new JsonDocumentService()).ScanAsync(
            new[] { new JsonScanRoot(root, "Custom") });
        Assert(index.Entries.Count == 1 && index.Transformations.Count == 1,
            "Unrelated object-shaped JSON was indexed as ZeroSpark actions.");
        Assert(index.Warnings.Count == 0,
            "An unrelated array-shaped JSON database was reported as a malformed ZeroSpark file.");
        Assert(index.FilesParsed == 3 && !index.IsPartial,
            "Ignored non-ZeroSpark JSON was incorrectly counted as a failed/partial scan.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

static Task TestDiagnosticAggregation()
{
    static JsonObject FusionValue(string target, string support, string result) => new()
    {
        ["TargetCharacterID"] = target,
        ["SupportCharacter"] = support,
        ["Panel"] = 2,
        ["SlotNumber"] = 0,
        ["ResultingCharacter"] = result
    };

    static IndexedJsonEntry Entry(string path, string bucket, string entryName, JsonObject value) =>
        new(path, bucket, "Gamma 3", entryName, "SetTransformation", value);

    static TransformationReference Transform(string path, string bucket, string entryName, JsonObject value) =>
        new(
            path,
            bucket,
            "Gamma 3",
            entryName,
            value["TargetCharacterID"]!.GetValue<string>(),
            value["ResultingCharacter"]!.GetValue<string>(),
            value["SupportCharacter"]!.GetValue<string>(),
            value["Panel"]!.GetValue<int>(),
            value["SlotNumber"]!.GetValue<int>(),
            false);

    var directPath = Path.Combine("Direct", "Gamma 3.json");
    var unverumPath = Path.Combine("Unverum", "Gamma 3.json");
    var gamma1 = FusionValue("3020_00", "3030_00", "S_3030_00_23");
    var gamma2 = FusionValue("3030_00", "3020_00", "S_3030_00_23");
    var entries = new[]
    {
        Entry(directPath, "Direct", "SetTransformation(Gamma 1)", (JsonObject)gamma1.DeepClone()),
        Entry(unverumPath, "Unverum", "SetTransformation(Gamma 1)", (JsonObject)gamma1.DeepClone()),
        Entry(directPath, "Direct", "SetTransformation(Gamma 2)", (JsonObject)gamma2.DeepClone()),
        Entry(unverumPath, "Unverum", "SetTransformation(Gamma 2)", (JsonObject)gamma2.DeepClone())
    };
    var transformations = new[]
    {
        Transform(directPath, "Direct", "SetTransformation(Gamma 1)", gamma1),
        Transform(unverumPath, "Unverum", "SetTransformation(Gamma 1)", gamma1),
        Transform(directPath, "Direct", "SetTransformation(Gamma 2)", gamma2),
        Transform(unverumPath, "Unverum", "SetTransformation(Gamma 2)", gamma2)
    };
    var mirrored = new JsonReferenceIndexSnapshot(
        entries,
        Array.Empty<JsonReference>(),
        transformations,
        Array.Empty<string>(),
        2,
        2,
        DateTimeOffset.UtcNow,
        false);
    var service = new ProjectDiagnosticsService();
    Assert(service.FindConflicts(mirrored).Count == 0,
        "Reciprocal fusion participants with different source IDs were reported as a coordinate conflict.");
    Assert(service.FindDuplicates(mirrored).Count == 0,
        "Byte-equivalent Direct/Unverum routes were reported as user-actionable duplicates.");

    var competing = FusionValue("3020_00", "3030_00", "S_3030_00_OTHER");
    var competitionEntries = entries
        .Concat(new[] { Entry(Path.Combine("Other", "Competing.json"), "Unverum", "SetTransformation(Competing)", competing) })
        .ToArray();
    var competitionTransforms = transformations
        .Concat(new[] { Transform(Path.Combine("Other", "Competing.json"), "Unverum", "SetTransformation(Competing)", competing) })
        .ToArray();
    var competition = mirrored with { Entries = competitionEntries, Transformations = competitionTransforms };
    var findings = service.FindConflicts(competition);
    Assert(findings.Count == 1 && findings[0].Severity == FindingSeverity.Warning,
        "A cross-file coordinate collision was not collapsed into one potential-conflict group.");
    Assert(findings[0].Message.Contains("source character 3020_00", StringComparison.Ordinal),
        "The coordinate finding does not identify the exact source character ID.");
    Assert(findings[0].Routes is { Count: 3 },
        "The conflict finding does not retain the exact routes needed for one-file review.");
    return Task.CompletedTask;
}

static async Task TestConflictRepair()
{
    var root = Path.Combine(Path.GetTempPath(), "SparkForge-RecoveryTests", Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(root);
    try
    {
        var path = Path.Combine(root, "Conflict.json");
        JsonObject Entry(string result) => new()
        {
            ["Action"] = "SetTransformation",
            ["TargetCharacterID"] = "0000_00",
            ["ResultingCharacter"] = result,
            ["Panel"] = 0,
            ["SlotNumber"] = 0,
            ["SelectAnimationToCopy"] = 0,
            ["ConsumeBlastStock"] = 1,
            ["HPRecovery"] = 10000
        };
        var first = Entry("0000_01");
        var second = Entry("0000_02");
        var rootJson = new JsonObject
        {
            ["ZeroSparkVersion"] = 1,
            ["Conflict"] = new JsonObject
            {
                ["SetTransformation(A)"] = first.DeepClone(),
                ["SetTransformation(B)"] = second.DeepClone()
            }
        };
        await File.WriteAllTextAsync(path, rootJson.ToJsonString());
        IndexedJsonEntry Indexed(string name, JsonObject value) =>
            new(path, "Custom", "Conflict", name, "SetTransformation", value);
        TransformationReference Route(string name, string result) =>
            new(path, "Custom", "Conflict", name, "0000_00", result, null, 0, 0, false);
        var index = new JsonReferenceIndexSnapshot(
            new[]
            {
                Indexed("SetTransformation(A)", first),
                Indexed("SetTransformation(B)", second)
            },
            Array.Empty<JsonReference>(),
            new[]
            {
                Route("SetTransformation(A)", "0000_01"),
                Route("SetTransformation(B)", "0000_02")
            },
            Array.Empty<string>(),
            1,
            1,
            DateTimeOffset.UtcNow,
            false);
        var conflict = new ProjectDiagnosticsService().FindConflicts(index).Single();
        var service = new ConflictRepairService(
            new JsonDocumentService(),
            new AtomicJsonFileWriter(new PhysicalJsonFileOperations()),
            new SlotRecommendationService());
        var preview = service.Preview(index, conflict, path);
        Assert(preview.EntryName == "SetTransformation(B)", "The one-file preview did not identify one exact route.");
        Assert(preview.RecommendedPanel == 0 && preview.RecommendedSlot == 1,
            "The one-file repair did not choose the next clockwise free slot.");
        Assert(JsonNode.Parse(await File.ReadAllTextAsync(path))!["Conflict"]!["SetTransformation(B)"]!["SlotNumber"]!.GetValue<int>() == 0,
            "Preview changed the file before approval.");

        var applied = await service.ApplyAsync(preview, approved: true);
        Assert(applied.Success && File.Exists(applied.BackupPath), "The approved repair did not create a verified backup.");
        Assert(!applied.BackupPath!.EndsWith(".json", StringComparison.OrdinalIgnoreCase),
            "The safety backup looks like an active playable JSON file.");
        Assert(JsonNode.Parse(await File.ReadAllTextAsync(path))!["Conflict"]!["SetTransformation(B)"]!["SlotNumber"]!.GetValue<int>() == 1,
            "The approved repair did not update the exact previewed entry.");

        var restored = await service.RestoreAsync(applied.BackupPath, path, approved: true);
        Assert(restored.Success && File.Exists(restored.BackupPath), "Restore did not protect the repaired version with another backup.");
        Assert(JsonNode.Parse(await File.ReadAllTextAsync(path))!["Conflict"]!["SetTransformation(B)"]!["SlotNumber"]!.GetValue<int>() == 0,
            "Restore did not recover the original file.");
    }
    finally
    {
        if (Directory.Exists(root))
        {
            Directory.Delete(root, recursive: true);
        }
    }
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
    Assert(workspace.Contains("Entrance and character-select animations", StringComparison.Ordinal)
           && workspace.Contains("CharacterSelectAnimationDonor", StringComparison.Ordinal)
           && workspace.Contains("Blast 1 · Square / X", StringComparison.Ordinal)
           && workspace.Contains("Blast 2 · Triangle / Y", StringComparison.Ordinal)
           && workspace.Contains("Skill 1 · D-pad Up / Down", StringComparison.Ordinal)
           && workspace.Contains("Skill 2 · D-pad Left / Right", StringComparison.Ordinal),
        "Clone/customize workflows do not show animation choices and controller mappings together.");
    Assert(workspace.Contains("DLC and modded move donors are experimental", StringComparison.Ordinal)
           && workspace.Contains("hit or miss", StringComparison.Ordinal)
           && workspace.Contains("another move", StringComparison.Ordinal),
        "The donor warning does not describe observed DLC/modded runtime fallback behavior.");
    Assert(workspace.Contains("Content=\"Export\"", StringComparison.Ordinal)
           && workspace.Contains("Command=\"{Binding ExportCommand}\"", StringComparison.Ordinal)
           && !workspace.Contains("Click=\"OpenExportClick\"", StringComparison.Ordinal),
        "The completed workflow still requires a redundant export dialog.");
    var quickBuild = ReadRepositoryFile(
        "src", "SparkForge.App", "SparkForge", "App", "ViewModels", "QuickBuildViewModel.cs");
    Assert(quickBuild.Contains("ExportPackageName = Path.GetFileNameWithoutExtension(fullPath);", StringComparison.Ordinal)
           && quickBuild.Contains("ExportPackageName = Path.GetFileNameWithoutExtension(loadedJsonPath);", StringComparison.Ordinal)
           && quickBuild.Contains("CharacterSelectAnimation: CharacterSelectAnimationDonor?.Id", StringComparison.Ordinal)
           && quickBuild.Contains("IsPackageExport", StringComparison.Ordinal),
        "Loaded JSON names or clone character-select animation choices are not carried into export.");
    return Task.CompletedTask;
}

static Task TestChainWizardSurface()
{
    var workspace = ReadRepositoryFile("src", "SparkForge.App", "views", "QuickBuildWorkspace.xaml");
    foreach (var required in new[]
             {
                 "Does this chain branch?",
                 "Straight line",
                 "Branching paths",
                 "Matching files found in configured JSON folders",
                 "Conflict checks include this draft and indexed JSON files",
                 "Apply smart fix",
                 "Ignore this indexed warning and continue",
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
    Assert(workspace.Contains("Text=\"{Binding WizardTitle}\"", StringComparison.Ordinal),
        "Imported fusion-style connections cannot relabel the shared connection wizard.");

    var mainWindow = ReadRepositoryFile("src", "SparkForge.App", "MainWindow.xaml");
    Assert(mainWindow.Contains("Header=\"File\"", StringComparison.Ordinal)
           && mainWindow.Contains("AssociatedOpenActionLabel", StringComparison.Ordinal),
        "Associated JSON references do not expose filenames and direct Chain Wizard loading.");
    Assert(mainWindow.Contains("CharacterSortFields", StringComparison.Ordinal)
           && mainWindow.Contains("ToggleCharacterSortDirectionCommand", StringComparison.Ordinal)
           && mainWindow.Contains("ClearCharacterSearchCommand", StringComparison.Ordinal),
        "The character catalog does not expose field-plus-direction sorting and one-click search clearing.");
    Assert(mainWindow.Contains("Show CSS hidden characters", StringComparison.Ordinal)
           && mainWindow.Contains("Review one-file repair", StringComparison.Ordinal)
           && mainWindow.Contains("Write selected file with backup", StringComparison.Ordinal)
           && mainWindow.Contains("Restore last conflict backup", StringComparison.Ordinal)
           && mainWindow.Contains("ConflictGroups", StringComparison.Ordinal)
           && mainWindow.Contains("Why these routes conflict", StringComparison.Ordinal),
        "The catalog preference or reviewed one-file conflict resolver is missing.");
    Assert(workspace.Contains("CloneSelectiveCharacter", StringComparison.Ordinal)
           && workspace.Contains("CloneCustomizationFieldTemplate", StringComparison.Ordinal)
           && workspace.Contains("Choose what to customize", StringComparison.Ordinal)
           && workspace.Contains("Search donor…", StringComparison.Ordinal)
           && workspace.Contains("InlineOptions", StringComparison.Ordinal)
           && workspace.Contains("AuraKeyChoices", StringComparison.Ordinal)
           && workspace.Contains("Mod-character clone: manual assets required", StringComparison.Ordinal)
           && workspace.Contains("CloneFaceChipCharacterSelect1P", StringComparison.Ordinal)
           && workspace.Contains("English voice audio", StringComparison.Ordinal)
           && !workspace.Contains("<ScrollViewer Height=\"310\"", StringComparison.Ordinal),
        "The Clone Wizard does not expose complete-baseline overrides or required mod asset inputs.");
    Assert(mainWindow.Contains("Repeated JSON actions", StringComparison.Ordinal)
           && mainWindow.Contains("Where the selected character transforms or fuses", StringComparison.Ordinal)
           && mainWindow.Contains("SelectedTransformationReference", StringComparison.Ordinal),
        "Duplicate and Transform Map diagnostics do not explain their purpose or expose selected-route feedback.");
    var picker = ReadRepositoryFile("src", "SparkForge.App", "CharacterPickerDialog.xaml");
    Assert(picker.Contains("ToggleSortDirectionCommand", StringComparison.Ordinal)
           && picker.Contains("ClearSearchCommand", StringComparison.Ordinal),
        "Reusable character pickers do not expose matching sort direction and clear controls.");
    var graphViewModel = ReadRepositoryFile("src", "SparkForge.App", "SparkForge", "App", "ViewModels", "TransformationGraphWorkspaceViewModel.cs");
    Assert(graphViewModel.Contains("\"Fusion Connection Wizard\"", StringComparison.Ordinal)
           && graphViewModel.Contains("\"Transformation Chain Wizard\"", StringComparison.Ordinal),
        "The shared connection editor does not distinguish imported fusions from transformation chains.");
    Assert(graphViewModel.Contains("(previousChoice.Slot + 1) % 4", StringComparison.Ordinal),
        "A new branch does not default to the next clockwise slot.");
    var quickBuild = ReadRepositoryFile("src", "SparkForge.App", "SparkForge", "App", "ViewModels", "QuickBuildViewModel.cs");
    Assert(quickBuild.Contains("Graph.NewGraphCommand.Execute(null);", StringComparison.Ordinal),
        "Starting a new Quick Build session does not reset the chain graph.");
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
