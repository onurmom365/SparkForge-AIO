using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Packages;

public interface IMirrorClassificationService
{
    Task<MirrorClassificationResult> ClassifyAsync(string proposedFileName, ReadOnlyMemory<byte> proposedContent, IReadOnlyList<string> candidatePaths, CancellationToken cancellationToken = default(CancellationToken));
}
