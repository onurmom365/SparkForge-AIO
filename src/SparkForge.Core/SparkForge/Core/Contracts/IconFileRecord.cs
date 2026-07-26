using System;

namespace SparkForge.Core.Contracts;

public sealed record IconFileRecord(string CharacterId, string IconType, string Path, string Source, long Size, DateTimeOffset ModifiedUtc);
