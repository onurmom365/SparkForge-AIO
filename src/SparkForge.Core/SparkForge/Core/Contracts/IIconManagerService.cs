using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IIconManagerService
{
    Task<IReadOnlyList<IconFileRecord>> ScanAsync(IReadOnlyDictionary<string, string?> roots, string? characterId = null, IProgress<JsonIndexProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken));

    IconCopyPlan PreviewCopy(string sourcePath, string destinationFolder, bool isLiveDestination);

    Task<string?> ExecuteCopyAsync(IconCopyPlan plan, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken));
}
