namespace SparkForge.Core.Projects;

public sealed record ProjectClassification(ProjectSourceMode SourceMode, string? PackageRoot, string? ModJsonPath, bool IsInsideLiveGameTree);
