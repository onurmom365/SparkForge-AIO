using System;

namespace SparkForge.Core.Projects;

public sealed record FileFingerprint(long Size, DateTimeOffset LastWriteTimeUtc, DateTimeOffset CreationTimeUtc, string Sha256);
