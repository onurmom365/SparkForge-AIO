using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using SparkForge.Core.Json;
using SparkForge.Core.Schemas;

namespace SparkForge.Core.Projects;

public sealed class ProjectDocumentInspector
{
    private static readonly JsonSerializerOptions DisplayOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly IJsonDocumentService documentService;

    private readonly Dictionary<string, string> recognizedActions;

    public ProjectDocumentInspector(IJsonDocumentService documentService)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        recognizedActions = ZeroSparkActionSchemas.All.SelectMany((ActionSchema schema) => schema.AcceptedJsonNames.Select((string name) => (name: name, CanonicalName: schema.CanonicalName))).ToDictionary<(string, string), string, string>(((string name, string CanonicalName) item) => item.name, ((string name, string CanonicalName) item) => item.CanonicalName, StringComparer.Ordinal);
    }

    public ProjectDocumentSummary BuildSummary(SparkForgeJsonDocument document, string path, ProjectSourceMode sourceMode)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        int num = 0;
        int num2 = 0;
        int num3 = 0;
        foreach (KeyValuePair<string, JsonNode> item in document.Root)
        {
            if (string.Equals(item.Key, "ZeroSparkVersion", StringComparison.Ordinal))
            {
                continue;
            }
            num++;
            if (!(item.Value is JsonObject jsonObject))
            {
                num3++;
                continue;
            }
            foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
            {
                if (TryRecognizeAction(item2.Key, out string _))
                {
                    num2++;
                }
                else
                {
                    num3++;
                }
            }
        }
        JsonNode jsonNode;
        string zeroSparkVersion = ((!document.Root.TryGetPropertyValue("ZeroSparkVersion", out jsonNode)) ? "missing" : (jsonNode?.ToJsonString() ?? "null"));
        string fullPath = Path.GetFullPath(path);
        return new ProjectDocumentSummary(Path.GetFileName(fullPath), fullPath, document.CharacterEncoding, zeroSparkVersion, num, num2, num3, documentService.IsEmptyShell(document), sourceMode);
    }

    public IReadOnlyList<ProjectJsonNode> BuildTree(SparkForgeJsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        List<ProjectJsonNode> list = new List<ProjectJsonNode>();
        foreach (KeyValuePair<string, JsonNode> item in document.Root)
        {
            if (string.Equals(item.Key, "ZeroSparkVersion", StringComparison.Ordinal))
            {
                continue;
            }
            List<ProjectJsonNode> list2 = new List<ProjectJsonNode>();
            if (item.Value is JsonObject jsonObject)
            {
                foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
                {
                    string canonicalName;
                    bool flag = TryRecognizeAction(item2.Key, out canonicalName);
                    list2.Add(new ProjectJsonNode(new JsonNodeAddress(item.Key, item2.Key), flag ? (item2.Key + "  [" + canonicalName + "]") : (item2.Key + "  [unknown]"), ProjectJsonNodeKind.Entry, flag, canonicalName, Array.Empty<ProjectJsonNode>()));
                }
            }
            list.Add(new ProjectJsonNode(new JsonNodeAddress(item.Key), (item.Value is JsonObject) ? item.Key : (item.Key + "  [non-object group]"), ProjectJsonNodeKind.Group, IsRecognizedAction: false, null, list2));
        }
        return list;
    }

    public static bool TryGetNode(SparkForgeJsonDocument document, JsonNodeAddress address, out JsonNode? node)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentNullException.ThrowIfNull(address, "address");
        if (!document.Root.TryGetPropertyValue(address.GroupName, out JsonNode jsonNode))
        {
            node = null;
            return false;
        }
        if (address.IsGroup)
        {
            node = jsonNode;
            return true;
        }
        if (!(jsonNode is JsonObject jsonObject) || !jsonObject.TryGetPropertyValue(address.EntryName, out node))
        {
            node = null;
            return false;
        }
        return true;
    }

    public static string FormatNode(JsonNode? node)
    {
        return node?.ToJsonString(DisplayOptions) ?? "null";
    }

    public bool TryRecognizeAction(string entryName, out string? canonicalName)
    {
        ArgumentNullException.ThrowIfNull(entryName, "entryName");
        int num = entryName.IndexOf('(');
        int num2 = entryName.IndexOf('[');
        int num3 = ((num < 0) ? num2 : ((num2 < 0) ? num : Math.Min(num, num2)));
        string key = ((num3 >= 0) ? entryName.Substring(0, num3) : entryName);
        if (recognizedActions.TryGetValue(key, out string value))
        {
            canonicalName = value;
            return true;
        }
        canonicalName = null;
        return false;
    }
}
