namespace SparkForge.Core.Packages;

public sealed record PackageStarterSource(PackageStarterKind Kind, BuiltInTemplateId? TemplateId = null, string? ExistingDocumentPath = null)
{
    public static PackageStarterSource Empty { get; } = new PackageStarterSource(PackageStarterKind.EmptyZeroSparkDocument);
}
