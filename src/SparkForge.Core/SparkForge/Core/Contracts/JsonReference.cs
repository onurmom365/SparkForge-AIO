using System.IO;

namespace SparkForge.Core.Contracts;

public sealed record JsonReference(string Path, string SourceBucket, string GroupName, string EntryName, string CharacterId, string Role, string? ActionName = null)
{
    public string FileName => System.IO.Path.GetFileName(Path);
}
