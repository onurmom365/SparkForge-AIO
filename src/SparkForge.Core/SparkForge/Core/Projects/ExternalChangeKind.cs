namespace SparkForge.Core.Projects;

public enum ExternalChangeKind
{
    None,
    TimestampOnly,
    ContentChanged,
    Replaced,
    Deleted,
    Recreated
}
