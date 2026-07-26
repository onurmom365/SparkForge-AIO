namespace SparkForge.Core.Contracts;

public sealed record DependencyStatus(string Name, string? Path, DependencyState State, bool Optional, bool RequiredForSelectedFeature, bool IsLivePath, string Detail);
