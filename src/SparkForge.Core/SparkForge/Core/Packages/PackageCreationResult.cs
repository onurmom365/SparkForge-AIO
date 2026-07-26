using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record PackageCreationResult(PackageTransactionStatus Status, string Message, PackageCreationPreview Preview, string? PackageRoot, string? JsonPath, string? ModJsonPath, JsonFilesRegistrationResult? Registration, bool ProjectOpened, bool RollbackAttempted, bool RollbackSucceeded, string? RecoverableStagingPath, IReadOnlyList<string> Warnings)
{
    public bool PackageCreated
    {
        get
        {
            PackageTransactionStatus status = Status;
            if ((uint)status <= 1u || status == PackageTransactionStatus.PartialResultRequiresAttention)
            {
                return true;
            }
            return false;
        }
    }

    public bool IsCompleteSuccess => Status == PackageTransactionStatus.CompleteSuccess;
}
