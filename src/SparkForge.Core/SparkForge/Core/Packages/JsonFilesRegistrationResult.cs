using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record JsonFilesRegistrationResult(JsonFilesRegistrationStatus Status, string Message, string JsonFilesPath, string RegistrationName, string? BackupPath, bool Changed, IReadOnlyList<string> Warnings)
{
    public bool Success
    {
        get
        {
            JsonFilesRegistrationStatus status = Status;
            if ((uint)status <= 1u)
            {
                return true;
            }
            return false;
        }
    }
}
