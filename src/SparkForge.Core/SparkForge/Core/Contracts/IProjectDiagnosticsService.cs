using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public interface IProjectDiagnosticsService
{
    IReadOnlyList<ConflictRecord> FindConflicts(JsonReferenceIndexSnapshot index);

    IReadOnlyList<DuplicateRecord> FindDuplicates(JsonReferenceIndexSnapshot index);

    IReadOnlyList<TransformationReference> BuildTransformMap(JsonReferenceIndexSnapshot index, string characterId);

    IReadOnlyList<ReadinessFinding> Validate(SparkForgeJsonDocument document, string? path = null);

    IReadOnlyList<ReadinessFinding> BuildReadinessReport(SparkForgeJsonDocument? document, JsonReferenceIndexSnapshot? index, IReadOnlyDictionary<string, bool>? dependencies = null);
}
