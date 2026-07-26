namespace SparkForge.Core.Contracts;

public sealed record FusionBuildRequest(string GroupName, string Character1Id, string Character2Id, string ResultingCharacterId, string? Donor1Id, string? Donor2Id, int SlotNumber = 0, int Panel = 2, int AnimationSelection = 4, int? AnimationSlotToOverwrite = 3, int ConsumeBlastStock = 2, decimal HpRecovery = 10000m);
