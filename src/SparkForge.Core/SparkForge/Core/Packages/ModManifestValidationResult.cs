using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record ModManifestValidationResult(bool IsValid, IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings, IReadOnlyList<ManifestFieldRule> FieldRules, IReadOnlyList<string> UnknownFields);
