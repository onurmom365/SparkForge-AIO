using System.Collections.Generic;
using SparkForge.Core.Settings;

namespace SparkForge.Core.Contracts;

public sealed record PathDetectionRequest(SparkForgeSettings Settings, IReadOnlyList<string>? SteamRoots = null, IReadOnlyList<string>? FallbackRoots = null, bool ReplaceValidManualPaths = false);
