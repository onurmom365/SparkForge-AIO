using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Schemas;

namespace SparkForge.Infrastructure.Builders;

public sealed class SchemaActionBuilderService : ISchemaActionBuilderService
{
    private static readonly string[] CompleteCloneDonorFields =
    {
        "AuraFX",
        "IntroAnimation",
        "ChargeAnimation",
        "IdleMovement",
        "KaiokenAura",
        "NumericStats",
        "SquareCombo",
        "KiBlastAnimation",
        "HoldSquareAttack",
        "FollowUpAttack",
        "Throw",
        "Skill1",
        "Skill2",
        "Blast1",
        "Blast2",
        "Ultimate",
        "WinAnimation"
    };

    private static readonly string[] CompleteCloneBooleanFields =
    {
        "GetBlast2ForBlast1",
        "GetUltimateForBlast1",
        "GetBlast1ForBlast2",
        "GetUltimateForBlast2"
    };

    private static readonly JsonSerializerOptions PreviewOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly IJsonDocumentService documents;

    public SchemaActionBuilderService(IJsonDocumentService documents)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
    }

    public BuilderPreview Build(ActionBuildRequest request)
    {
        return BuildMany(new global::_003C_003Ez__ReadOnlySingleElementList<ActionBuildRequest>(request));
    }

    public BuilderPreview BuildMany(IReadOnlyList<ActionBuildRequest> requests)
    {
        ArgumentNullException.ThrowIfNull(requests, "requests");
        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        List<BuiltActionEntry> entries = new List<BuiltActionEntry>();
        JsonObject jsonObject = new JsonObject { ["ZeroSparkVersion"] = 1 };
        foreach (ActionBuildRequest request in requests)
        {
            BuildOne(request, jsonObject, entries, warnings, errors);
        }
        return new BuilderPreview(entries, jsonObject, jsonObject.ToJsonString(PreviewOptions), warnings, errors);
    }

    public BuilderPreview BuildCompleteClone(CompleteCloneRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        string baseCharacterId = request.BaseCharacterId;
        string newCharacterId = request.NewCharacterId;
        string groupName = request.GroupName;
        CompleteCloneSourceEntries? sourceEntries = request.SourceEntries;
        CloneAssetPaths? officialPaths = request.UseOfficialAssetDefaults
            ? CreateOfficialCloneAssetPaths(baseCharacterId)
            : null;
        List<ActionBuildRequest> requests = new List<ActionBuildRequest>
        {
            Request("CreateCharacter", groupName, sourceEntries?.CreateCharacter.EntryName ?? "CreateCharacter", new Dictionary<string, JsonNode>
            {
                ["NewCharacterID"] = newCharacterId,
                ["BaseCharacterID"] = baseCharacterId,
                ["UnlockType"] = "Default",
                ["CloneCostumes"] = request.CloneCostumes,
                ["CloneItems"] = request.CloneItems,
                ["Name"] = request.DisplayName,
                ["UseShortNameForCopy"] = false,
                ["FormName"] = request.FormName,
                ["CopyRosterPosition"] = baseCharacterId,
                ["SamePerson"] = newCharacterId,
                ["DP"] = request.Dp,
                ["Filters"] = baseCharacterId
            }, preserveExplicitValues: true)
        };

        Dictionary<string, JsonNode?> customizeFields =
            CompleteCloneCustomizeFields(
                newCharacterId,
                baseCharacterId,
                request.CloneWholeCharacter ? null : request.CustomizeFields);
        requests.Add(Request(
            "CustomizeCharacter",
            groupName,
            sourceEntries?.CustomizeCharacter?.EntryName ?? "CustomizeCharacter",
            customizeFields,
            preserveExplicitValues: true));

        requests.Add(
            Request("SetCostume", groupName, sourceEntries?.SetCostume?.EntryName ?? "SetCostume", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["AddAsNewItem"] = true,
                ["AddInEmptySlot"] = true,
                ["SortID"] = 0,
                ["UnlockType"] = "Default",
                ["IconPath"] = FirstNonBlank(request.IconPath, officialPaths?.IconPath),
                ["BPCHRPath"] = FirstNonBlank(request.BlueprintPath, officialPaths?.BlueprintPath),
                ["OutfitDescription"] = "null"
            }, preserveExplicitValues: true));
        requests.Add(
            Request("SetUIData", groupName, sourceEntries?.SetUiData?.EntryName ?? "SetUIData", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["FaceChip1P"] = FirstNonBlank(request.FaceChip1P, officialPaths?.FaceChip1P),
                ["FaceChip2P"] = FirstNonBlank(request.FaceChip2P, officialPaths?.FaceChip2P),
                ["FaceChipCharacterSelect1P"] = FirstNonBlank(
                    request.FaceChipCharacterSelect1P,
                    officialPaths?.FaceChipCharacterSelect1P),
                ["FaceChipCharacterSelect2P"] = FirstNonBlank(
                    request.FaceChipCharacterSelect2P,
                    officialPaths?.FaceChipCharacterSelect2P),
                ["FaceChipTransformation"] = FirstNonBlank(
                    request.TransformationIcon,
                    officialPaths?.TransformationIcon),
                ["CharacterSelectAnimation"] = FirstNonBlank(
                    request.CharacterSelectAnimation,
                    baseCharacterId)
            }, preserveExplicitValues: true));
        string englishAudio = FirstNonBlank(request.EnglishAudio, officialPaths?.EnglishAudio);
        string japaneseAudio = FirstNonBlank(request.JapaneseAudio, officialPaths?.JapaneseAudio);
        string soundEffects = FirstNonBlank(request.SoundEffects, officialPaths?.SoundEffects);
        if (!string.IsNullOrWhiteSpace(englishAudio)
            || !string.IsNullOrWhiteSpace(japaneseAudio)
            || !string.IsNullOrWhiteSpace(soundEffects))
        {
            requests.Add(
            Request("SetAudioFiles", groupName, sourceEntries?.SetAudioFiles?.EntryName ?? "SetAudioFiles", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["English"] = englishAudio,
                ["Japanese"] = japaneseAudio,
                ["SFX"] = soundEffects
            }, preserveExplicitValues: true));
        }
        BuilderPreview preview = BuildMany(requests);
        return sourceEntries == null ? preview : MergeCompleteCloneSourceEntries(preview, sourceEntries);
    }

    private static BuilderPreview MergeCompleteCloneSourceEntries(
        BuilderPreview preview,
        CompleteCloneSourceEntries sourceEntries)
    {
        Dictionary<string, CompleteCloneSourceEntry?> sources = new(StringComparer.Ordinal)
        {
            ["CreateCharacter"] = sourceEntries.CreateCharacter,
            ["CustomizeCharacter"] = sourceEntries.CustomizeCharacter,
            ["SetCostume"] = sourceEntries.SetCostume,
            ["SetUIData"] = sourceEntries.SetUiData,
            ["SetAudioFiles"] = sourceEntries.SetAudioFiles
        };
        List<BuiltActionEntry> entries = new(preview.Entries.Count);
        JsonObject document = new() { ["ZeroSparkVersion"] = 1 };
        foreach (BuiltActionEntry entry in preview.Entries)
        {
            JsonObject value = entry.Value;
            if (sources.TryGetValue(entry.ActionName, out CompleteCloneSourceEntry? source)
                && source != null)
            {
                JsonObject merged = (JsonObject)source.Value.DeepClone();
                foreach ((string key, JsonNode? generatedValue) in entry.Value)
                {
                    merged[key] = generatedValue?.DeepClone();
                }
                value = merged;
            }
            BuiltActionEntry preserved = entry with { Value = value };
            entries.Add(preserved);
            if (document[preserved.GroupName] is not JsonObject group)
            {
                group = new JsonObject();
                document[preserved.GroupName] = group;
            }
            group[preserved.EntryName] = preserved.Value.DeepClone();
        }
        return new BuilderPreview(
            entries,
            document,
            document.ToJsonString(PreviewOptions),
            preview.Warnings,
            preview.Errors);
    }

    public BuilderPreview BuildFusion(FusionBuildRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        Dictionary<string, JsonNode> fields = FusionFields(request, request.Character1Id, request.Character2Id);
        Dictionary<string, JsonNode> fields2 = FusionFields(request, request.Character2Id, request.Character1Id);
        return BuildMany(new global::_003C_003Ez__ReadOnlyArray<ActionBuildRequest>(new ActionBuildRequest[2]
        {
            Request("SetTransformation", request.GroupName, "SetTransformation(Character1ToFusion)", fields),
            Request("SetTransformation", request.GroupName, "SetTransformation(Character2ToFusion)", fields2)
        }));
    }

    public void Apply(SparkForgeJsonDocument document, BuilderPreview preview)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentNullException.ThrowIfNull(preview, "preview");
        if (!preview.IsValid)
        {
            throw new InvalidOperationException("Invalid builder output cannot be applied to a document.");
        }
        foreach (BuiltActionEntry entry in preview.Entries)
        {
            documents.InsertOrReplaceEntry(document, entry.GroupName, entry.EntryName, entry.Value);
        }
    }

    private static void BuildOne(ActionBuildRequest request, JsonObject output, List<BuiltActionEntry> entries, List<string> warnings, List<string> errors)
    {
        int count = errors.Count;
        if (string.IsNullOrWhiteSpace(request.GroupName) || string.IsNullOrWhiteSpace(request.EntryName))
        {
            errors.Add("Every builder entry requires a group name and entry name.");
            return;
        }
        ActionSchema actionSchema = ZeroSparkActionSchemas.FindByJsonName(request.ActionName);
        if ((object)actionSchema == null)
        {
            errors.Add("Action '" + request.ActionName + "' is not documented by the native schema.");
            return;
        }
        JsonObject jsonObject = new JsonObject();
        foreach (ActionFieldSchema field in actionSchema.Fields)
        {
            bool wasSupplied = request.Fields.TryGetValue(field.JsonName, out JsonNode value);
            bool preserveExplicitValue = request.PreserveExplicitValues && wasSupplied && value != null;
            string message;
            if (IsSparseEmpty(value, field.Requirement != FieldRequirement.Required) && !preserveExplicitValue)
            {
                if (field.Requirement == FieldRequirement.Required)
                {
                    errors.Add(actionSchema.CanonicalName + "." + field.JsonName + " is required.");
                }
            }
            else if (!ValidateType(field, value, out message))
            {
                errors.Add($"{actionSchema.CanonicalName}.{field.JsonName}: {message}");
            }
            else
            {
                jsonObject[field.JsonName] = value.DeepClone();
                if (!string.IsNullOrWhiteSpace(field.ExperimentalOrDependencyNotes))
                {
                    warnings.Add(field.JsonName + ": " + field.ExperimentalOrDependencyNotes);
                }
            }
        }
        HashSet<string> documented = actionSchema.Fields.Select((ActionFieldSchema field) => field.JsonName).ToHashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, JsonNode> item in request.Fields.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> field) => !documented.Contains(field.Key)))
        {
            if (!request.AllowUndocumentedFields)
            {
                errors.Add("Undocumented field '" + item.Key + "' was not added. Enable raw-field mode to include it.");
            }
            else if (!IsSparseEmpty(item.Value, optional: true))
            {
                jsonObject[item.Key] = item.Value.DeepClone();
                warnings.Add("'" + item.Key + "' is an undocumented raw field; loader compatibility is experimental.");
            }
        }
        if (!string.IsNullOrWhiteSpace(actionSchema.Notes))
        {
            warnings.Add(actionSchema.Notes);
        }
        if (errors.Count <= count)
        {
            if (!output.TryGetPropertyValue(request.GroupName, out JsonNode jsonNode))
            {
                jsonNode = new JsonObject();
                output[request.GroupName] = jsonNode;
            }
            if (!(jsonNode is JsonObject jsonObject2))
            {
                errors.Add("Group '" + request.GroupName + "' is not an object.");
            }
            else if (jsonObject2.ContainsKey(request.EntryName))
            {
                errors.Add($"Entry '{request.EntryName}' is repeated in group '{request.GroupName}'.");
            }
            else
            {
                jsonObject2[request.EntryName] = jsonObject.DeepClone();
                entries.Add(new BuiltActionEntry(request.GroupName, request.EntryName, actionSchema.CanonicalName, jsonObject));
            }
        }
    }

    private static bool IsSparseEmpty(JsonNode? value, bool optional)
    {
        if (value == null)
        {
            return true;
        }
        if (value is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue<string>(out string value2))
            {
                if (optional)
                {
                    return string.IsNullOrWhiteSpace(value2);
                }
                return false;
            }
            if (optional && jsonValue.TryGetValue<bool>(out var value3))
            {
                return !value3;
            }
        }
        JsonArray jsonArray = value as JsonArray;
        if (jsonArray != null && optional)
        {
            return jsonArray.Count == 0;
        }
        return false;
    }

    private static bool ValidateType(ActionFieldSchema field, JsonNode value, out string message)
    {
        message = string.Empty;
        bool value2;
        switch (field.Type)
        {
            case JsonFieldType.CharacterId:
            case JsonFieldType.Enum:
            case JsonFieldType.Text:
            case JsonFieldType.AssetPath:
                value2 = true;
                break;
            default:
                value2 = false;
                break;
        }
        if (value2)
        {
            if (!(value is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value3))
            {
                message = "expected a string";
                return false;
            }
            if (field.Type == JsonFieldType.Enum && field.EnumChoices.Count > 0 && !field.EnumChoices.Contains<string>(value3, StringComparer.Ordinal))
            {
                message = "'" + value3 + "' is not one of: " + string.Join(", ", field.EnumChoices);
                return false;
            }
            return true;
        }
        if (field.Type == JsonFieldType.Boolean)
        {
            if (value is JsonValue jsonValue2 && jsonValue2.TryGetValue<bool>(out value2))
            {
                return true;
            }
            message = "expected true or false";
            return false;
        }
        JsonFieldType type = field.Type;
        if ((type == JsonFieldType.CharacterIdArray || (uint)(type - 8) <= 1u) ? true : false)
        {
            if (value is JsonArray)
            {
                return true;
            }
            message = "expected a JSON array";
            return false;
        }
        if (!(value is JsonValue jsonValue3))
        {
            message = "expected a number";
            return false;
        }
        if (field.Type == JsonFieldType.WholeNumber && (jsonValue3.TryGetValue<int>(out var _) || jsonValue3.TryGetValue<long>(out var _)))
        {
            return true;
        }
        if (field.Type == JsonFieldType.DecimalNumber && (jsonValue3.TryGetValue<decimal>(out var _) || jsonValue3.TryGetValue<double>(out var _)))
        {
            return true;
        }
        IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
        DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(17, 1, invariantCulture);
        handler.AppendLiteral("expected a ");
        handler.AppendFormatted(field.Type);
        handler.AppendLiteral(" value");
        message = string.Create(invariantCulture, ref handler);
        return false;
    }

    private static ActionBuildRequest Request(
        string action,
        string group,
        string entry,
        IReadOnlyDictionary<string, JsonNode?> fields,
        bool preserveExplicitValues = false)
    {
        return new ActionBuildRequest(
            action,
            group,
            entry,
            fields,
            PreserveExplicitValues: preserveExplicitValues);
    }

    private static Dictionary<string, JsonNode?> CompleteCloneCustomizeFields(
        string newId,
        string baseId,
        IReadOnlyDictionary<string, JsonNode?>? selectedFields)
    {
        Dictionary<string, JsonNode?> fields = new Dictionary<string, JsonNode?>
        {
            ["TargetCharacterID"] = newId
        };
        foreach (string field in CompleteCloneDonorFields)
        {
            fields[field] = baseId;
        }
        fields["BattleAlwaysAuraKey"] = string.Empty;
        fields["AlwaysAuraKey"] = string.Empty;
        foreach (string field in CompleteCloneBooleanFields)
        {
            fields[field] = false;
        }
        if (selectedFields == null)
        {
            return fields;
        }
        foreach (KeyValuePair<string, JsonNode?> field in selectedFields)
        {
            if (!field.Key.Equals("TargetCharacterID", StringComparison.Ordinal)
                && field.Value != null)
            {
                fields[field.Key] = field.Value.DeepClone();
            }
        }
        return fields;
    }

    private static string FirstNonBlank(string? preferred, string? fallback)
    {
        return !string.IsNullOrWhiteSpace(preferred)
            ? preferred
            : fallback ?? string.Empty;
    }

    private static CloneAssetPaths? CreateOfficialCloneAssetPaths(string baseCharacterId)
    {
        string[] idParts = baseCharacterId.Split('_');
        if (idParts.Length < 2
            || idParts[0].Length != 4
            || !idParts[0].All(char.IsDigit))
        {
            return null;
        }

        string characterFolder = idParts[0];
        return new CloneAssetPaths(
            $"/Game/SS/UI/Common/CommonResource/ItemThumb/Texture_Preference_Costume/T_UI_Costume_{baseCharacterId}_000",
            $"/Game/SS/Characters/{characterFolder}/1p/BPCHR_{baseCharacterId}_00",
            $"/Game/SS/UI/Common/CommonResource/FaceChip/P1/T_UI_FaceP1_{baseCharacterId}_00",
            $"/Game/SS/UI/Common/CommonResource/CharacterThumb/P1/T_UI_ChThumbP1_{baseCharacterId}_00",
            $"/Game/SS/UI/Common/CommonResource/FaceChip/P2/T_UI_FaceP2_{baseCharacterId}_00",
            $"/Game/SS/UI/Common/CommonResource/CharacterThumb/P2/T_UI_ChThumbP2_{baseCharacterId}_00",
            $"/Game/SS/UI/Common/CommonResource/CharacterFormIcon/T_UI_ChFormIcon_{baseCharacterId}",
            $"/Game/SS/Sounds/Battle_VOICE/US/BTLCV_{baseCharacterId}_US",
            $"/Game/SS/Sounds/Battle_VOICE/JP/BTLCV_{baseCharacterId}_JP",
            $"/Game/SS/Sounds/Battle_SE/BTLSE_{baseCharacterId}");
    }

    private sealed record CloneAssetPaths(
        string IconPath,
        string BlueprintPath,
        string FaceChip1P,
        string FaceChipCharacterSelect1P,
        string FaceChip2P,
        string FaceChipCharacterSelect2P,
        string TransformationIcon,
        string EnglishAudio,
        string JapaneseAudio,
        string SoundEffects);

    private static Dictionary<string, JsonNode?> FusionFields(FusionBuildRequest request, string target, string support)
    {
        return new Dictionary<string, JsonNode>
        {
            ["TargetCharacterID"] = target,
            ["SupportCharacter"] = support,
            ["Panel"] = request.Panel,
            ["SlotNumber"] = request.SlotNumber,
            ["SelectAnimationToCopy"] = request.AnimationSelection,
            ["CopyPart1TransformationAnimationFrom"] = request.Donor1Id,
            ["CopyPart2TransformationAnimationFrom"] = request.Donor2Id,
            ["AnimationSlotToOverwrite"] = request.AnimationSlotToOverwrite,
            ["ResultingCharacter"] = request.ResultingCharacterId,
            ["ConsumeBlastStock"] = request.ConsumeBlastStock,
            ["HPRecovery"] = request.HpRecovery
        };
    }
}
