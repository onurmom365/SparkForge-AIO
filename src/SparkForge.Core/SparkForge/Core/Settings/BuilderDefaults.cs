namespace SparkForge.Core.Settings;

public sealed record BuilderDefaults(double? TransformationHpRecovery = null, double? FusionHpRecovery = null, int? TransformationPanel = null, int? FusionPanel = null, int? TransformationBlastStock = null, int? FusionBlastStock = null, string? UpwardDonorPart1 = null, string? UpwardDonorPart2 = null, string? RevertDonorPart1 = null, string? RevertDonorPart2 = null, string? FusionDonorPart1 = null, string? FusionDonorPart2 = null);
