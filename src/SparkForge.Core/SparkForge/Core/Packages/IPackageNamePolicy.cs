namespace SparkForge.Core.Packages;

public interface IPackageNamePolicy
{
    PackageNameEvaluation Evaluate(string packageName, string? jsonFilenameOverride = null);
}
