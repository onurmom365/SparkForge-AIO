using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record UploadPreparationPreview(string SourcePackage, string Destination, IReadOnlyList<UploadFileDecision> Files, IReadOnlyList<string> Warnings);
