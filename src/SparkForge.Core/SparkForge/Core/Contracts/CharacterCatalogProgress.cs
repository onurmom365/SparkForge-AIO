namespace SparkForge.Core.Contracts;

public sealed record CharacterCatalogProgress(string Stage, int Completed, int? Total, string? CurrentPath = null);
