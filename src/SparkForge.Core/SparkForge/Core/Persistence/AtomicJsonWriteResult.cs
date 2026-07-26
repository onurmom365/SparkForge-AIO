namespace SparkForge.Core.Persistence;

public sealed record AtomicJsonWriteResult(bool Success, string DestinationPath, string? BackupPath, string? ErrorCode, string? ErrorMessage, string? RecoveryError);
