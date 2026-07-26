using System;
using System.Collections.Generic;
using SparkForge.Core.Json;

namespace SparkForge.Core.Contracts;

public sealed class TransformationGraphDocument
{
    public SparkForgeJsonDocument SourceDocument { get; }

    public string? SourcePath { get; }

    public string? OriginalSourceJson { get; }

    public List<TransformationGraphNode> Nodes { get; } = new List<TransformationGraphNode>();

    public List<TransformationGraphEdge> Edges { get; } = new List<TransformationGraphEdge>();

    public List<UnmappedGraphEntry> UnmappedEntries { get; } = new List<UnmappedGraphEntry>();

    public TransformationGraphDocument(SparkForgeJsonDocument sourceDocument, string? sourcePath = null, string? originalSourceJson = null)
    {
        SourceDocument = sourceDocument ?? throw new ArgumentNullException("sourceDocument");
        SourcePath = sourcePath;
        OriginalSourceJson = originalSourceJson;
    }
}
