using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record IndexedJsonEntry(string Path, string SourceBucket, string GroupName, string EntryName, string? ActionName, JsonObject Value);
