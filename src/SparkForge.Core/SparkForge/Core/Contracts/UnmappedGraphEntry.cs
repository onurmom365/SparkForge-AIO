using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record UnmappedGraphEntry(string GroupName, string EntryName, JsonNode? Value, GraphMappingStatus Status, string Reason);
