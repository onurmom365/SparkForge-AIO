namespace SparkForge.Core.Contracts;

public sealed record CompleteCloneRequest(string GroupName, string NewCharacterId, string BaseCharacterId, string DisplayName, string FormName, int Dp, bool CloneCostumes = true, bool CloneItems = true, string? IconPath = null, string? BlueprintPath = null, string? FaceChip1P = null, string? FaceChip2P = null, string? TransformationIcon = null, string? EnglishAudio = null, string? JapaneseAudio = null, string? SoundEffects = null);
