using System.Collections.Generic;
using System.Linq;

namespace SparkForge.Core.Contracts;

public sealed record DuplicateRecord(string Confidence, string Reason, IReadOnlyList<JsonReference> References, bool IsExactSameFileDuplicate)
{
    public int FileCount => References.Select(item => item.Path).Distinct(System.StringComparer.OrdinalIgnoreCase).Count();

    public string FileSummary => string.Join(
        ", ",
        References
            .Select(item => item.SourceBucket + ": " + item.FileName)
            .Distinct(System.StringComparer.OrdinalIgnoreCase)
            .OrderBy(item => item, System.StringComparer.OrdinalIgnoreCase));
}
