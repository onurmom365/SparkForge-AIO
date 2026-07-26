using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record DirectZeroSparkOutputProfile(string? RootPath, string? JsonFilesPath, bool IsInsideLiveGameTree, OutputProfileValidationState ValidationState, IReadOnlyList<string> Warnings, IReadOnlyList<string> MissingDependencies, bool IsReadOnlyOrInaccessible = false) : PackageOutputProfile("Direct ZeroSpark", PackageOutputMode.DirectZeroSpark, RootPath, PackageFolderBehavior.UseRootDirectly, JsonDestinationBehavior.OutputRoot, ModJsonExpected: false, JsonFilesRegistrationApplicable: true, MirroringApplicable: true, IsInsideLiveGameTree, ValidationState, Warnings, MissingDependencies, PackageLayoutConvention.DirectJsonRoot, IsReadOnlyOrInaccessible, JsonFilesPath);
