namespace SparkForge.Core.Contracts;

public sealed record TransformationReference(string Path, string SourceBucket, string GroupName, string EntryName, string TargetCharacterId, string ResultingCharacterId, string? SupportCharacterId, int? Panel, int? Slot, bool IsRevertLike, int? BlastCost = null, decimal? HpRecovery = null, int? AnimationSelection = null, string? DonorPart1 = null, string? DonorPart2 = null, string Classification = "Unknown", string? MirrorState = null)
{
    public string FileName => System.IO.Path.GetFileName(Path);

    public string RouteLabel => $"{TargetCharacterId} → {ResultingCharacterId}";

    public string CoordinateLabel => $"Panel {Panel?.ToString() ?? "?"} · Slot {Slot?.ToString() ?? "?"}";

    public string DirectionLabel => IsRevertLike ? "Revert/down route" : "Forward transformation/fusion route";
}
