using System.Collections.Generic;
using System.IO;

namespace SparkForge.Core.Contracts;

public sealed record PathDetectionResult(PathSettingKind Kind, string DisplayName, string? Path, PathDetectionState State, bool IsFile, bool IsOptional, bool IsLivePath, bool PreservedManualPath, string Detail, IReadOnlyList<string> Candidates)
{
    public bool Exists
    {
        get
        {
            if (!IsFile)
            {
                return Directory.Exists(Path);
            }
            return File.Exists(Path);
        }
    }
}
