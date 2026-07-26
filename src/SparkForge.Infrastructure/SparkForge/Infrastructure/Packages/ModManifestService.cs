using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using SparkForge.Core.Packages;

namespace SparkForge.Infrastructure.Packages;

public sealed class ModManifestService : IModManifestService
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private static readonly ManifestFieldRule[] Rules = new ManifestFieldRule[10]
    {
        new ManifestFieldRule("submitter", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Present in 658 of 662 audited manifests; empty values are installed."),
        new ManifestFieldRule("avi", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Dominant-schema avatar field; empty values are installed."),
        new ManifestFieldRule("upic", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Dominant-schema user-picture field; empty in most audited manifests."),
        new ManifestFieldRule("preview", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Dominant-schema preview field; empty values are installed."),
        new ManifestFieldRule("homepage", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Dominant-schema homepage field; empty values are installed."),
        new ManifestFieldRule("lastupdate", ManifestFieldConfidence.StronglyInferred, "string or null", EmptyAllowed: true, "ISO date/time strings dominate, but null is installed and avoids inventing a date."),
        new ManifestFieldRule("description", ManifestFieldConfidence.ConfirmedShape, "string", EmptyAllowed: true, "Present in all 662 audited manifests and empty in 401."),
        new ManifestFieldRule("filedescription", ManifestFieldConfidence.StronglyInferred, "string or null", EmptyAllowed: true, "Present in the dominant schema; empty and null values are installed."),
        new ManifestFieldRule("cat", ManifestFieldConfidence.ConfirmedShape, "string", EmptyAllowed: false, "Present in 661 of 662 manifests and never empty; JSON-only packages use JSON (ZeroSpark)."),
        new ManifestFieldRule("caticon", ManifestFieldConfidence.StronglyInferred, "string", EmptyAllowed: true, "Dominant-schema category icon field; empty values are installed.")
    };

    private static readonly HashSet<string> KnownFields = Rules.Select((ManifestFieldRule rule) => rule.Name).ToHashSet<string>(StringComparer.Ordinal);

    public ModManifestPreview CreateNeutralManifest(string packageName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(packageName, "packageName");
        JsonObject jsonObject = new JsonObject
        {
            ["submitter"] = string.Empty,
            ["avi"] = string.Empty,
            ["upic"] = string.Empty,
            ["preview"] = string.Empty,
            ["homepage"] = string.Empty,
            ["lastupdate"] = null,
            ["description"] = string.Empty,
            ["filedescription"] = string.Empty,
            ["cat"] = "JSON (ZeroSpark)",
            ["caticon"] = string.Empty
        };
        ModManifestValidationResult validation = Validate(jsonObject);
        return new ModManifestPreview(jsonObject, jsonObject.ToJsonString(SerializerOptions), validation);
    }

    public ModManifestValidationResult Validate(JsonNode? manifest)
    {
        List<string> list = new List<string>();
        List<string> list2 = new List<string>();
        if (!(manifest is JsonObject jsonObject))
        {
            list.Add("mod.json root must be a JSON object.");
            return new ModManifestValidationResult(IsValid: false, list, list2, Rules, Array.Empty<string>());
        }
        ManifestFieldRule[] rules = Rules;
        foreach (ManifestFieldRule manifestFieldRule in rules)
        {
            string value;
            if (!jsonObject.TryGetPropertyValue(manifestFieldRule.Name, out JsonNode jsonNode))
            {
                if (manifestFieldRule.Confidence == ManifestFieldConfidence.ConfirmedShape)
                {
                    list.Add("Required compatibility field '" + manifestFieldRule.Name + "' is missing.");
                }
                else
                {
                    list2.Add("Dominant-schema field '" + manifestFieldRule.Name + "' is omitted.");
                }
            }
            else if (jsonNode == null)
            {
                if (!manifestFieldRule.ExpectedType.Contains("null", StringComparison.Ordinal))
                {
                    list.Add("Field '" + manifestFieldRule.Name + "' cannot be null.");
                }
            }
            else if (!(jsonNode is JsonValue jsonValue) || !jsonValue.TryGetValue<string>(out value))
            {
                list.Add($"Field '{manifestFieldRule.Name}' must be {manifestFieldRule.ExpectedType}.");
            }
            else if (!manifestFieldRule.EmptyAllowed && string.IsNullOrWhiteSpace(value))
            {
                list.Add("Field '" + manifestFieldRule.Name + "' cannot be empty.");
            }
        }
        if (jsonObject["cat"] is JsonValue jsonValue2 && jsonValue2.TryGetValue<string>(out string value2) && !string.Equals(value2, "JSON (ZeroSpark)", StringComparison.Ordinal))
        {
            list2.Add("Category differs from the audited neutral JSON-only category.");
        }
        string[] array = (from property in jsonObject
                          select property.Key into name
                          where !KnownFields.Contains(name)
                          select name).ToArray();
        if (array.Length != 0)
        {
            list2.Add("Unknown manifest fields are preserved and were not interpreted.");
        }
        return new ModManifestValidationResult(list.Count == 0, list, list2, Rules, array);
    }

    public JsonObject UpdateKnownFields(JsonObject existingManifest, IReadOnlyDictionary<string, JsonNode?> knownFieldUpdates)
    {
        ArgumentNullException.ThrowIfNull(existingManifest, "existingManifest");
        ArgumentNullException.ThrowIfNull(knownFieldUpdates, "knownFieldUpdates");
        JsonObject jsonObject = (JsonObject)existingManifest.DeepClone();
        foreach (KeyValuePair<string, JsonNode> knownFieldUpdate in knownFieldUpdates)
        {
            if (!KnownFields.Contains(knownFieldUpdate.Key))
            {
                throw new ArgumentException("'" + knownFieldUpdate.Key + "' is not a recognized manifest field.", "knownFieldUpdates");
            }
            jsonObject[knownFieldUpdate.Key] = knownFieldUpdate.Value?.DeepClone();
        }
        return jsonObject;
    }
}
