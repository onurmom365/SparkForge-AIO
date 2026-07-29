using System;
using System.IO;
using System.Linq;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public static class JsonReferenceIndexFilters
{
    public static JsonReferenceIndexSnapshot ExcludingImportedRouteAndExactMirrors(
        JsonReferenceIndexSnapshot index,
        TransformationGraphEdge edge)
    {
        ArgumentNullException.ThrowIfNull(index);
        ArgumentNullException.ThrowIfNull(edge);
        if (string.IsNullOrWhiteSpace(edge.OriginalPath))
        {
            return index;
        }
        TransformationReference? original = index.Transformations.FirstOrDefault(item =>
            item.Path.Equals(edge.OriginalPath, StringComparison.OrdinalIgnoreCase)
            && string.Equals(item.GroupName, edge.OriginalGroupName, StringComparison.Ordinal)
            && string.Equals(item.EntryName, edge.OriginalEntryName, StringComparison.Ordinal));
        TransformationReference[] filtered = index.Transformations
            .Where(candidate => !IsImportedRouteOrExactMirror(index, candidate, edge, original))
            .ToArray();
        return index with
        {
            Transformations = filtered
        };
    }

    private static bool IsImportedRouteOrExactMirror(
        JsonReferenceIndexSnapshot index,
        TransformationReference candidate,
        TransformationGraphEdge edge,
        TransformationReference? original)
    {
        bool isOriginal = candidate.Path.Equals(edge.OriginalPath, StringComparison.OrdinalIgnoreCase)
            && string.Equals(candidate.GroupName, edge.OriginalGroupName, StringComparison.Ordinal)
            && string.Equals(candidate.EntryName, edge.OriginalEntryName, StringComparison.Ordinal);
        if (isOriginal)
        {
            return true;
        }
        if (original == null
            || edge.OriginalValue == null
            || candidate.SourceBucket.Equals(original.SourceBucket, StringComparison.OrdinalIgnoreCase)
            || !Path.GetFileName(candidate.Path).Equals(Path.GetFileName(edge.OriginalPath), StringComparison.OrdinalIgnoreCase)
            || !candidate.TargetCharacterId.Equals(edge.SourceNodeId, StringComparison.OrdinalIgnoreCase)
            || !candidate.ResultingCharacterId.Equals(edge.ResultNodeId, StringComparison.OrdinalIgnoreCase)
            || !string.Equals(candidate.SupportCharacterId, edge.SupportCharacterId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        IndexedJsonEntry? entry = index.Entries.FirstOrDefault(item =>
            item.Path.Equals(candidate.Path, StringComparison.OrdinalIgnoreCase)
            && item.GroupName.Equals(candidate.GroupName, StringComparison.Ordinal)
            && item.EntryName.Equals(candidate.EntryName, StringComparison.Ordinal));
        return entry != null && JsonSemanticComparer.AreEquivalent(entry.Value, edge.OriginalValue);
    }
}
