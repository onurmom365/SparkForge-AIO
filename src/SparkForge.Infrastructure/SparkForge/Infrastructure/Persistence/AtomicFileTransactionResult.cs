using System;

namespace SparkForge.Infrastructure.Persistence;

internal sealed record AtomicFileTransactionResult(bool Success, string Destination, string? BackupPath, Exception? Exception, string? RecoveryError);
