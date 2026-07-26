using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public interface IDocumentMaintenanceService
{
    DocumentMutationPreview PreviewRemoveExactDuplicate(SparkForgeJsonDocument document, JsonEntryAddress removeAddress);

    DocumentMutationPreview PreviewRetarget(SparkForgeJsonDocument document, string oldCharacterId, string newCharacterId, IReadOnlyList<string>? roles = null);

    DocumentMutationPreview PreviewCleanAssetPaths(SparkForgeJsonDocument document);

    void Apply(SparkForgeJsonDocument document, DocumentMutationPreview preview);
}
