using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public interface IPathDiscoveryService
{
    PathDetectionResult Detect(PathSettingKind kind, PathDetectionRequest request);

    IReadOnlyList<PathDetectionResult> DetectAll(PathDetectionRequest request);
}
