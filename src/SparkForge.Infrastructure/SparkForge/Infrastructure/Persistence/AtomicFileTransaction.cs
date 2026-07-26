using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Persistence;

internal sealed class AtomicFileTransaction
{
    private readonly IJsonFileOperations fileOperations;

    private readonly TimeProvider timeProvider;

    public AtomicFileTransaction(IJsonFileOperations fileOperations, TimeProvider? timeProvider = null)
    {
        this.fileOperations = fileOperations ?? throw new ArgumentNullException("fileOperations");
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<AtomicFileTransactionResult> WriteAsync(string requestedDestination, ReadOnlyMemory<byte> content, bool createBackup, bool overwriteExisting, Action<byte[], string> verify, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedDestination, "requestedDestination");
        ArgumentNullException.ThrowIfNull(verify, "verify");
        string destination = fileOperations.GetFullPath(requestedDestination);
        string temporaryPath = null;
        string backupPath = null;
        string recoveryTemporaryPath = null;
        bool destinationExisted = false;
        bool finalInstalled = false;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            destinationExisted = fileOperations.FileExists(destination);
            if (destinationExisted && !overwriteExisting)
            {
                throw new IOException("The destination already exists and overwrite was not approved.");
            }
            string text = Path.GetDirectoryName(destination) ?? throw new InvalidOperationException("The destination has no parent directory.");
            fileOperations.CreateDirectory(text);
            temporaryPath = BuildTemporaryPath(text, Path.GetFileName(destination));
            await fileOperations.WriteAllBytesAndFlushAsync(temporaryPath, content, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            verify(fileOperations.ReadAllBytes(temporaryPath), "temporary");
            if (destinationExisted)
            {
                if (createBackup)
                {
                    backupPath = BuildBackupPath(destination);
                    fileOperations.CopyFile(destination, backupPath, overwrite: false);
                }
                fileOperations.ReplaceFile(temporaryPath, destination);
            }
            else
            {
                fileOperations.MoveFile(temporaryPath, destination);
            }
            finalInstalled = true;
            temporaryPath = null;
            verify(fileOperations.ReadAllBytes(destination), "final");
            return new AtomicFileTransactionResult(Success: true, destination, backupPath, null, null);
        }
        catch (Exception exception)
        {
            string recoveryError = TryRestoreOriginal(destination, destinationExisted, finalInstalled, backupPath, ref recoveryTemporaryPath);
            TryDelete(temporaryPath);
            TryDelete(recoveryTemporaryPath);
            return new AtomicFileTransactionResult(Success: false, destination, backupPath, exception, recoveryError);
        }
    }

    private string BuildBackupPath(string destination)
    {
        string text = timeProvider.GetUtcNow().UtcDateTime.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture);
        string text2 = destination + ".backup_" + text;
        string text3 = text2;
        int num = 2;
        while (fileOperations.FileExists(text3))
        {
            text3 = $"{text2}_{num}";
            num++;
        }
        return text3;
    }

    private static string BuildTemporaryPath(string directory, string fileName)
    {
        return Path.Combine(directory, $".{fileName}.{Guid.NewGuid():N}.tmp");
    }

    private string? TryRestoreOriginal(string destination, bool destinationExisted, bool finalInstalled, string? backupPath, ref string? recoveryTemporaryPath)
    {
        if (!finalInstalled)
        {
            return null;
        }
        try
        {
            if (!destinationExisted)
            {
                if (fileOperations.FileExists(destination))
                {
                    fileOperations.DeleteFile(destination);
                }
                return null;
            }
            if (backupPath == null || !fileOperations.FileExists(backupPath))
            {
                return "The final write failed and no backup was available for automatic recovery.";
            }
            string directory = Path.GetDirectoryName(destination) ?? throw new InvalidOperationException("The destination has no parent directory.");
            recoveryTemporaryPath = BuildTemporaryPath(directory, Path.GetFileName(destination) + ".restore");
            fileOperations.CopyFile(backupPath, recoveryTemporaryPath, overwrite: false);
            fileOperations.ReplaceFile(recoveryTemporaryPath, destination);
            recoveryTemporaryPath = null;
            return null;
        }
        catch (Exception ex)
        {
            return ex.Message;
        }
    }

    private void TryDelete(string? path)
    {
        if (path == null)
        {
            return;
        }
        try
        {
            if (fileOperations.FileExists(path))
            {
                fileOperations.DeleteFile(path);
            }
        }
        catch
        {
        }
    }
}
