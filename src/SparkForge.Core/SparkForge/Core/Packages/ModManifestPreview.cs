using System.Text.Json.Nodes;

namespace SparkForge.Core.Packages;

public sealed record ModManifestPreview(JsonObject Document, string FormattedJson, ModManifestValidationResult Validation);
