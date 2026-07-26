namespace SparkForge.Core.Packages;

public enum PackageCollisionState
{
    None,
    ExistingEmptyPackageFolder,
    ExistingNonEmptyPackageFolder,
    ExistingJson,
    ExistingManifest,
    CaseInsensitiveCollision,
    Inaccessible
}
