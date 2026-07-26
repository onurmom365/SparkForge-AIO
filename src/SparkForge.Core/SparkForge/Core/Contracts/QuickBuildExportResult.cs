using System.Collections.Generic;
using SparkForge.Core.Packages;

namespace SparkForge.Core.Contracts;

public sealed record QuickBuildExportResult(bool Success, bool PartialSuccess, string Message, string? JsonPath, string? PackageRoot, string? ManifestPath, string? BackupPath, JsonFilesRegistrationResult? Registration, IReadOnlyList<string> Warnings);
