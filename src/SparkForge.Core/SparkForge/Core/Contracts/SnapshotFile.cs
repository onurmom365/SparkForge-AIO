namespace SparkForge.Core.Contracts;

public sealed record SnapshotFile(string SourcePath, string RelativePath, string Sha256, long Size);
