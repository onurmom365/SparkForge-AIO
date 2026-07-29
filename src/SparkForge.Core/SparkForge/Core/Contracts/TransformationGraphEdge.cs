using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed class TransformationGraphEdge
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N");

    public required string SourceNodeId { get; set; }

    public required string ResultNodeId { get; set; }

    public string? SupportCharacterId { get; set; }

    public int Panel { get; set; }

    public int Slot { get; set; }

    public int AnimationSelection { get; set; }

    public string? DonorPart1 { get; set; }

    public string? DonorPart2 { get; set; }

    public int? OverwriteSlot { get; set; }

    public int? BlastStockCost { get; set; }

    public decimal? HpRecovery { get; set; }

    public bool AddTransformation { get; set; } = true;

    public bool KeepCostume { get; set; }

    public string GroupName { get; set; } = "TransformationChain";

    public string EntryName { get; set; } = "SetTransformation";

    public string? OriginalPath { get; init; }

    public string? OriginalGroupName { get; init; }

    public string? OriginalEntryName { get; init; }

    public JsonObject? OriginalValue { get; init; }

    public JsonObject UnknownPreservedFields { get; init; } = new JsonObject();

    public GraphMappingStatus MappingStatus { get; set; }

    public IReadOnlyList<string> MappingWarnings { get; set; } = Array.Empty<string>();

    public bool IsRemoved { get; set; }

    public bool IsDirty { get; set; } = true;

    public bool IsRevert => AnimationSelection == 3;

    public bool ExperimentalSlotConfirmed { get; set; }

    public bool ConflictOverrideApproved { get; set; }

    public SlotRecommendationResult? SlotRecommendation { get; set; }
}
