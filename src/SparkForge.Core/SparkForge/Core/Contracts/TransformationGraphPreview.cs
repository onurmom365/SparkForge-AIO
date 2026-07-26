using System.Collections.Generic;
using System.Linq;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public sealed record TransformationGraphPreview(SparkForgeJsonDocument Document, BuilderPreview BuilderPreview, IReadOnlyList<GraphChange> Changes, IReadOnlyList<GraphValidationFinding> Findings, string FormattedJson)
{
    public bool IsValid
    {
        get
        {
            if (BuilderPreview.IsValid)
            {
                return Findings.All((GraphValidationFinding item) => item.Severity != FindingSeverity.Error);
            }
            return false;
        }
    }
}
