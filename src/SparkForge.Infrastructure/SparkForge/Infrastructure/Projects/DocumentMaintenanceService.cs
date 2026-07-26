using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Schemas;

namespace SparkForge.Infrastructure.Projects;

public sealed class DocumentMaintenanceService : IDocumentMaintenanceService
{
    private readonly IJsonDocumentService documents;

    public DocumentMaintenanceService(IJsonDocumentService documents)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
    }

    public DocumentMutationPreview PreviewRemoveExactDuplicate(SparkForgeJsonDocument document, JsonEntryAddress removeAddress)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentNullException.ThrowIfNull(removeAddress, "removeAddress");
        SparkForgeJsonDocument sparkForgeJsonDocument = Clone(document);
        if (removeAddress.EntryName == null || !(sparkForgeJsonDocument.Root[removeAddress.GroupName] is JsonObject jsonObject) || !jsonObject.TryGetPropertyValue(removeAddress.EntryName, out JsonNode jsonNode) || jsonNode == null)
        {
            return Invalid("Remove exact duplicate", document, sparkForgeJsonDocument, "The selected entry does not exist.");
        }
        string signature = Canonical(jsonNode).ToJsonString();
        if ((from item in sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Value is JsonObject).SelectMany((KeyValuePair<string, JsonNode> item) => ((JsonObject)item.Value).Select<KeyValuePair<string, JsonNode>, (string Group, KeyValuePair<string, JsonNode> Entry)>((KeyValuePair<string, JsonNode> entry) => (Group: item.Key, Entry: entry)))
             where item.Entry.Value != null && Canonical(item.Entry.Value).ToJsonString() == signature
             select item).ToArray().Length < 2)
        {
            return Invalid("Remove exact duplicate", document, sparkForgeJsonDocument, "No semantically exact duplicate exists; likely duplicates are never auto-removed.");
        }
        jsonObject.Remove(removeAddress.EntryName);
        return new DocumentMutationPreview("Remove exact duplicate", Clone(document), sparkForgeJsonDocument, new global::_003C_003Ez__ReadOnlySingleElementList<JsonEntryAddress>(removeAddress), new global::_003C_003Ez__ReadOnlySingleElementList<string>("The change is in memory only. Saving through the project pipeline creates and verifies a backup."), IsValid: true);
    }

    public DocumentMutationPreview PreviewRetarget(SparkForgeJsonDocument document, string oldCharacterId, string newCharacterId, IReadOnlyList<string>? roles = null)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentException.ThrowIfNullOrWhiteSpace(oldCharacterId, "oldCharacterId");
        ArgumentException.ThrowIfNullOrWhiteSpace(newCharacterId, "newCharacterId");
        HashSet<string> hashSet = (roles ?? new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "TargetCharacterID", "ResultingCharacter", "SupportCharacter" })).ToHashSet<string>(StringComparer.Ordinal);
        SparkForgeJsonDocument sparkForgeJsonDocument = Clone(document);
        List<JsonEntryAddress> list = new List<JsonEntryAddress>();
        foreach (KeyValuePair<string, JsonNode> item in sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Value is JsonObject && item.Key != "ZeroSparkVersion"))
        {
            foreach (KeyValuePair<string, JsonNode> item2 in (JsonObject)item.Value)
            {
                if (!(item2.Value is JsonObject jsonObject))
                {
                    continue;
                }
                bool flag = false;
                foreach (string item3 in hashSet)
                {
                    if (jsonObject[item3] is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && value.Equals(oldCharacterId, StringComparison.OrdinalIgnoreCase))
                    {
                        jsonObject[item3] = newCharacterId;
                        flag = true;
                    }
                }
                if (flag)
                {
                    list.Add(new JsonEntryAddress(item.Key, item2.Key));
                }
            }
        }
        SparkForgeJsonDocument before = Clone(document);
        IReadOnlyList<string> warnings;
        if (list.Count != 0)
        {
            IReadOnlyList<string> readOnlyList = Array.Empty<string>();
            warnings = readOnlyList;
        }
        else
        {
            IReadOnlyList<string> readOnlyList = new global::_003C_003Ez__ReadOnlySingleElementList<string>("No exact documented role matched the requested ID.");
            warnings = readOnlyList;
        }
        return new DocumentMutationPreview("Scoped transform/fusion retarget", before, sparkForgeJsonDocument, list, warnings, list.Count > 0);
    }

    public DocumentMutationPreview PreviewCleanAssetPaths(SparkForgeJsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        HashSet<string> hashSet = (from field in ZeroSparkActionSchemas.All.SelectMany((ActionSchema schema) => schema.Fields).Where(delegate (ActionFieldSchema field)
            {
                JsonFieldType type = field.Type;
                return (type == JsonFieldType.AssetPath || type == JsonFieldType.AssetPathArray) ? true : false;
            })
                                   select field.JsonName).ToHashSet<string>(StringComparer.Ordinal);
        SparkForgeJsonDocument sparkForgeJsonDocument = Clone(document);
        List<JsonEntryAddress> list = new List<JsonEntryAddress>();
        foreach (KeyValuePair<string, JsonNode> item in sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Value is JsonObject && item.Key != "ZeroSparkVersion"))
        {
            foreach (KeyValuePair<string, JsonNode> item2 in (JsonObject)item.Value)
            {
                if (!(item2.Value is JsonObject jsonObject))
                {
                    continue;
                }
                bool flag = false;
                foreach (string item3 in hashSet)
                {
                    if (jsonObject[item3] is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value))
                    {
                        string text = Clean(value);
                        if (text != value)
                        {
                            jsonObject[item3] = text;
                            flag = true;
                        }
                    }
                    else
                    {
                        if (!(jsonObject[item3] is JsonArray jsonArray))
                        {
                            continue;
                        }
                        for (int num = 0; num < jsonArray.Count; num++)
                        {
                            if (jsonArray[num] is JsonValue jsonValue2 && jsonValue2.TryGetValue<string>(out value))
                            {
                                string text2 = Clean(value);
                                if (text2 != value)
                                {
                                    jsonArray[num] = text2;
                                    flag = true;
                                }
                            }
                        }
                    }
                }
                if (flag)
                {
                    list.Add(new JsonEntryAddress(item.Key, item2.Key));
                }
            }
        }
        return new DocumentMutationPreview("Clean documented asset paths", Clone(document), sparkForgeJsonDocument, list, new global::_003C_003Ez__ReadOnlySingleElementList<string>("Only documented asset-path fields are normalized; unknown fields are preserved."), list.Count > 0);
    }

    public void Apply(SparkForgeJsonDocument document, DocumentMutationPreview preview)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentNullException.ThrowIfNull(preview, "preview");
        if (!preview.IsValid || !JsonSemanticComparer.AreEquivalent(document.Root, preview.Before.Root))
        {
            throw new InvalidOperationException("The mutation preview is invalid or the document changed after preview.");
        }
        document.Root.Clear();
        foreach (KeyValuePair<string, JsonNode> item in preview.After.Root)
        {
            document.Root[item.Key] = item.Value?.DeepClone();
        }
    }

    private SparkForgeJsonDocument Clone(SparkForgeJsonDocument document)
    {
        return documents.Load(documents.Serialize(document));
    }

    private static DocumentMutationPreview Invalid(string operation, SparkForgeJsonDocument before, SparkForgeJsonDocument after, string warning)
    {
        return new DocumentMutationPreview(operation, before, after, Array.Empty<JsonEntryAddress>(), new global::_003C_003Ez__ReadOnlySingleElementList<string>(warning), IsValid: false);
    }

    private static string Clean(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !path.Contains("Game", StringComparison.OrdinalIgnoreCase))
        {
            return path;
        }
        string text = path.Trim().Replace('\\', '/');
        while (text.Contains("//", StringComparison.Ordinal))
        {
            text = text.Replace("//", "/", StringComparison.Ordinal);
        }
        return text;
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
}
