using System;
using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Persistence;

public sealed record JsonWriteResult(bool Success, string Destination, string? BackupPath, IReadOnlyList<string> WrittenGroups, IReadOnlyList<JsonEntryAddress> WrittenEntries, IReadOnlyList<string> ValidationWarnings, JsonWriteErrorDetails? ErrorDetails)
{
    public static JsonWriteResult Failed(string destination, string? backupPath, IReadOnlyList<string> validationWarnings, JsonWriteErrorDetails errorDetails)
    {
        return new JsonWriteResult(Success: false, destination, backupPath, Array.Empty<string>(), Array.Empty<JsonEntryAddress>(), validationWarnings, errorDetails);
    }
}
