namespace SparkForge.Core.Projects;

public sealed record EditorValidationResult(bool IsValid, string? ErrorMessage, EditorBufferState State);
