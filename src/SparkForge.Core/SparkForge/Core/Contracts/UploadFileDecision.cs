namespace SparkForge.Core.Contracts;

public sealed record UploadFileDecision(string SourcePath, string RelativePath, bool Included, string Reason);
