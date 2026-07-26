using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public sealed record DocumentMutationPreview(string Operation, SparkForgeJsonDocument Before, SparkForgeJsonDocument After, IReadOnlyList<JsonEntryAddress> AffectedEntries, IReadOnlyList<string> Warnings, bool IsValid);
