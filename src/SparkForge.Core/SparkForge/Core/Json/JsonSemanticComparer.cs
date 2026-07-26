using System.Text.Json.Nodes;

namespace SparkForge.Core.Json;

public static class JsonSemanticComparer
{
    public static bool AreEquivalent(JsonNode? left, JsonNode? right)
    {
        return JsonNode.DeepEquals(left, right);
    }
}
