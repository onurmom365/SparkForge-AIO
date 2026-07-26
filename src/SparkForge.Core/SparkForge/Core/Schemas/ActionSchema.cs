using System.Collections.Generic;

namespace SparkForge.Core.Schemas;

public sealed record ActionSchema(string CanonicalName, string DisplayLabel, IReadOnlyList<string> AcceptedJsonNames, IReadOnlyList<ActionFieldSchema> Fields, string Source, string? Notes = null);
