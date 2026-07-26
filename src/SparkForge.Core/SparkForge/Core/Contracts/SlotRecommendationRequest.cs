namespace SparkForge.Core.Contracts;

public sealed record SlotRecommendationRequest(string TargetCharacterId, string? SupportCharacterId, string? ResultingCharacterId, int RequestedPanel, int RequestedSlot, int MaximumPanel = 2);
