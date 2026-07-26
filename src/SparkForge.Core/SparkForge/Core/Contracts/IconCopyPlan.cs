namespace SparkForge.Core.Contracts;

public sealed record IconCopyPlan(string SourcePath, string DestinationPath, bool DestinationExists, bool IsLiveDestination, string Warning);
