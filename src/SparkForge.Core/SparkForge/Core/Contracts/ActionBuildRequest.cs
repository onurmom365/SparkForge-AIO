using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record ActionBuildRequest(
    string ActionName,
    string GroupName,
    string EntryName,
    IReadOnlyDictionary<string, JsonNode?> Fields,
    bool AllowUndocumentedFields = false,
    bool ExperimentalAcknowledged = false,
    bool PreserveExplicitValues = false);
