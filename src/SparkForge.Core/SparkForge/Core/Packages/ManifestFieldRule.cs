namespace SparkForge.Core.Packages;

public sealed record ManifestFieldRule(string Name, ManifestFieldConfidence Confidence, string ExpectedType, bool EmptyAllowed, string Rationale);
