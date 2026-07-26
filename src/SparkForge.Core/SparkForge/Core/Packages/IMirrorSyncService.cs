using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Packages;

public interface IMirrorSyncService
{
    Task<MirrorSyncPreview> PreviewAsync(string sourcePath, string destinationPath, bool isLiveDestination, CancellationToken cancellationToken = default(CancellationToken));

    Task<MirrorSyncResult> SyncAsync(MirrorSyncPreview preview, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken));
}
