using System.Text.Json.Nodes;

namespace SparkForge.Core.Persistence;

public sealed record AtomicJsonWriteRequest(string DestinationPath, JsonNode Document, bool CreateBackup, bool OverwriteExisting = true);
