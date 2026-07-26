using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record PackageNameEvaluation(string OriginalPackageName, string SanitizedPackageName, string JsonFileName, bool WasSanitized, bool IsValid, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors);
