using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record PackageCreationPreview(PackageCreationRequest Request, string SanitizedPackageName, string? ProposedPackageRoot, string ProposedJsonPath, string? ProposedModJsonPath, string? ProposedJsonFilesPath, string? ProposedRegistrationName, JsonFilesRegistrationPreview? RegistrationPreview, IReadOnlyList<string> DirectoryTree, IReadOnlyList<string> Operations, IReadOnlyList<string> ExistingPaths, PackageCollisionState CollisionState, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors, DestinationSafety DestinationSafety, MirrorClassificationResult MirrorStatus, string TemplateName, IReadOnlyList<string> PlaceholderWarnings, string CollisionToken, bool RequiresFinalConfirmation, bool IsValid)
{
    public bool HasLiveTreeWarning => DestinationSafety == DestinationSafety.LiveGameTree;
}
