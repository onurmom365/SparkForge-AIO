using System.Collections.Generic;

namespace SparkForge.Core.Projects;

public sealed record ProjectJsonNode(JsonNodeAddress Address, string DisplayName, ProjectJsonNodeKind Kind, bool IsRecognizedAction, string? RecognizedActionName, IReadOnlyList<ProjectJsonNode> Children);
