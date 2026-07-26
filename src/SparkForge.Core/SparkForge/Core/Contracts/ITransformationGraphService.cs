using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public interface ITransformationGraphService
{
    TransformationGraphDocument Create();

    TransformationGraphDocument Import(SparkForgeJsonDocument document, string sourcePath, IReadOnlyList<CharacterRecord>? catalog = null);

    TransformationGraphNode AddNode(TransformationGraphDocument graph, CharacterRecord character, double x = 0.0, double y = 0.0);

    TransformationGraphNode ReplaceNodeCharacter(TransformationGraphDocument graph, string nodeId, CharacterRecord character);

    TransformationGraphEdge Connect(TransformationGraphDocument graph, string sourceNodeId, string resultNodeId);

    TransformationGraphEdge DuplicateEdge(TransformationGraphDocument graph, string edgeId);

    TransformationGraphEdge ReverseEdge(TransformationGraphDocument graph, string edgeId);

    TransformationGraphEdge AddRevertToBase(TransformationGraphDocument graph, string sourceNodeId, string baseNodeId);

    bool DeleteEdge(TransformationGraphDocument graph, string edgeId);

    bool DeleteUnusedNode(TransformationGraphDocument graph, string nodeId);

    void AutoLayout(TransformationGraphDocument graph);

    IReadOnlyList<GraphValidationFinding> Validate(TransformationGraphDocument graph);

    TransformationGraphPreview Generate(TransformationGraphDocument graph);
}
