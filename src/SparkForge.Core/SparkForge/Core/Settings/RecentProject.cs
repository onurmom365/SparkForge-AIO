using System;

namespace SparkForge.Core.Settings;

public sealed record RecentProject(string Path, string DisplayName, DateTimeOffset LastOpenedUtc);
