using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;

namespace SparkForge.Infrastructure.Builders;

public sealed class TransformationGraphService : ITransformationGraphService
{
    private static readonly JsonSerializerOptions PreviewOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private static readonly HashSet<string> KnownFields = new HashSet<string>
    {
        "TargetCharacterID", "AddTransformationInsteadOfReplace", "SlotNumber", "Panel", "SelectAnimationToCopy", "CopyPart1TransformationAnimationFrom", "CopyPart2TransformationAnimationFrom", "AnimationSlotToOverwrite", "SupportCharacter", "ResultingCharacter",
        "ConsumeBlastStock", "HPRecovery", "KeepCostumeFlg"
    };

    private readonly IJsonDocumentService documents;

    public TransformationGraphService(IJsonDocumentService documents)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
    }

    public TransformationGraphDocument Create()
    {
        return new TransformationGraphDocument(documents.CreateNew());
    }

    public TransformationGraphDocument Import(SparkForgeJsonDocument document, string sourcePath, IReadOnlyList<CharacterRecord>? catalog = null)
    {
        ArgumentNullException.ThrowIfNull(document, "document");
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath, "sourcePath");
        SparkForgeJsonDocument sparkForgeJsonDocument = Clone(document);
        TransformationGraphDocument transformationGraphDocument = new TransformationGraphDocument(sparkForgeJsonDocument, Path.GetFullPath(sourcePath), sparkForgeJsonDocument.Root.ToJsonString());
        Dictionary<string, CharacterRecord> catalog2 = (catalog ?? Array.Empty<CharacterRecord>()).ToDictionary<CharacterRecord, string>((CharacterRecord item) => item.Id, StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, JsonNode> item in sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Key != "ZeroSparkVersion"))
        {
            if (!(item.Value is JsonObject jsonObject))
            {
                continue;
            }
            foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
            {
                if (!item2.Key.StartsWith("SetTransformation", StringComparison.Ordinal))
                {
                    continue;
                }
                if (item2.Value is JsonObject jsonObject2)
                {
                    string text = Text(jsonObject2["TargetCharacterID"]);
                    if (text != null && text.Length > 0)
                    {
                        string text2 = Text(jsonObject2["ResultingCharacter"]);
                        if (text2 != null && text2.Length > 0)
                        {
                            AddNodeIfMissing(transformationGraphDocument, Character(text, catalog2));
                            AddNodeIfMissing(transformationGraphDocument, Character(text2, catalog2));
                            List<string> list = MappingWarnings(jsonObject2);
                            JsonObject jsonObject3 = new JsonObject();
                            foreach (KeyValuePair<string, JsonNode> item3 in jsonObject2.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => !KnownFields.Contains(item.Key)))
                            {
                                jsonObject3[item3.Key] = item3.Value?.DeepClone();
                            }
                            transformationGraphDocument.Edges.Add(new TransformationGraphEdge
                            {
                                SourceNodeId = text,
                                ResultNodeId = text2,
                                SupportCharacterId = Text(jsonObject2["SupportCharacter"]),
                                Panel = Integer(jsonObject2["Panel"]).GetValueOrDefault(),
                                Slot = Integer(jsonObject2["SlotNumber"]).GetValueOrDefault(),
                                AnimationSelection = Integer(jsonObject2["SelectAnimationToCopy"]).GetValueOrDefault(),
                                DonorPart1 = Text(jsonObject2["CopyPart1TransformationAnimationFrom"]),
                                DonorPart2 = Text(jsonObject2["CopyPart2TransformationAnimationFrom"]),
                                OverwriteSlot = Integer(jsonObject2["AnimationSlotToOverwrite"]),
                                BlastStockCost = Integer(jsonObject2["ConsumeBlastStock"]),
                                HpRecovery = Decimal(jsonObject2["HPRecovery"]),
                                AddTransformation = (Boolean(jsonObject2["AddTransformationInsteadOfReplace"]) == true),
                                KeepCostume = (Boolean(jsonObject2["KeepCostumeFlg"]) == true),
                                GroupName = item.Key,
                                EntryName = item2.Key,
                                OriginalPath = Path.GetFullPath(sourcePath),
                                OriginalGroupName = item.Key,
                                OriginalEntryName = item2.Key,
                                OriginalValue = (JsonObject)jsonObject2.DeepClone(),
                                UnknownPreservedFields = jsonObject3,
                                MappingStatus = ((list.Count != 0) ? GraphMappingStatus.MappedWithWarnings : GraphMappingStatus.Mapped),
                                MappingWarnings = list,
                                IsDirty = false
                            });
                            continue;
                        }
                    }
                }
                transformationGraphDocument.UnmappedEntries.Add(new UnmappedGraphEntry(item.Key, item2.Key, item2.Value?.DeepClone(), GraphMappingStatus.Malformed, "The SetTransformation entry is not an object or is missing target/result IDs."));
            }
        }
        AutoLayout(transformationGraphDocument);
        return transformationGraphDocument;
    }

    public TransformationGraphNode AddNode(TransformationGraphDocument graph, CharacterRecord character, double x = 0.0, double y = 0.0)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        ArgumentNullException.ThrowIfNull(character, "character");
        TransformationGraphNode transformationGraphNode = graph.Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase));
        if (transformationGraphNode != null)
        {
            return transformationGraphNode;
        }
        TransformationGraphNode transformationGraphNode2 = new TransformationGraphNode(character.Id, character, x, y);
        graph.Nodes.Add(transformationGraphNode2);
        return transformationGraphNode2;
    }

    public TransformationGraphNode ReplaceNodeCharacter(TransformationGraphDocument graph, string nodeId, CharacterRecord character)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId, "nodeId");
        ArgumentNullException.ThrowIfNull(character, "character");
        TransformationGraphNode node = graph.Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(nodeId, StringComparison.OrdinalIgnoreCase)) ?? throw new KeyNotFoundException("Graph node '" + nodeId + "' does not exist.");
        if (!node.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase) && graph.Nodes.Any((TransformationGraphNode item) => item != node && item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("The graph already contains '" + character.Id + "'.");
        }
        string previousId = node.Id;
        node.Id = character.Id;
        node.Character = character;
        foreach (TransformationGraphEdge item in graph.Edges.Where((TransformationGraphEdge item) => item.SourceNodeId.Equals(previousId, StringComparison.OrdinalIgnoreCase) || item.ResultNodeId.Equals(previousId, StringComparison.OrdinalIgnoreCase)))
        {
            if (item.SourceNodeId.Equals(previousId, StringComparison.OrdinalIgnoreCase))
            {
                item.SourceNodeId = character.Id;
            }
            if (item.ResultNodeId.Equals(previousId, StringComparison.OrdinalIgnoreCase))
            {
                item.ResultNodeId = character.Id;
            }
            item.IsDirty = true;
        }
        return node;
    }

    public TransformationGraphEdge Connect(TransformationGraphDocument graph, string sourceNodeId, string resultNodeId)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        EnsureNode(graph, sourceNodeId);
        EnsureNode(graph, resultNodeId);
        TransformationGraphEdge transformationGraphEdge = new TransformationGraphEdge
        {
            SourceNodeId = sourceNodeId,
            ResultNodeId = resultNodeId,
            Panel = 0,
            Slot = 0,
            AnimationSelection = 0,
            OverwriteSlot = 0,
            BlastStockCost = 1,
            HpRecovery = 10000m,
            EntryName = UniqueEntryName(graph, $"SetTransformation({sourceNodeId}_to_{resultNodeId})")
        };
        graph.Edges.Add(transformationGraphEdge);
        return transformationGraphEdge;
    }

    public TransformationGraphEdge DuplicateEdge(TransformationGraphDocument graph, string edgeId)
    {
        TransformationGraphEdge transformationGraphEdge = FindEdge(graph, edgeId);
        TransformationGraphEdge transformationGraphEdge2 = CopyEdge(transformationGraphEdge, transformationGraphEdge.SourceNodeId, transformationGraphEdge.ResultNodeId);
        transformationGraphEdge2.EntryName = UniqueEntryName(graph, transformationGraphEdge.EntryName + " Copy");
        graph.Edges.Add(transformationGraphEdge2);
        return transformationGraphEdge2;
    }

    public TransformationGraphEdge ReverseEdge(TransformationGraphDocument graph, string edgeId)
    {
        TransformationGraphEdge transformationGraphEdge = FindEdge(graph, edgeId);
        TransformationGraphEdge transformationGraphEdge2 = CopyEdge(transformationGraphEdge, transformationGraphEdge.ResultNodeId, transformationGraphEdge.SourceNodeId);
        transformationGraphEdge2.EntryName = UniqueEntryName(graph, $"SetTransformation({transformationGraphEdge2.SourceNodeId}_to_{transformationGraphEdge2.ResultNodeId})");
        graph.Edges.Add(transformationGraphEdge2);
        return transformationGraphEdge2;
    }

    public TransformationGraphEdge AddRevertToBase(TransformationGraphDocument graph, string sourceNodeId, string baseNodeId)
    {
        TransformationGraphEdge transformationGraphEdge = Connect(graph, sourceNodeId, baseNodeId);
        transformationGraphEdge.AnimationSelection = 3;
        transformationGraphEdge.OverwriteSlot = 3;
        transformationGraphEdge.BlastStockCost = 0;
        transformationGraphEdge.EntryName = UniqueEntryName(graph, $"SetTransformation(Revert_{sourceNodeId}_to_{baseNodeId})", transformationGraphEdge.Id);
        return transformationGraphEdge;
    }

    public bool DeleteEdge(TransformationGraphDocument graph, string edgeId)
    {
        TransformationGraphEdge transformationGraphEdge = graph.Edges.FirstOrDefault((TransformationGraphEdge item) => item.Id == edgeId);
        if (transformationGraphEdge == null)
        {
            return false;
        }
        if (transformationGraphEdge.OriginalValue != null)
        {
            transformationGraphEdge.IsRemoved = true;
            transformationGraphEdge.IsDirty = true;
        }
        else
        {
            graph.Edges.Remove(transformationGraphEdge);
        }
        return true;
    }

    public bool DeleteUnusedNode(TransformationGraphDocument graph, string nodeId)
    {
        if (graph.Edges.Any((TransformationGraphEdge item) => !item.IsRemoved && (item.SourceNodeId.Equals(nodeId, StringComparison.OrdinalIgnoreCase) || item.ResultNodeId.Equals(nodeId, StringComparison.OrdinalIgnoreCase))))
        {
            return false;
        }
        TransformationGraphNode transformationGraphNode = graph.Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(nodeId, StringComparison.OrdinalIgnoreCase));
        if (transformationGraphNode != null)
        {
            return graph.Nodes.Remove(transformationGraphNode);
        }
        return false;
    }

    public void AutoLayout(TransformationGraphDocument graph)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        TransformationGraphEdge[] active = graph.Edges.Where((TransformationGraphEdge item) => !item.IsRemoved && !item.IsRevert).ToArray();
        Dictionary<string, int> dictionary = graph.Nodes.ToDictionary<TransformationGraphNode, string, int>((TransformationGraphNode node) => node.Id, (TransformationGraphNode node) => active.Count((TransformationGraphEdge edge) => edge.ResultNodeId.Equals(node.Id, StringComparison.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> depths = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Queue<string> queue = new Queue<string>(from item in dictionary
                                                where item.Value == 0
                                                select item.Key);
        foreach (string item in queue)
        {
            depths[item] = 0;
        }
        while (true)
        {
            if (!queue.TryDequeue(out var current2))
            {
                break;
            }
            foreach (TransformationGraphEdge item2 in active.Where((TransformationGraphEdge item) => item.SourceNodeId.Equals(current2, StringComparison.OrdinalIgnoreCase)))
            {
                depths[item2.ResultNodeId] = Math.Max(depths.GetValueOrDefault(item2.ResultNodeId), depths[current2] + 1);
                dictionary[item2.ResultNodeId]--;
                if (dictionary[item2.ResultNodeId] == 0)
                {
                    queue.Enqueue(item2.ResultNodeId);
                }
            }
        }
        int value = ((depths.Count != 0) ? (depths.Values.Max() + 1) : 0);
        foreach (TransformationGraphNode item3 in graph.Nodes.Where((TransformationGraphNode item) => !depths.ContainsKey(item.Id)))
        {
            depths[item3.Id] = value;
        }
        foreach (IGrouping<int, TransformationGraphNode> item4 in from item in graph.Nodes
                                                                  group item by depths[item.Id] into item
                                                                  orderby item.Key
                                                                  select item)
        {
            int num = 0;
            foreach (TransformationGraphNode item5 in item4.OrderBy<TransformationGraphNode, string>((TransformationGraphNode item) => item.Character.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                item5.X = 40 + item4.Key * 260;
                item5.Y = 40 + num++ * 178;
            }
        }
    }

    public IReadOnlyList<GraphValidationFinding> Validate(TransformationGraphDocument graph)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        List<GraphValidationFinding> list = new List<GraphValidationFinding>();
        TransformationGraphEdge[] active = graph.Edges.Where((TransformationGraphEdge item) => !item.IsRemoved).ToArray();
        list.AddRange(from node in graph.Nodes
                      where !active.Any((TransformationGraphEdge transformationGraphEdge) => transformationGraphEdge.SourceNodeId.Equals(node.Id, StringComparison.OrdinalIgnoreCase) || transformationGraphEdge.ResultNodeId.Equals(node.Id, StringComparison.OrdinalIgnoreCase))
                      select new GraphValidationFinding("UNREACHABLE_NODE", FindingSeverity.Warning, node.Character.Name + " is not connected to any transformation edge.", node.Id));
        TransformationGraphEdge[] array = active;
        foreach (TransformationGraphEdge edge in array)
        {
            if (string.IsNullOrWhiteSpace(edge.ResultNodeId) || graph.Nodes.All((TransformationGraphNode node) => !node.Id.Equals(edge.ResultNodeId, StringComparison.OrdinalIgnoreCase)))
            {
                list.Add(new GraphValidationFinding("MISSING_RESULT", FindingSeverity.Error, "A transformation edge has no valid result node.", null, edge.Id));
            }
            if (edge.AnimationSelection != 0 && string.IsNullOrWhiteSpace(edge.DonorPart1) && string.IsNullOrWhiteSpace(edge.DonorPart2))
            {
                list.Add(new GraphValidationFinding("MISSING_DONOR", FindingSeverity.Warning, $"{edge.EntryName} selects animation mode {edge.AnimationSelection} without an explicit donor pair.", null, edge.Id));
            }
            if (edge.IsDirty && !edge.BlastStockCost.HasValue)
            {
                list.Add(new GraphValidationFinding("REQUIRED_BLAST_COST", FindingSeverity.Error, edge.EntryName + " was edited but has no ConsumeBlastStock value. Choose an explicit cost, including 0 when appropriate.", null, edge.Id));
            }
            if (edge.IsDirty && !edge.HpRecovery.HasValue)
            {
                list.Add(new GraphValidationFinding("REQUIRED_HP_RECOVERY", FindingSeverity.Error, edge.EntryName + " was edited but has no HPRecovery value. Choose an explicit value, including 0 when appropriate.", null, edge.Id));
            }
            int slot = edge.Slot;
            if ((slot < 0 || slot > 3) ? true : false)
            {
                list.Add(new GraphValidationFinding("UNSUPPORTED_SLOT", ((edge.OriginalValue != null && !edge.IsDirty) || edge.ExperimentalSlotConfirmed) ? FindingSeverity.Warning : FindingSeverity.Error, $"{edge.EntryName} uses SlotNumber {edge.Slot}, which is invalid or unsupported. " + "Imported JSON is preserved until you choose a supported correction; experimental edits require explicit Advanced confirmation.", null, edge.Id));
            }
        }
        list.AddRange((from item in active
                       group item by (item.SourceNodeId.ToUpperInvariant(), item.ResultNodeId.ToUpperInvariant(), Panel: item.Panel, Slot: item.Slot) into @group
                       where @group.Count() > 1
                       select @group).SelectMany((IGrouping<(string, string, int Panel, int Slot), TransformationGraphEdge> group) => group.Select((TransformationGraphEdge transformationGraphEdge) => new GraphValidationFinding("DUPLICATE_EDGE", FindingSeverity.Warning, $"Duplicate edge choice {transformationGraphEdge.SourceNodeId} → {transformationGraphEdge.ResultNodeId} uses panel {transformationGraphEdge.Panel}, slot {transformationGraphEdge.Slot}.", null, transformationGraphEdge.Id))));
        list.AddRange((from item in active.Where(delegate (TransformationGraphEdge transformationGraphEdge)
            {
                int slot2 = transformationGraphEdge.Slot;
                return slot2 >= 0 && slot2 <= 3;
            })
                       group item by (
                           item.SourceNodeId.ToUpperInvariant(),
                           Support: (item.SupportCharacterId ?? string.Empty).ToUpperInvariant(),
                           Panel: item.Panel,
                           Slot: item.Slot) into @group
                       where @group.Select((TransformationGraphEdge item) => item.ResultNodeId).Distinct<string>(StringComparer.OrdinalIgnoreCase).Count() > 1
                       select @group).SelectMany((IGrouping<(string, string Support, int Panel, int Slot), TransformationGraphEdge> group) => group.Select((TransformationGraphEdge transformationGraphEdge) => new GraphValidationFinding("GRAPH_SLOT_CONFLICT", FindingSeverity.Error, $"Multiple results from {transformationGraphEdge.SourceNodeId} use panel {transformationGraphEdge.Panel}, slot {transformationGraphEdge.Slot}. Choose a free slot from 0–3 before export.", null, transformationGraphEdge.Id))));
        list.AddRange((from item in active
                       group item by (item.SourceNodeId.ToUpperInvariant(), item.ResultNodeId.ToUpperInvariant()) into @group
                       where @group.Select((TransformationGraphEdge item) => (Panel: item.Panel, Slot: item.Slot)).Distinct().Count() > 1
                       select @group).SelectMany((IGrouping<(string, string), TransformationGraphEdge> group) => group.Select((TransformationGraphEdge transformationGraphEdge) => new GraphValidationFinding("DUPLICATE_OUTPUT_CHOICE", FindingSeverity.Warning, transformationGraphEdge.SourceNodeId + " exposes " + transformationGraphEdge.ResultNodeId + " through more than one panel/slot choice.", null, transformationGraphEdge.Id))));
        list.AddRange(from transformationGraphEdge in active
                      where active.Any((TransformationGraphEdge reverse) => transformationGraphEdge != reverse && reverse.SourceNodeId.Equals(transformationGraphEdge.ResultNodeId, StringComparison.OrdinalIgnoreCase) && reverse.ResultNodeId.Equals(transformationGraphEdge.SourceNodeId, StringComparison.OrdinalIgnoreCase) && reverse.AnimationSelection != 3)
                      select new GraphValidationFinding("AMBIGUOUS_REVERT", FindingSeverity.Warning, $"The reverse path for {transformationGraphEdge.SourceNodeId} and {transformationGraphEdge.ResultNodeId} is not labeled with the documented power-down/revert animation choice.", null, transformationGraphEdge.Id));
        list.AddRange(from transformationGraphEdge in active
                      where transformationGraphEdge.MappingWarnings.Count > 0 || transformationGraphEdge.UnknownPreservedFields.Count > 0
                      select new GraphValidationFinding("UNVERIFIED_PRESERVED_FIELDS", FindingSeverity.Information, transformationGraphEdge.EntryName + " contains mapped warnings or unknown preserved fields; they will survive export but remain loader-unverified.", null, transformationGraphEdge.Id));
        int num2 = CountConnectedComponents(graph.Nodes, active);
        if (num2 > 1 && active.Length != 0)
        {
            list.Add(new GraphValidationFinding("DISCONNECTED_COMPONENT", FindingSeverity.Warning, $"The graph has {num2} disconnected components. Review whether every chain should be exported together."));
        }
        if (HasCycle(graph))
        {
            list.Add(new GraphValidationFinding("GRAPH_CYCLE", FindingSeverity.Warning, "The graph contains a cycle. Cycles can be intentional reverts, but should be reviewed before export."));
        }
        list.AddRange(graph.UnmappedEntries.Select((UnmappedGraphEntry item) => new GraphValidationFinding("UNMAPPED_PRESERVED", (item.Status == GraphMappingStatus.Malformed) ? FindingSeverity.Warning : FindingSeverity.Information, $"{item.GroupName}/{item.EntryName} remains preserved outside the editable graph: {item.Reason}")));
        return list;
    }

    private static int CountConnectedComponents(IReadOnlyList<TransformationGraphNode> nodes, IReadOnlyList<TransformationGraphEdge> edges)
    {
        HashSet<string> hashSet = nodes.Select((TransformationGraphNode item) => item.Id).ToHashSet<string>(StringComparer.OrdinalIgnoreCase);
        int num = 0;
        while (hashSet.Count > 0)
        {
            num++;
            Stack<string> stack = new Stack<string>();
            stack.Push(hashSet.First());
            while (stack.Count > 0)
            {
                string current = stack.Pop();
                if (!hashSet.Remove(current))
                {
                    continue;
                }
                foreach (string item in from item in edges
                                        where item.SourceNodeId.Equals(current, StringComparison.OrdinalIgnoreCase) || item.ResultNodeId.Equals(current, StringComparison.OrdinalIgnoreCase)
                                        select (!item.SourceNodeId.Equals(current, StringComparison.OrdinalIgnoreCase)) ? item.SourceNodeId : item.ResultNodeId)
                {
                    stack.Push(item);
                }
            }
        }
        return num;
    }

    public TransformationGraphPreview Generate(TransformationGraphDocument graph)
    {
        ArgumentNullException.ThrowIfNull(graph, "graph");
        SparkForgeJsonDocument sparkForgeJsonDocument = Clone(graph.SourceDocument);
        SparkForgeJsonDocument sparkForgeJsonDocument2 = documents.CreateNew();
        List<BuiltActionEntry> list = new List<BuiltActionEntry>();
        List<GraphChange> list2 = new List<GraphChange>();
        foreach (TransformationGraphEdge edge in graph.Edges)
        {
            if (edge.IsRemoved)
            {
                RemoveOriginal(sparkForgeJsonDocument, edge);
                list2.Add(new GraphChange(GraphChangeKind.Removed, edge.OriginalGroupName ?? edge.GroupName, edge.OriginalEntryName ?? edge.EntryName, $"Remove {edge.SourceNodeId} → {edge.ResultNodeId}."));
                continue;
            }
            JsonObject jsonObject = ((edge.OriginalValue != null && !edge.IsDirty) ? ((JsonObject)edge.OriginalValue.DeepClone()) : BuildValue(edge));
            if (edge.OriginalValue != null && (!string.Equals(edge.OriginalGroupName, edge.GroupName, StringComparison.Ordinal) || !string.Equals(edge.OriginalEntryName, edge.EntryName, StringComparison.Ordinal)))
            {
                RemoveOriginal(sparkForgeJsonDocument, edge);
            }
            documents.InsertOrReplaceEntry(sparkForgeJsonDocument, edge.GroupName, edge.EntryName, jsonObject.DeepClone());
            documents.InsertOrReplaceEntry(sparkForgeJsonDocument2, edge.GroupName, edge.EntryName, jsonObject.DeepClone());
            list.Add(new BuiltActionEntry(edge.GroupName, edge.EntryName, "SetTransformation", jsonObject));
            GraphChangeKind kind = ((edge.OriginalValue != null) ? ((!SemanticEquals(edge.OriginalValue, jsonObject) || !string.Equals(edge.OriginalGroupName, edge.GroupName, StringComparison.Ordinal) || !string.Equals(edge.OriginalEntryName, edge.EntryName, StringComparison.Ordinal)) ? GraphChangeKind.Modified : GraphChangeKind.Unchanged) : GraphChangeKind.Added);
            list2.Add(new GraphChange(kind, edge.GroupName, edge.EntryName, edge.SourceNodeId + " → " + edge.ResultNodeId + "."));
        }
        list2.AddRange(graph.UnmappedEntries.Select((UnmappedGraphEntry item) => new GraphChange(GraphChangeKind.UnmappedPreserved, item.GroupName, item.EntryName, item.Reason)));
        IReadOnlyList<GraphValidationFinding> readOnlyList = Validate(graph);
        string[] errors = (from item in readOnlyList
                           where item.Severity == FindingSeverity.Error
                           select item.Message).ToArray();
        string[] warnings = (from item in readOnlyList
                             where item.Severity != FindingSeverity.Error
                             select item.Message).ToArray();
        BuilderPreview builderPreview = new BuilderPreview(list, sparkForgeJsonDocument2.Root, sparkForgeJsonDocument2.Root.ToJsonString(PreviewOptions), warnings, errors);
        return new TransformationGraphPreview(sparkForgeJsonDocument, builderPreview, list2, readOnlyList, sparkForgeJsonDocument.Root.ToJsonString(PreviewOptions));
    }

    private static TransformationGraphEdge CopyEdge(TransformationGraphEdge source, string sourceNodeId, string resultNodeId)
    {
        return new TransformationGraphEdge
        {
            SourceNodeId = sourceNodeId,
            ResultNodeId = resultNodeId,
            SupportCharacterId = source.SupportCharacterId,
            Panel = source.Panel,
            Slot = source.Slot,
            AnimationSelection = source.AnimationSelection,
            DonorPart1 = source.DonorPart1,
            DonorPart2 = source.DonorPart2,
            OverwriteSlot = source.OverwriteSlot,
            BlastStockCost = source.BlastStockCost,
            HpRecovery = source.HpRecovery,
            AddTransformation = source.AddTransformation,
            KeepCostume = source.KeepCostume,
            GroupName = source.GroupName,
            EntryName = source.EntryName,
            UnknownPreservedFields = (JsonObject)source.UnknownPreservedFields.DeepClone(),
            MappingStatus = GraphMappingStatus.Mapped,
            IsDirty = true
        };
    }

    private static JsonObject BuildValue(TransformationGraphEdge edge)
    {
        JsonObject jsonObject = ((edge.OriginalValue == null) ? new JsonObject() : ((JsonObject)edge.OriginalValue.DeepClone()));
        jsonObject["TargetCharacterID"] = edge.SourceNodeId;
        SetOptionalBoolean(jsonObject, "AddTransformationInsteadOfReplace", edge.AddTransformation);
        jsonObject["SlotNumber"] = edge.Slot;
        jsonObject["Panel"] = edge.Panel;
        jsonObject["SelectAnimationToCopy"] = edge.AnimationSelection;
        SetOptional(jsonObject, "CopyPart1TransformationAnimationFrom", edge.DonorPart1);
        SetOptional(jsonObject, "CopyPart2TransformationAnimationFrom", edge.DonorPart2);
        SetOptional(jsonObject, "AnimationSlotToOverwrite", edge.OverwriteSlot);
        SetOptional(jsonObject, "SupportCharacter", edge.SupportCharacterId);
        jsonObject["ResultingCharacter"] = edge.ResultNodeId;
        SetOptional(jsonObject, "ConsumeBlastStock", edge.BlastStockCost);
        SetOptional(jsonObject, "HPRecovery", edge.HpRecovery);
        SetOptionalBoolean(jsonObject, "KeepCostumeFlg", edge.KeepCostume);
        foreach (KeyValuePair<string, JsonNode> unknownPreservedField in edge.UnknownPreservedFields)
        {
            if (!jsonObject.ContainsKey(unknownPreservedField.Key))
            {
                jsonObject[unknownPreservedField.Key] = unknownPreservedField.Value?.DeepClone();
            }
        }
        return jsonObject;
    }

    private static void SetOptional<T>(JsonObject value, string name, T? item)
    {
        if (item == null || (item is string value2 && string.IsNullOrWhiteSpace(value2)))
        {
            value.Remove(name);
        }
        else
        {
            value[name] = JsonValue.Create(item);
        }
    }

    private static void SetOptionalBoolean(JsonObject value, string name, bool item)
    {
        if (item)
        {
            value[name] = true;
        }
        else
        {
            value.Remove(name);
        }
    }

    private static bool HasCycle(TransformationGraphDocument graph)
    {
        TransformationGraphEdge[] active = graph.Edges.Where((TransformationGraphEdge item) => !item.IsRemoved && !item.IsRevert).ToArray();
        HashSet<string> visiting = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return graph.Nodes.Any((TransformationGraphNode node) => Visit(node.Id));
        bool Visit(string node)
        {
            if (visiting.Contains(node))
            {
                return true;
            }
            if (!visited.Add(node))
            {
                return false;
            }
            visiting.Add(node);
            foreach (TransformationGraphEdge item in active.Where((TransformationGraphEdge item) => item.SourceNodeId.Equals(node, StringComparison.OrdinalIgnoreCase)))
            {
                if (Visit(item.ResultNodeId))
                {
                    return true;
                }
            }
            visiting.Remove(node);
            return false;
        }
    }

    private SparkForgeJsonDocument Clone(SparkForgeJsonDocument document)
    {
        return documents.Load(documents.Serialize(document));
    }

    private static CharacterRecord Character(string id, IReadOnlyDictionary<string, CharacterRecord> catalog)
    {
        return catalog.GetValueOrDefault(id) ?? new CharacterRecord(id, id, null, null, CharacterSource.Manual, null, IsVanilla: false, !LooksVanilla(id), new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(CharacterSource.Manual));
    }

    private static bool LooksVanilla(string id)
    {
        if (id.Length == 7 && id[4] == '_')
        {
            return id.Where((char character) => character != '_').All(char.IsAsciiDigit);
        }
        return false;
    }

    private static void AddNodeIfMissing(TransformationGraphDocument graph, CharacterRecord character)
    {
        if (graph.Nodes.All((TransformationGraphNode item) => !item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase)))
        {
            graph.Nodes.Add(new TransformationGraphNode(character.Id, character, 0.0, 0.0));
        }
    }

    private static void EnsureNode(TransformationGraphDocument graph, string nodeId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(nodeId, "nodeId");
        if (graph.Nodes.All((TransformationGraphNode item) => !item.Id.Equals(nodeId, StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("Graph node '" + nodeId + "' does not exist.");
        }
    }

    private static TransformationGraphEdge FindEdge(TransformationGraphDocument graph, string edgeId)
    {
        return graph.Edges.FirstOrDefault((TransformationGraphEdge item) => item.Id == edgeId) ?? throw new KeyNotFoundException("Graph edge '" + edgeId + "' does not exist.");
    }

    private static string UniqueEntryName(TransformationGraphDocument graph, string requested, string? excludingEdgeId = null)
    {
        HashSet<string> hashSet = (from item in graph.Edges
                                   where item.Id != excludingEdgeId
                                   select item.EntryName).ToHashSet<string>(StringComparer.Ordinal);
        if (hashSet.Add(requested))
        {
            return requested;
        }
        int num = 2;
        string text;
        while (true)
        {
            text = $"{requested} {num}";
            if (hashSet.Add(text))
            {
                break;
            }
            num++;
        }
        return text;
    }

    private static void RemoveOriginal(SparkForgeJsonDocument output, TransformationGraphEdge edge)
    {
        if (edge.OriginalGroupName != null && edge.OriginalEntryName != null && output.Root[edge.OriginalGroupName] is JsonObject jsonObject)
        {
            jsonObject.Remove(edge.OriginalEntryName);
        }
    }

    private static List<string> MappingWarnings(JsonObject value)
    {
        List<string> list = new List<string>();
        if (value["Panel"] != null && !Integer(value["Panel"]).HasValue)
        {
            list.Add("Panel has a non-integer value and was mapped to the default for editing.");
        }
        if (value["SlotNumber"] != null && !Integer(value["SlotNumber"]).HasValue)
        {
            list.Add("SlotNumber has a non-integer value and was mapped to the default for editing.");
        }
        return list;
    }

    private static bool SemanticEquals(JsonNode left, JsonNode right)
    {
        return Canonical(left).ToJsonString() == Canonical(right).ToJsonString();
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

    private static string? Text(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out string value))
        {
            return null;
        }
        return value;
    }

    private static int? Integer(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue) || !jsonValue.TryGetValue<int>(out var value))
        {
            return null;
        }
        return value;
    }

    private static decimal? Decimal(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue) || !jsonValue.TryGetValue<decimal>(out var value))
        {
            return null;
        }
        return value;
    }

    private static bool? Boolean(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue) || !jsonValue.TryGetValue<bool>(out var value))
        {
            return null;
        }
        return value;
    }
}
