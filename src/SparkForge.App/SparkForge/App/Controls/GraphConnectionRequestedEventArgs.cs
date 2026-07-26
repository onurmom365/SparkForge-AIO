using System;
using SparkForge.Core.Contracts;

namespace SparkForge.App.Controls;

public sealed class GraphConnectionRequestedEventArgs(TransformationGraphNode source, TransformationGraphNode result) : EventArgs
{
    public TransformationGraphNode Source { get; } = source;

    public TransformationGraphNode Result { get; } = result;
}
