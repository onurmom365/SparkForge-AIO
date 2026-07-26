using System;
using System.Collections.Generic;

namespace SparkForge.Core.Projects;

public sealed record ProjectOperationResult(bool Success, string Code, string Message, string? Destination = null, string? BackupPath = null, IReadOnlyList<string>? Warnings = null)
{
    public static ProjectOperationResult Succeeded(string message, string? destination = null, string? backupPath = null, IReadOnlyList<string>? warnings = null)
    {
        return new ProjectOperationResult(Success: true, "OK", message, destination, backupPath, warnings ?? Array.Empty<string>());
    }

    public static ProjectOperationResult Failed(string code, string message, string? destination = null, string? backupPath = null, IReadOnlyList<string>? warnings = null)
    {
        return new ProjectOperationResult(Success: false, code, message, destination, backupPath, warnings ?? Array.Empty<string>());
    }
}
