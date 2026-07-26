using System;

namespace SparkForge.Core.Projects;

public interface IExternalChangeDetector
{
    FileFingerprint Capture(string path);

    ExternalChangeResult Detect(string path, FileFingerprint baseline, bool wasPreviouslyMissing, ReadOnlySpan<byte> inMemoryDocumentBytes);
}
