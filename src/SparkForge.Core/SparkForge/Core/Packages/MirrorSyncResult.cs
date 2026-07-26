namespace SparkForge.Core.Packages;

public sealed record MirrorSyncResult(bool Success, string DestinationPath, string? BackupPath, string Message);
