using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public abstract record PackageOutputProfile(string DisplayName, PackageOutputMode Mode, string? RootPath, PackageFolderBehavior PackageFolderBehavior, JsonDestinationBehavior JsonDestinationBehavior, bool ModJsonExpected, bool JsonFilesRegistrationApplicable, bool MirroringApplicable, bool IsInsideLiveGameTree, OutputProfileValidationState ValidationState, IReadOnlyList<string> Warnings, IReadOnlyList<string> MissingDependencies, PackageLayoutConvention DetectedLayoutConvention, bool IsReadOnlyOrInaccessible, string? JsonFilesPath = null, string? ContentFolderName = null);
