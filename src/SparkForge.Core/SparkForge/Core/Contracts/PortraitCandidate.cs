namespace SparkForge.Core.Contracts;

public sealed record PortraitCandidate(string CharacterId, string Path, string IconType, string Source, int Priority, bool Exists);
