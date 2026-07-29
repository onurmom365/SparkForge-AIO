using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Persistence;

namespace SparkForge.Core.Contracts;

public interface IConflictRepairService
{
    ConflictRepairPreview Preview(
        JsonReferenceIndexSnapshot index,
        ConflictRecord conflict,
        string selectedPath);

    Task<AtomicJsonWriteResult> ApplyAsync(
        ConflictRepairPreview preview,
        bool approved,
        CancellationToken cancellationToken = default);

    Task<AtomicJsonWriteResult> RestoreAsync(
        string backupPath,
        string destinationPath,
        bool approved,
        CancellationToken cancellationToken = default);
}
