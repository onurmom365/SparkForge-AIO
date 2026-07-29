using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using SparkForge.Core.Json;

namespace SparkForge.Core.Projects;

public enum ExistingJsonRecipeKind
{
    Unsupported,
    Clone,
    Transformation,
    Fusion,
    Mixed
}

public sealed record ExistingJsonRecipeDetection(
    ExistingJsonRecipeKind Kind,
    int CreateCharacterCount,
    int TransformationCount,
    int FusionRouteCount,
    int RecognizedActionCount,
    string Summary)
{
    public bool HasCloneRecipe => CreateCharacterCount > 0;

    public bool HasConnectionRecipe => TransformationCount > 0;

    public bool IsAmbiguous => Kind is ExistingJsonRecipeKind.Mixed or ExistingJsonRecipeKind.Unsupported;
}

public static class ExistingJsonRecipeDetector
{
    public static ExistingJsonRecipeDetection Detect(SparkForgeJsonDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        int createCharacterCount = 0;
        int transformationCount = 0;
        int fusionRouteCount = 0;
        int recognizedActionCount = 0;
        foreach ((string groupName, JsonNode? groupNode) in document.Root)
        {
            if (groupName.Equals("ZeroSparkVersion", StringComparison.Ordinal)
                || groupNode is not JsonObject group)
            {
                continue;
            }
            foreach ((string entryName, JsonNode? entryNode) in group)
            {
                string actionName = ActionName(entryName);
                if (KnownActions.Contains(actionName))
                {
                    recognizedActionCount++;
                }
                if (actionName.Equals("CreateCharacter", StringComparison.Ordinal))
                {
                    createCharacterCount++;
                }
                else if (actionName.Equals("SetTransformation", StringComparison.Ordinal))
                {
                    transformationCount++;
                    if (entryNode is JsonObject value
                        && !string.IsNullOrWhiteSpace(Text(value["SupportCharacter"])))
                    {
                        fusionRouteCount++;
                    }
                }
            }
        }

        ExistingJsonRecipeKind kind;
        if (createCharacterCount == 1 && transformationCount == 0)
        {
            kind = ExistingJsonRecipeKind.Clone;
        }
        else if (createCharacterCount == 0 && transformationCount > 0)
        {
            kind = fusionRouteCount == transformationCount
                ? ExistingJsonRecipeKind.Fusion
                : fusionRouteCount == 0
                    ? ExistingJsonRecipeKind.Transformation
                    : ExistingJsonRecipeKind.Mixed;
        }
        else if (createCharacterCount > 0 || transformationCount > 0)
        {
            kind = ExistingJsonRecipeKind.Mixed;
        }
        else
        {
            kind = ExistingJsonRecipeKind.Unsupported;
        }

        string summary = kind switch
        {
            ExistingJsonRecipeKind.Clone =>
                "Detected one complete clone recipe. Its identity, donor fields, UI paths, costume paths, and audio paths can be continued in the Clone Wizard.",
            ExistingJsonRecipeKind.Transformation =>
                $"Detected {transformationCount} transformation route{Plural(transformationCount)}. The complete file can be continued in the Transformation Chain Wizard.",
            ExistingJsonRecipeKind.Fusion =>
                $"Detected {transformationCount} reciprocal or support-character fusion route{Plural(transformationCount)}. The complete file can be continued in the Fusion Connection Wizard.",
            ExistingJsonRecipeKind.Mixed =>
                $"This JSON is mixed: {createCharacterCount} clone recipe{Plural(createCharacterCount)} and {transformationCount} transformation/fusion route{Plural(transformationCount)} were found. Choose which guided editor to open; unrelated entries remain preserved.",
            _ =>
                $"No clone, transformation, or fusion recipe was detected among {recognizedActionCount} recognized action{Plural(recognizedActionCount)}. Use the focused Quick Build tools or the document editor."
        };
        return new ExistingJsonRecipeDetection(
            kind,
            createCharacterCount,
            transformationCount,
            fusionRouteCount,
            recognizedActionCount,
            summary);
    }

    public static string ActionName(string entryName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(entryName);
        int parenthesis = entryName.IndexOf('(');
        int bracket = entryName.IndexOf('[');
        int separator = parenthesis < 0
            ? bracket
            : bracket < 0
                ? parenthesis
                : Math.Min(parenthesis, bracket);
        return separator < 0 ? entryName : entryName[..separator];
    }

    private static string? Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }

    private static string Plural(int count) => count == 1 ? string.Empty : "s";

    private static readonly HashSet<string> KnownActions = new(
        new[]
        {
            "CreateCharacter",
            "CustomizeCharacter",
            "SetCostume",
            "SetUIData",
            "SetAudioFiles",
            "SetTransformation",
            "SetAdditionalBlast",
            "PersonalizeBlast",
            "SetFateData"
        },
        StringComparer.Ordinal);
}
