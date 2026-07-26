namespace SparkForge.Core.Packages;

public sealed record PackageCreationRequest(string PackageName, PackageOutputMode RequestedOutputMode, PackageOutputProfile SelectedOutputProfile, string? JsonFilenameOverride = null, string? DestinationOverride = null, PackageStarterSource? StarterSource = null, bool RegisterWithJsonFiles = false, PackageOverwritePolicy OverwritePolicy = PackageOverwritePolicy.Reject, bool AllowExistingEmptyPackageFolder = false, bool OpenProjectAutomatically = true, bool DiscardCurrentProjectChangesWhenOpening = false);
