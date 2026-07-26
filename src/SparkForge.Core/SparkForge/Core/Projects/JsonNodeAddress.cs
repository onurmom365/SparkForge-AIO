namespace SparkForge.Core.Projects;

public sealed record JsonNodeAddress(string GroupName, string? EntryName = null)
{
    public bool IsGroup => EntryName == null;
}
