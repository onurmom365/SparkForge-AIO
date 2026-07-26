using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record DpEditPreview(string Path, string CharacterId, int? PreviousDp, int NewDp, JsonObject Document, string FormattedJson, bool IsExperimental, IReadOnlyList<string> Warnings);
