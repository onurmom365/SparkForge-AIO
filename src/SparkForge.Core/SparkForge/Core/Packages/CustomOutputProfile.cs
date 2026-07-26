using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record CustomOutputProfile(string? RootPath, bool CreatePackageFolder, bool IncludeModManifest, bool IsInsideLiveGameTree, OutputProfileValidationState ValidationState, IReadOnlyList<string> Warnings, IReadOnlyList<string> MissingDependencies, bool IsReadOnlyOrInaccessible = false) : PackageOutputProfile("Custom", PackageOutputMode.Custom, RootPath, (!CreatePackageFolder) ? PackageFolderBehavior.UseRootDirectly : PackageFolderBehavior.CreatePackageFolder, (!CreatePackageFolder) ? JsonDestinationBehavior.OutputRoot : JsonDestinationBehavior.PackageRoot, IncludeModManifest, JsonFilesRegistrationApplicable: false, MirroringApplicable: true, IsInsideLiveGameTree, ValidationState, Warnings, MissingDependencies, CreatePackageFolder ? PackageLayoutConvention.CustomPackageFolder : PackageLayoutConvention.CustomOutputRoot, IsReadOnlyOrInaccessible);
