using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record UploadPreparationResult(bool Success, string Destination, int FilesCopied, IReadOnlyList<string> Warnings);
