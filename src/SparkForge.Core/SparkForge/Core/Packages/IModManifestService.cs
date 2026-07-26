using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Packages;

public interface IModManifestService
{
    ModManifestPreview CreateNeutralManifest(string packageName);

    ModManifestValidationResult Validate(JsonNode? manifest);

    JsonObject UpdateKnownFields(JsonObject existingManifest, IReadOnlyDictionary<string, JsonNode?> knownFieldUpdates);
}
