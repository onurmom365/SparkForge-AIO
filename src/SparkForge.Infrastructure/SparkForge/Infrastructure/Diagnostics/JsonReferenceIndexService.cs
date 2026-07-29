using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Schemas;

namespace SparkForge.Infrastructure.Diagnostics;

public sealed class JsonReferenceIndexService : IJsonReferenceIndexService
{
    private sealed record DiscoveredFile(string Path, string SourceBucket);

    private static readonly string[] RevertKeywords = new string[10] { "revert", "down", "transformdown", "powerdown", "tobase", "base", "return", "back", "backward", "backwards" };

    private readonly IJsonDocumentService documents;

    public JsonReferenceIndexService(IJsonDocumentService documents)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
    }

    public async Task<JsonReferenceIndexSnapshot> ScanAsync(IReadOnlyList<JsonScanRoot> roots, IProgress<JsonIndexProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(roots, "roots");
        ConcurrentQueue<string> warnings = new ConcurrentQueue<string>();
        ConcurrentBag<IndexedJsonEntry> entries = new ConcurrentBag<IndexedJsonEntry>();
        ConcurrentBag<JsonReference> references = new ConcurrentBag<JsonReference>();
        ConcurrentBag<TransformationReference> transformations = new ConcurrentBag<TransformationReference>();
        List<DiscoveredFile> files = Discover(roots, warnings, cancellationToken);
        int parsed = 0;
        int completed = 0;
        progress?.Report(new JsonIndexProgress("Discovering JSON", 0, files.Count));
        await Parallel.ForEachAsync(files, new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = 4
        }, delegate (DiscoveredFile file, CancellationToken token)
        {
            try
            {
                token.ThrowIfCancellationRequested();
                Parse(file, entries, references, transformations);
                Interlocked.Increment(ref parsed);
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                bool ignoredNonZeroSparkRoot = ex is JsonDocumentFormatException
                    && ex.Message.Contains("root must be a JSON object", StringComparison.OrdinalIgnoreCase);
                if (ignoredNonZeroSparkRoot)
                {
                    Interlocked.Increment(ref parsed);
                }
                else
                {
                    warnings.Enqueue(file.Path + ": " + ex.Message);
                }
            }
            finally
            {
                int num = Interlocked.Increment(ref completed);
                if (num == files.Count || num % 25 == 0)
                {
                    progress?.Report(new JsonIndexProgress("Parsing JSON", num, files.Count, file.Path));
                }
            }
            return ValueTask.CompletedTask;
        }).ConfigureAwait(continueOnCapturedContext: false);
        return new JsonReferenceIndexSnapshot(entries.OrderBy<IndexedJsonEntry, string>((IndexedJsonEntry item) => item.Path, StringComparer.OrdinalIgnoreCase).ThenBy<IndexedJsonEntry, string>((IndexedJsonEntry item) => item.GroupName, StringComparer.Ordinal).ThenBy<IndexedJsonEntry, string>((IndexedJsonEntry item) => item.EntryName, StringComparer.Ordinal)
            .ToArray(), references.OrderBy<JsonReference, string>((JsonReference item) => item.CharacterId, StringComparer.OrdinalIgnoreCase).ThenBy<JsonReference, string>((JsonReference item) => item.Path, StringComparer.OrdinalIgnoreCase).ToArray(), transformations.OrderBy<TransformationReference, string>((TransformationReference item) => item.TargetCharacterId, StringComparer.OrdinalIgnoreCase).ThenBy((TransformationReference item) => item.Panel).ThenBy((TransformationReference item) => item.Slot)
            .ToArray(), warnings.ToArray(), files.Count, parsed, DateTimeOffset.UtcNow, parsed != files.Count);
        void Parse(DiscoveredFile file, ConcurrentBag<IndexedJsonEntry> targetEntries, ConcurrentBag<JsonReference> targetReferences, ConcurrentBag<TransformationReference> targetTransformations)
        {
            SparkForgeJsonDocument document = documents.Load(File.ReadAllBytes(file.Path));
            if (document.Root["ZeroSparkVersion"] == null)
            {
                return;
            }
            foreach (KeyValuePair<string, JsonNode> item in document.Root)
            {
                if (!(item.Key == "ZeroSparkVersion") && item.Value is JsonObject jsonObject)
                {
                    foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
                    {
                        if (item2.Value is JsonObject jsonObject2)
                        {
                            ActionSchema actionSchema = FindAction(item2.Key);
                            targetEntries.Add(new IndexedJsonEntry(file.Path, file.SourceBucket, item.Key, item2.Key, actionSchema?.CanonicalName, (JsonObject)jsonObject2.DeepClone()));
                            if ((object)actionSchema != null)
                            {
                                AddReferences(file, item.Key, item2.Key, actionSchema, jsonObject2, targetReferences);
                            }
                            if (actionSchema?.CanonicalName == "SetTransformation")
                            {
                                string text = String(jsonObject2, "TargetCharacterID");
                                if (text != null && text.Length > 0)
                                {
                                    string text2 = String(jsonObject2, "ResultingCharacter");
                                    if (text2 != null && text2.Length > 0)
                                    {
                                        bool flag = IsRevertLike(item2.Key, jsonObject2);
                                        targetTransformations.Add(new TransformationReference(file.Path, file.SourceBucket, item.Key, item2.Key, text, text2, String(jsonObject2, "SupportCharacter"), Integer(jsonObject2, "Panel"), Integer(jsonObject2, "SlotNumber"), flag, Integer(jsonObject2, "ConsumeBlastStock"), Decimal(jsonObject2, "HPRecovery"), Integer(jsonObject2, "SelectAnimationToCopy"), String(jsonObject2, "CopyPart1TransformationAnimationFrom"), String(jsonObject2, "CopyPart2TransformationAnimationFrom"), flag ? "Likely revert/down (heuristic)" : "Likely outbound/up (heuristic)"));
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    public IReadOnlyList<JsonReference> FindReferences(JsonReferenceIndexSnapshot index, string characterId)
    {
        ArgumentNullException.ThrowIfNull(index, "index");
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId, "characterId");
        return index.References.Where((JsonReference reference) => reference.CharacterId.Equals(characterId.Trim(), StringComparison.OrdinalIgnoreCase)).ToArray();
    }

    private static List<DiscoveredFile> Discover(IReadOnlyList<JsonScanRoot> roots, ConcurrentQueue<string> warnings, CancellationToken cancellationToken)
    {
        Dictionary<string, DiscoveredFile> dictionary = new Dictionary<string, DiscoveredFile>(StringComparer.OrdinalIgnoreCase);
        foreach (JsonScanRoot root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(root.Path) || !Directory.Exists(root.Path))
            {
                warnings.Enqueue(root.SourceBucket + ": configured scan root is unavailable: " + root.Path);
                continue;
            }
            try
            {
                foreach (string item in Directory.EnumerateFiles(root.Path, "*.json", SearchOption.AllDirectories))
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    string fileName = Path.GetFileName(item);
                    if (!fileName.Equals("mod.json", StringComparison.OrdinalIgnoreCase) && !fileName.Equals("JsonFiles.json", StringComparison.OrdinalIgnoreCase))
                    {
                        dictionary.TryAdd(Path.GetFullPath(item), new DiscoveredFile(Path.GetFullPath(item), root.SourceBucket));
                    }
                }
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
                warnings.Enqueue(root.SourceBucket + ": " + ex.Message);
            }
        }
        return dictionary.Values.ToList();
    }

    private static ActionSchema? FindAction(string entryName)
    {
        return ZeroSparkActionSchemas.All.FirstOrDefault((ActionSchema schema) => schema.AcceptedJsonNames.Any((string name) => entryName.Equals(name, StringComparison.Ordinal) || entryName.StartsWith(name + "(", StringComparison.Ordinal) || entryName.StartsWith(name + "[", StringComparison.Ordinal)));
    }

    private static void AddReferences(DiscoveredFile file, string group, string entry, ActionSchema schema, JsonObject value, ConcurrentBag<JsonReference> references)
    {
        foreach (ActionFieldSchema item in schema.Fields.Where((ActionFieldSchema actionFieldSchema) => actionFieldSchema.CharacterPickerApplicable))
        {
            ActionFieldSchema field = item;
            if (!value.TryGetPropertyValue(field.JsonName, out JsonNode jsonNode) || jsonNode == null)
            {
                continue;
            }
            if (jsonNode is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value2) && !string.IsNullOrWhiteSpace(value2))
            {
                references.Add(Reference(value2));
            }
            else
            {
                if (!(jsonNode is JsonArray source))
                {
                    continue;
                }
                foreach (JsonValue item2 in source.OfType<JsonValue>())
                {
                    if (item2.TryGetValue<string>(out value2) && !string.IsNullOrWhiteSpace(value2))
                    {
                        references.Add(Reference(value2));
                    }
                }
            }
            JsonReference Reference(string characterId)
            {
                return new JsonReference(file.Path, file.SourceBucket, group, entry, characterId, Role(field.JsonName), schema.CanonicalName);
            }
        }
    }

    private static string Role(string fieldName)
    {
        switch (fieldName)
        {
            case "TargetCharacterID":
                return "Target";
            case "NewCharacterID":
                return "Created";
            case "ResultingCharacter":
                return "Result";
            case "SupportCharacter1":
            case "SupportCharacter2":
            case "SupportCharacter":
                return "Support";
            case "BaseCharacterID":
                return "Base";
            case "SourceCharacterID":
                return "Source";
            case "CopyPart1TransformationAnimationFrom":
            case "CopyPart2TransformationAnimationFrom":
                return "Animation donor";
            default:
                if (fieldName.StartsWith("Copy", StringComparison.Ordinal))
                {
                    return "Copy source";
                }
                return "Referenced";
        }
    }

    private static string? String(JsonObject value, string name)
    {
        if (!(value[name] is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value2))
        {
            return null;
        }
        return value2;
    }

    private static int? Integer(JsonObject value, string name)
    {
        if (!(value[name] is JsonValue jsonValue))
        {
            return null;
        }
        if (!jsonValue.TryGetValue<int>(out var value2))
        {
            return null;
        }
        return value2;
    }

    private static decimal? Decimal(JsonObject value, string name)
    {
        if (!(value[name] is JsonValue jsonValue))
        {
            return null;
        }
        if (jsonValue.TryGetValue<decimal>(out var value2))
        {
            return value2;
        }
        if (!jsonValue.TryGetValue<double>(out var value3))
        {
            return null;
        }
        return Convert.ToDecimal(value3);
    }

    private static bool IsRevertLike(string entryName, JsonObject value)
    {
        string normalized = entryName.ToLowerInvariant();
        if (RevertKeywords.Any((string keyword) => normalized.Contains(keyword, StringComparison.Ordinal)))
        {
            return true;
        }
        switch (Integer(value, "SelectAnimationToCopy"))
        {
            case 1:
            case 3:
            case 5:
            case 7:
                return true;
            default:
                return false;
        }
    }
}
