using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Projects;

public interface IRecoveryService
{
    Task<IReadOnlyList<RecoveryCandidate>> ListAsync(string activeJsonPath, CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> RestoreToNewFileAsync(string backupPath, string destinationPath, bool overwriteExisting, CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> RestoreOverCurrentAsync(string backupPath, string currentPath, bool explicitConfirmation, CancellationToken cancellationToken = default(CancellationToken));
}
