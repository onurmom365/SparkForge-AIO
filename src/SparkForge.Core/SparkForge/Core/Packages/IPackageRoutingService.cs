using System.Collections.Generic;
using SparkForge.Core.Settings;

namespace SparkForge.Core.Packages;

public interface IPackageRoutingService
{
    IReadOnlyList<PackageOutputProfile> CreateProfiles(SparkForgeSettings settings);

    PackageCreationPreview BuildPreview(PackageCreationRequest request);

    IReadOnlyList<string> FindMirrorCandidates(PackageCreationPreview preview);
}
