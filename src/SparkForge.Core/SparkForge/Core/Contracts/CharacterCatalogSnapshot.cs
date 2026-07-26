using System;
using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record CharacterCatalogSnapshot(IReadOnlyList<CharacterRecord> Characters, IReadOnlyList<string> Warnings, IReadOnlyDictionary<CharacterSource, int> SourceCounts, DateTimeOffset LoadedAtUtc, bool IsPartial);
