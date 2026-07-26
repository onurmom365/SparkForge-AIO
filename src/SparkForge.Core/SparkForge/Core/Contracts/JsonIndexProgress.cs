namespace SparkForge.Core.Contracts;

public sealed record JsonIndexProgress(string Stage, int Completed, int Total, string? CurrentPath = null);
