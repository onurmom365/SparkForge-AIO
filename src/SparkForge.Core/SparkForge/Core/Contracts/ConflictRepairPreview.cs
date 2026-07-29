using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record ConflictRepairPreview(
    string SourcePath,
    string SourceBucket,
    string GroupName,
    string EntryName,
    string TargetCharacterId,
    string? SupportCharacterId,
    string ResultingCharacterId,
    int OriginalPanel,
    int OriginalSlot,
    int RecommendedPanel,
    int RecommendedSlot,
    JsonObject UpdatedDocument,
    string Summary);
