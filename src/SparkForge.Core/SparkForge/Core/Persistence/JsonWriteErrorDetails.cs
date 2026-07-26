namespace SparkForge.Core.Persistence;

public sealed record JsonWriteErrorDetails(string Code, string Message, string? ExceptionType = null, string? RecoveryError = null);
