using System;
using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record ProjectSnapshot(string Name, string Directory, DateTimeOffset CreatedUtc, IReadOnlyList<SnapshotFile> Files, string ManifestPath);
