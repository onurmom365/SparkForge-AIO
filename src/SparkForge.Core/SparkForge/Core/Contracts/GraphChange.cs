namespace SparkForge.Core.Contracts;

public sealed record GraphChange(GraphChangeKind Kind, string GroupName, string EntryName, string Description);
