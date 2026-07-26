using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Persistence;

public sealed record JsonWriteRequest(string DestinationPath, SparkForgeJsonDocument Document, IReadOnlyList<JsonEntryAddress> RequiredEntries, IReadOnlyList<string>? ValidationWarnings = null, bool AllowVerifiedEmptyShell = false, bool CreateBackup = true);
