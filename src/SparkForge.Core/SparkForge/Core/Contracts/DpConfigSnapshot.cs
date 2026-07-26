using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record DpConfigSnapshot(string Path, IReadOnlyList<DpEntry> Entries, JsonObject Original, IReadOnlyList<string> Warnings, bool UsesKnownShape);
