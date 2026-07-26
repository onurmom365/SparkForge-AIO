using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public interface ISchemaActionBuilderService
{
    BuilderPreview Build(ActionBuildRequest request);

    BuilderPreview BuildMany(IReadOnlyList<ActionBuildRequest> requests);

    BuilderPreview BuildCompleteClone(CompleteCloneRequest request);

    BuilderPreview BuildFusion(FusionBuildRequest request);

    void Apply(SparkForgeJsonDocument document, BuilderPreview preview);
}
