using System.Collections.Generic;
using SparkForge.Core.Settings;

namespace SparkForge.Core.Contracts;

public interface IDependencyDiscoveryService
{
    IReadOnlyList<DependencyStatus> Inspect(SparkForgeSettings settings, string? selectedFeature = null);

    string? DiscoverGameRoot();
}
