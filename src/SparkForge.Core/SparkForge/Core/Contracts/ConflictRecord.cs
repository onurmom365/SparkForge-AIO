using System;
using System.Collections.Generic;
using System.Linq;

namespace SparkForge.Core.Contracts;

public sealed record ConflictRecord(
    string Code,
    FindingSeverity Severity,
    string Message,
    string Path,
    string GroupName,
    string EntryName,
    string? SuggestedAction = null,
    IReadOnlyList<TransformationReference>? Routes = null)
{
    public int FileCount => (Routes ?? Array.Empty<TransformationReference>())
        .Select(item => item.Path)
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .Count();

    public string FileSummary => string.Join(
        ", ",
        (Routes ?? Array.Empty<TransformationReference>())
            .Select(item => item.SourceBucket + ": " + System.IO.Path.GetFileName(item.Path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, StringComparer.OrdinalIgnoreCase));
}
