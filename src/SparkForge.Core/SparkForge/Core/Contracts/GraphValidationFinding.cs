namespace SparkForge.Core.Contracts;

public sealed record GraphValidationFinding(string Code, FindingSeverity Severity, string Message, string? NodeId = null, string? EdgeId = null);
