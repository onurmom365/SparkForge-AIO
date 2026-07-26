using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record MirrorSyncPreview(string SourcePath, string DestinationPath, MirrorClassification Classification, bool DestinationExists, bool IsLiveDestination, string SourceSha256, IReadOnlyList<string> Warnings);
