namespace SparkForge.Core.Contracts;

public sealed record ConflictRecord(string Code, FindingSeverity Severity, string Message, string Path, string GroupName, string EntryName, string? SuggestedAction = null);
