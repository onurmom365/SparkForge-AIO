using System.Collections.Generic;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;

namespace SparkForge.Core.Contracts;

public sealed record QuickBuildExportPreview(QuickBuildExportRequest Request, string JsonDestinationPath, SparkForgeJsonDocument MergedDocument, IReadOnlyList<JsonEntryAddress> RequiredEntries, string FormattedJson, IReadOnlyList<string> Operations, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors, PackageCreationPreview? PackagePreview = null, JsonFilesRegistrationPreview? RegistrationPreview = null)
{
    public bool IsValid => Errors.Count == 0;
}
