using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Schemas;

namespace SparkForge.Infrastructure.Diagnostics;

public sealed class ProjectDiagnosticsService : IProjectDiagnosticsService
{
    public IReadOnlyList<ConflictRecord> FindConflicts(JsonReferenceIndexSnapshot index)
    {
        ArgumentNullException.ThrowIfNull(index, "index");
        List<ConflictRecord> findings = new List<ConflictRecord>();
        var coordinateGroups = from item in index.Transformations.Where(delegate (TransformationReference item)
            {
                int? slot = item.Slot;
                if (slot.HasValue)
                {
                    int valueOrDefault = slot.GetValueOrDefault();
                    if (valueOrDefault >= 0)
                    {
                        return valueOrDefault <= 3;
                    }
                }
                return false;
            })
                               group item by (
                                   item.TargetCharacterId.ToUpperInvariant(),
                                   Support: (item.SupportCharacterId ?? string.Empty).ToUpperInvariant(),
                                   Panel: item.Panel,
                                   Slot: item.Slot);
        foreach (var coordinate in coordinateGroups)
        {
            IGrouping<string, TransformationReference>[] distinctRoutes = coordinate
                .GroupBy(item => TransformationSignature(index, item), StringComparer.Ordinal)
                .ToArray();
            if (distinctRoutes.Length <= 1)
            {
                continue;
            }
            TransformationReference representative = distinctRoutes[0].First();
            bool sameFileCollision = coordinate
                .GroupBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
                .Any(file => file.Select(item => TransformationSignature(index, item)).Distinct(StringComparer.Ordinal).Count() > 1);
            string[] files = coordinate
                .Select(item => Path.GetFileName(item.Path))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(item => item, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            string fileSummary = string.Join(", ", files.Take(5));
            if (files.Length > 5)
            {
                fileSummary += $", and {files.Length - 5} more";
            }
            string certainty = sameFileCollision
                ? "The competing routes are inside the same JSON file."
                : "This is a potential collision only when more than one listed JSON is enabled.";
            string supportContext = string.IsNullOrWhiteSpace(representative.SupportCharacterId)
                ? string.Empty
                : $" with support/partner {representative.SupportCharacterId}";
            findings.Add(new ConflictRecord(
                sameFileCollision ? "TRANSFORM_SLOT_COLLISION" : "POTENTIAL_TRANSFORM_SLOT_COLLISION",
                sameFileCollision ? FindingSeverity.Error : FindingSeverity.Warning,
                $"{distinctRoutes.Length} distinct routes for source character {representative.TargetCharacterId}{supportContext} claim Panel {representative.Panel?.ToString(CultureInfo.InvariantCulture) ?? "?"} / Slot {representative.Slot} across {files.Length} file(s): {fileSummary}. {certainty}",
                representative.Path,
                representative.GroupName,
                representative.EntryName,
                sameFileCollision
                    ? "Assign a different slot to one route before export."
                    : "Confirm which files are enabled together, then choose an unused slot only if both routes must coexist.",
                coordinate
                    .OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(item => item.GroupName, StringComparer.Ordinal)
                    .ThenBy(item => item.EntryName, StringComparer.Ordinal)
                    .ToArray()));
        }
        return findings.OrderBy(item => item.Path, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public IReadOnlyList<DuplicateRecord> FindDuplicates(JsonReferenceIndexSnapshot index)
    {
        ArgumentNullException.ThrowIfNull(index, "index");
        return (from @group in index.Entries
                    .Where(entry => entry.ActionName != null)
                    .GroupBy<IndexedJsonEntry, string>(
                    (IndexedJsonEntry entry) => (entry.ActionName ?? "<unknown>") + "\u001f" + Signature(entry.Value),
                    StringComparer.Ordinal)
                where @group.Count() > 1
                where !IsExpectedDirectUnverumMirror(@group)
                select @group).Select(delegate (IGrouping<string, IndexedJsonEntry> group)
            {
                IndexedJsonEntry[] source = group.ToArray();
                JsonReference[] references = source.Select((IndexedJsonEntry item) => new JsonReference(item.Path, item.SourceBucket, item.GroupName, item.EntryName, Target(item.Value) ?? string.Empty, "Exact action", item.ActionName)).ToArray();
                bool sameFile = source.GroupBy(item => item.Path, StringComparer.OrdinalIgnoreCase).Any(file => file.Count() > 1);
                int files = source.Select(item => item.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count();
                return new DuplicateRecord(
                    sameFile ? "HIGH" : "POTENTIAL",
                    sameFile
                        ? $"The same parsed action object appears more than once inside at least one JSON file ({source.Length} indexed copies across {files} file(s))."
                        : $"The same parsed action object appears across {files} files. Exact Direct/Unverum mirrors are excluded from this count; review whether these separate files can be enabled together.",
                    references,
                    sameFile);
            }).ToArray();
    }

    public IReadOnlyList<TransformationReference> BuildTransformMap(JsonReferenceIndexSnapshot index, string characterId)
    {
        ArgumentNullException.ThrowIfNull(index, "index");
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId, "characterId");
        return index.Transformations.Where((TransformationReference item) => item.TargetCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase) || item.ResultingCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase) || (item.SupportCharacterId?.Equals(characterId, StringComparison.OrdinalIgnoreCase) ?? false)).ToArray();
    }

    public IReadOnlyList<ReadinessFinding> Validate(SparkForgeJsonDocument document, string? path = null)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        List<ReadinessFinding> list = new List<ReadinessFinding>();
        List<(string, string, string, string, string)> list2 = new List<(string, string, string, string, string)>();
        if (document.Root["ZeroSparkVersion"] == null)
        {
            list.Add(Error("MISSING_VERSION", "ZeroSparkVersion is missing.", path));
        }
        int value2 = default(int);
        foreach (KeyValuePair<string, JsonNode> item3 in document.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> keyValuePair) => keyValuePair.Key != "ZeroSparkVersion"))
        {
            if (!(item3.Value is JsonObject jsonObject))
            {
                list.Add(Error("GROUP_NOT_OBJECT", "Group '" + item3.Key + "' is not an object.", path, item3.Key));
                continue;
            }
            foreach (KeyValuePair<string, JsonNode> item4 in jsonObject)
            {
                if (!(item4.Value is JsonObject jsonObject2))
                {
                    list.Add(Error("ENTRY_NOT_OBJECT", "Entry '" + item4.Key + "' is not an object.", path, item3.Key, item4.Key));
                    continue;
                }
                ActionSchema actionSchema = FindAction(item4.Key);
                if ((object)actionSchema == null)
                {
                    list.Add(new ReadinessFinding("UNKNOWN_ACTION", FindingSeverity.Warning, "'" + item4.Key + "' is not a documented action. It is preserved unchanged.", path, item3.Key, item4.Key));
                    continue;
                }
                foreach (ActionFieldSchema item5 in actionSchema.Fields.Where((ActionFieldSchema field) => field.Requirement == FieldRequirement.Required))
                {
                    if (!jsonObject2.TryGetPropertyValue(item5.JsonName, out JsonNode jsonNode) || jsonNode == null || (jsonNode is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && string.IsNullOrWhiteSpace(value)))
                    {
                        list.Add(Error("MISSING_REQUIRED_FIELD", item4.Key + " requires " + item5.JsonName + ".", path, item3.Key, item4.Key));
                    }
                }
                foreach (ActionFieldSchema field in actionSchema.Fields)
                {
                    if (jsonObject2.TryGetPropertyValue(field.JsonName, out JsonNode jsonNode2) && jsonNode2 != null && !MatchesType(field.Type, jsonNode2))
                    {
                        list.Add(Error("INCORRECT_FIELD_TYPE", $"{item4.Key}.{field.JsonName} has the wrong JSON type for {field.Type}.", path, item3.Key, item4.Key));
                    }
                }
                if (actionSchema.CanonicalName == "SetAccessory" && item4.Key.StartsWith("SetAccessory", StringComparison.Ordinal))
                {
                    list.Add(new ReadinessFinding("EXPERIMENTAL_ALIAS", FindingSeverity.Warning, "SetAccessory is a modeled spelling variant; the documented loader spelling SetAccesory remains the safer compatibility choice.", path, item3.Key, item4.Key));
                }
                if (actionSchema.CanonicalName == "SetTransformation")
                {
                    string text = Text(jsonObject2["TargetCharacterID"]);
                    if (text != null && text.Length > 0)
                    {
                        string text2 = Text(jsonObject2["ResultingCharacter"]);
                        if (text2 != null && text2.Length > 0)
                        {
                            string item = Text(jsonObject2["SupportCharacter"]);
                            list2.Add((item3.Key, item4.Key, text, text2, item));
                            if (text.Equals(text2, StringComparison.OrdinalIgnoreCase))
                            {
                                list.Add(new ReadinessFinding("SELF_TRANSFORM", FindingSeverity.Warning, "Transformation target and result are the same ID; confirm this intentional override.", path, item3.Key, item4.Key));
                            }
                            bool flag = jsonObject2["SlotNumber"] is JsonValue jsonValue2 && jsonValue2.TryGetValue<int>(out value2);
                            if (flag)
                            {
                                bool flag2 = ((value2 < 0 || value2 > 3) ? true : false);
                                flag = flag2;
                            }
                            if (flag)
                            {
                                list.Add(new ReadinessFinding("UNSUPPORTED_TRANSFORMATION_SLOT", FindingSeverity.Warning, $"SlotNumber {value2} is invalid or unsupported. It is preserved but excluded from normal 0–3 conflict occupancy and recommendations.", path, item3.Key, item4.Key, "Choose a supported slot 0–3 only after reviewing the imported entry."));
                            }
                        }
                    }
                }
                FindPlaceholders(jsonObject2, "$", list, path, item3.Key, item4.Key);
            }
        }
        foreach (var fusion in list2.Where<(string, string, string, string, string)>(((string Group, string Entry, string Target, string Result, string Support) tuple) => !string.IsNullOrWhiteSpace(tuple.Support)))
        {
            if (!list2.Any<(string, string, string, string, string)>(delegate ((string Group, string Entry, string Target, string Result, string Support) tuple)
            {
                if (tuple.Target.Equals(fusion.Item5, StringComparison.OrdinalIgnoreCase))
                {
                    string item2 = tuple.Support;
                    if (item2 != null && item2.Equals(fusion.Item3, StringComparison.OrdinalIgnoreCase))
                    {
                        return tuple.Result.Equals(fusion.Item4, StringComparison.OrdinalIgnoreCase);
                    }
                }
                return false;
            }))
            {
                list.Add(new ReadinessFinding("FUSION_RECIPROCAL_MISSING", FindingSeverity.Warning, $"Fusion-like entry '{fusion.Item2}' has no reciprocal target/support entry with result {fusion.Item4}.", path, fusion.Item1, fusion.Item2, "Use the Reciprocal Fusion builder or inspect whether one-sided behavior is intentional."));
            }
        }
        if (document.Root.Count == 1 && document.Root.ContainsKey("ZeroSparkVersion"))
        {
            list.Add(new ReadinessFinding("EMPTY_SHELL", FindingSeverity.Warning, "The document contains no action groups yet.", path, null, null, "Add at least one verified builder entry before packaging."));
        }
        if (list.All((ReadinessFinding finding) => finding.Severity != FindingSeverity.Error))
        {
            list.Add(new ReadinessFinding("JSON_STRUCTURE_READY", FindingSeverity.Information, "JSON structure and documented required fields passed native validation.", path));
        }
        return list;
    }

    public IReadOnlyList<ReadinessFinding> BuildReadinessReport(SparkForgeJsonDocument? document, JsonReferenceIndexSnapshot? index, IReadOnlyDictionary<string, bool>? dependencies = null)
    {
        List<ReadinessFinding> list = ((document == null) ? new List<ReadinessFinding>
        {
            new ReadinessFinding("NO_PROJECT", FindingSeverity.Warning, "No project is open.", null, null, null, "Open a copied JSON or create a package.")
        } : Validate(document).ToList());
        if ((object)index != null)
        {
            list.Add(new ReadinessFinding(index.IsPartial ? "INDEX_PARTIAL" : "INDEX_READY", index.IsPartial ? FindingSeverity.Warning : FindingSeverity.Information, $"Indexed {index.FilesParsed} of {index.FilesDiscovered} discovered JSON files."));
        }
        if (dependencies != null)
        {
            list.AddRange(from item in dependencies
                          where !item.Value
                          select new ReadinessFinding("OPTIONAL_DEPENDENCY_MISSING", FindingSeverity.Warning, "Optional dependency '" + item.Key + "' is unavailable; only related features are disabled."));
        }
        return list;
    }

    private static string Signature(JsonObject value)
    {
        return Canonical(value).ToJsonString();
    }

    private static string TransformationSignature(JsonReferenceIndexSnapshot index, TransformationReference transformation)
    {
        IndexedJsonEntry? entry = index.Entries.FirstOrDefault(item =>
            item.Path.Equals(transformation.Path, StringComparison.OrdinalIgnoreCase)
            && item.GroupName.Equals(transformation.GroupName, StringComparison.Ordinal)
            && item.EntryName.Equals(transformation.EntryName, StringComparison.Ordinal));
        if (entry != null)
        {
            return Signature(entry.Value);
        }
        return string.Join(
            "\u001f",
            transformation.TargetCharacterId,
            transformation.ResultingCharacterId,
            transformation.SupportCharacterId ?? string.Empty,
            transformation.Panel?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            transformation.Slot?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            transformation.AnimationSelection?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
            transformation.DonorPart1 ?? string.Empty,
            transformation.DonorPart2 ?? string.Empty);
    }

    private static bool IsExpectedDirectUnverumMirror(IGrouping<string, IndexedJsonEntry> group)
    {
        IndexedJsonEntry[] entries = group.ToArray();
        string[] buckets = entries
            .Select(item => item.SourceBucket)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        return buckets.Length == 2
            && buckets.Contains("Direct", StringComparer.OrdinalIgnoreCase)
            && buckets.Contains("Unverum", StringComparer.OrdinalIgnoreCase)
            && entries.GroupBy(item => item.SourceBucket, StringComparer.OrdinalIgnoreCase).All(bucket => bucket.Count() == 1)
            && entries.Select(item => Path.GetFileName(item.Path)).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 1;
    }

    private static JsonNode Canonical(JsonNode node)
    {
        if (node is JsonObject source)
        {
            JsonObject jsonObject = new JsonObject();
            {
                foreach (KeyValuePair<string, JsonNode> item in source.OrderBy<KeyValuePair<string, JsonNode>, string>((KeyValuePair<string, JsonNode> item) => item.Key, StringComparer.Ordinal))
                {
                    jsonObject[item.Key] = ((item.Value == null) ? null : Canonical(item.Value));
                }
                return jsonObject;
            }
        }
        if (node is JsonArray source2)
        {
            return new JsonArray(source2.Select((JsonNode item) => (item != null) ? Canonical(item) : null).ToArray());
        }
        return node.DeepClone();
    }

    private static string? Target(JsonObject value)
    {
        if (!(value["TargetCharacterID"] is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value2))
        {
            return null;
        }
        return value2;
    }

    private static string? Text(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value))
        {
            return null;
        }
        return value;
    }

    private static bool MatchesType(JsonFieldType type, JsonNode value)
    {
        int value3;
        switch (type)
        {
            case JsonFieldType.Boolean:
                {
                    bool value5;
                    return value is JsonValue jsonValue3 && jsonValue3.TryGetValue<bool>(out value5);
                }
            case JsonFieldType.WholeNumber:
                {
                    long value4;
                    return value is JsonValue jsonValue2 && (jsonValue2.TryGetValue<int>(out value3) || jsonValue2.TryGetValue<long>(out value4));
                }
            case JsonFieldType.DecimalNumber:
                {
                    decimal value6;
                    double value7;
                    return value is JsonValue jsonValue4 && (jsonValue4.TryGetValue<decimal>(out value6) || jsonValue4.TryGetValue<double>(out value7) || jsonValue4.TryGetValue<int>(out value3));
                }
            case JsonFieldType.CharacterIdArray:
            case JsonFieldType.StringArray:
            case JsonFieldType.AssetPathArray:
                return value is JsonArray;
            default:
                {
                    string value2;
                    return value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out value2);
                }
        }
    }

    private static ActionSchema? FindAction(string entryName)
    {
        return ZeroSparkActionSchemas.All.FirstOrDefault((ActionSchema schema) => schema.AcceptedJsonNames.Any((string name) => entryName.Equals(name, StringComparison.Ordinal) || entryName.StartsWith(name + "(", StringComparison.Ordinal) || entryName.StartsWith(name + "[", StringComparison.Ordinal)));
    }

    private static ReadinessFinding Error(string code, string message, string? path, string? group = null, string? entry = null)
    {
        return new ReadinessFinding(code, FindingSeverity.Error, message, path, group, entry);
    }

    private static void FindPlaceholders(JsonNode node, string nodePath, List<ReadinessFinding> findings, string? path, string group, string entry)
    {
        if (node is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && value.StartsWith("INPUT_", StringComparison.OrdinalIgnoreCase))
        {
            findings.Add(Error("UNRESOLVED_PLACEHOLDER", "Unresolved template placeholder at " + nodePath + ": " + value, path, group, entry));
            return;
        }
        if (node is JsonObject jsonObject)
        {
            {
                foreach (KeyValuePair<string, JsonNode> item in jsonObject)
                {
                    if (item.Value != null)
                    {
                        FindPlaceholders(item.Value, nodePath + "." + item.Key, findings, path, group, entry);
                    }
                }
                return;
            }
        }
        if (!(node is JsonArray jsonArray))
        {
            return;
        }
        for (int i = 0; i < jsonArray.Count; i++)
        {
            if (jsonArray[i] != null)
            {
                FindPlaceholders(jsonArray[i], $"{nodePath}[{i}]", findings, path, group, entry);
            }
        }
    }
}
