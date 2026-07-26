using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IJsonReferenceIndexService
{
    Task<JsonReferenceIndexSnapshot> ScanAsync(IReadOnlyList<JsonScanRoot> roots, IProgress<JsonIndexProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken));

    IReadOnlyList<JsonReference> FindReferences(JsonReferenceIndexSnapshot index, string characterId);
}
