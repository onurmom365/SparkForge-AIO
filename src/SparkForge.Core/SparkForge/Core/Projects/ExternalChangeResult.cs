namespace SparkForge.Core.Projects;

public sealed record ExternalChangeResult(ExternalChangeKind Kind, FileFingerprint? DiskFingerprint, bool ContentMatchesBaseline, bool ContentMatchesInMemoryDocument, string Message)
{
    public bool RequiresResolution
    {
        get
        {
            ExternalChangeKind kind = Kind;
            if ((uint)(kind - 2) <= 3u)
            {
                return true;
            }
            return false;
        }
    }
}
