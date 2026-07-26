using System;

namespace SparkForge.Core.Projects;

public sealed record RecoveryCandidate(string Path, DateTimeOffset LastWriteTimeUtc, long Size, ProjectDocumentSummary? Summary, string? PreviewError, bool IsLatest);
