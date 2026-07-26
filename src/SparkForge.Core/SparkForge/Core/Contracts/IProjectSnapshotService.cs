using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IProjectSnapshotService
{
    Task<ProjectSnapshot> CaptureAsync(string name, string packageRoot, string snapshotRoot, CancellationToken cancellationToken = default(CancellationToken));

    Task<IReadOnlyList<ProjectSnapshot>> ListAsync(string snapshotRoot, CancellationToken cancellationToken = default(CancellationToken));

    Task<int> RestoreAsync(ProjectSnapshot snapshot, string destinationRoot, bool confirmedOverwrite, CancellationToken cancellationToken = default(CancellationToken));
}
