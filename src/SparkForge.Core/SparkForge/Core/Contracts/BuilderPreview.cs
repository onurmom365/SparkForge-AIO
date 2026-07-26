using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record BuilderPreview(IReadOnlyList<BuiltActionEntry> Entries, JsonObject Document, string FormattedJson, IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}
