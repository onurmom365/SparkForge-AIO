using System;
using SparkForge.Core.Contracts;

namespace SparkForge.App.Controls;

public sealed class GraphEdgeSelectedEventArgs(TransformationGraphEdge edge) : EventArgs
{
    public TransformationGraphEdge Edge { get; } = edge;
}
