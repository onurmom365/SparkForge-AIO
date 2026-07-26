namespace SparkForge.Core.Contracts;

public sealed record ReadinessFinding(string Code, FindingSeverity Severity, string Message, string? Path = null, string? GroupName = null, string? EntryName = null, string? SuggestedAction = null);
