namespace SparkForge.Core.Contracts;

public sealed record QuickBuildSection(
    string Label,
    QuickBuildTask Task,
    string? TargetCharacterId,
    BuilderPreview Preview);
