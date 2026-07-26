using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Packages;

public sealed record TemplateDocumentResult(SparkForgeJsonDocument Document, string DisplayName, IReadOnlyList<JsonEntryAddress> RequiredEntries, IReadOnlyList<string> PlaceholderWarnings);
