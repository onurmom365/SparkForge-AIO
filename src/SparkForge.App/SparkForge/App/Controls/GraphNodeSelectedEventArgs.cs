using System;
using SparkForge.Core.Contracts;

namespace SparkForge.App.Controls;

public sealed class GraphNodeSelectedEventArgs(TransformationGraphNode node) : EventArgs
{
    public TransformationGraphNode Node { get; } = node;
}
