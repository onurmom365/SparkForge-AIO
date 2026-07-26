using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record BuiltActionEntry(string GroupName, string EntryName, string ActionName, JsonObject Value);
