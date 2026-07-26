namespace SparkForge.Core.Contracts;

public sealed record TransformationReference(string Path, string SourceBucket, string GroupName, string EntryName, string TargetCharacterId, string ResultingCharacterId, string? SupportCharacterId, int? Panel, int? Slot, bool IsRevertLike, int? BlastCost = null, decimal? HpRecovery = null, int? AnimationSelection = null, string? DonorPart1 = null, string? DonorPart2 = null, string Classification = "Unknown", string? MirrorState = null);
