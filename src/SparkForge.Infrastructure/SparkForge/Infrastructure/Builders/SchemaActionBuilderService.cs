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
        return BuildMany(new global::_003C_003Ez__ReadOnlyArray<ActionBuildRequest>(new ActionBuildRequest[5]
        {
            Request("CreateCharacter", groupName, "CreateCharacter", new Dictionary<string, JsonNode>
            {
                ["NewCharacterID"] = newCharacterId,
                ["BaseCharacterID"] = baseCharacterId,
                ["UnlockType"] = "Default",
                ["CloneCostumes"] = request.CloneCostumes,
                ["CloneItems"] = request.CloneItems,
                ["Name"] = request.DisplayName,
                ["FormName"] = request.FormName,
                ["CopyRosterPosition"] = baseCharacterId,
                ["SamePerson"] = baseCharacterId,
                ["DP"] = request.Dp,
                ["Filters"] = baseCharacterId
            }),
            Request("CustomizeCharacter", groupName, "CustomizeCharacter", CloneCustomizeFields(newCharacterId, baseCharacterId)),
            Request("SetCostume", groupName, "SetCostume", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["AddAsNewItem"] = true,
                ["AddInEmptySlot"] = true,
                ["UnlockType"] = "Default",
                ["IconPath"] = request.IconPath,
                ["BPCHRPath"] = request.BlueprintPath
            }),
            Request("SetUIData", groupName, "SetUIData", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["FaceChip1P"] = request.FaceChip1P,
                ["FaceChip2P"] = request.FaceChip2P,
                ["FaceChipCharacterSelect1P"] = request.FaceChip1P,
                ["FaceChipCharacterSelect2P"] = request.FaceChip2P,
                ["FaceChipTransformation"] = request.TransformationIcon,
                ["CharacterSelectAnimation"] = baseCharacterId
            }),
            Request("SetAudioFiles", groupName, "SetAudioFiles", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = newCharacterId,
                ["English"] = request.EnglishAudio,
                ["Japanese"] = request.JapaneseAudio,
                ["SFX"] = request.SoundEffects
            })
        }));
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
            request.Fields.TryGetValue(field.JsonName, out JsonNode value);
            string message;
            if (IsSparseEmpty(value, field.Requirement != FieldRequirement.Required))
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

    private static ActionBuildRequest Request(string action, string group, string entry, IReadOnlyDictionary<string, JsonNode?> fields)
    {
        return new ActionBuildRequest(action, group, entry, fields);
    }

    private static Dictionary<string, JsonNode?> CloneCustomizeFields(string newId, string baseId)
    {
        return new Dictionary<string, JsonNode>
        {
            ["TargetCharacterID"] = newId,
            ["AuraFX"] = baseId,
            ["IntroAnimation"] = baseId,
            ["ChargeAnimation"] = baseId,
            ["IdleMovement"] = baseId,
            ["KaiokenAura"] = baseId,
            ["NumericStats"] = baseId,
            ["SquareCombo"] = baseId,
            ["KiBlastAnimation"] = baseId,
            ["HoldSquareAttack"] = baseId,
            ["FollowUpAttack"] = baseId,
            ["Throw"] = baseId,
            ["Skill1"] = baseId,
            ["Skill2"] = baseId,
            ["Blast1"] = baseId,
            ["Blast2"] = baseId,
            ["Ultimate"] = baseId,
            ["WinAnimation"] = baseId
        };
    }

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
