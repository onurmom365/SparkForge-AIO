using SparkForge.Core.Contracts;

namespace SparkForge.App.ViewModels;

public sealed record ChainRouteSummary(
    TransformationGraphEdge Edge,
    string SourceName,
    string ResultName,
    bool HasConflict,
    string ConflictText)
{
    public string SourceId => Edge.SourceNodeId;

    public string ResultId => Edge.ResultNodeId;

    public string RouteLabel => Edge.IsRevert
        ? $"Revert: {SourceName} → {ResultName}"
        : $"{SourceName} → {ResultName}";

    public string OptionsLabel => $"Panel {Edge.Panel} · Slot {Edge.Slot} · Cost {Edge.BlastStockCost?.ToString() ?? "required"} · HP {Edge.HpRecovery?.ToString() ?? "required"}";
}
