using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record UnverumOutputProfile(string? RootPath, bool IsInsideLiveGameTree, OutputProfileValidationState ValidationState, IReadOnlyList<string> Warnings, IReadOnlyList<string> MissingDependencies, PackageLayoutConvention DetectedLayoutConvention = PackageLayoutConvention.UnverumJsonOnlyRoot, bool IsReadOnlyOrInaccessible = false, string? ContentFolderName = null) : PackageOutputProfile("Unverum", PackageOutputMode.Unverum, RootPath, PackageFolderBehavior.CreatePackageFolder, (DetectedLayoutConvention == PackageLayoutConvention.UnverumContentSubfolder) ? JsonDestinationBehavior.ContentSubfolder : JsonDestinationBehavior.PackageRoot, ModJsonExpected: true, JsonFilesRegistrationApplicable: false, MirroringApplicable: true, IsInsideLiveGameTree, ValidationState, Warnings, MissingDependencies, DetectedLayoutConvention, IsReadOnlyOrInaccessible, null, ContentFolderName);
