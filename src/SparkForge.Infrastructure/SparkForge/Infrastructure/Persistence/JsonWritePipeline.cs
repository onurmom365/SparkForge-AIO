using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Persistence;

public sealed class JsonWritePipeline : IJsonWritePipeline
{
    private readonly IJsonDocumentService documentService;

    private readonly AtomicFileTransaction transaction;

    public JsonWritePipeline(IJsonDocumentService documentService, IJsonFileOperations fileOperations, TimeProvider? timeProvider = null)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        transaction = new AtomicFileTransaction(fileOperations ?? throw new ArgumentNullException("fileOperations"), timeProvider);
    }

    public async Task<JsonWriteResult> WriteAsync(JsonWriteRequest request, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        ArgumentException.ThrowIfNullOrWhiteSpace(request.DestinationPath, "request.DestinationPath");
        ArgumentNullException.ThrowIfNull(request.Document, "request.Document");
        ArgumentNullException.ThrowIfNull(request.RequiredEntries, "request.RequiredEntries");
        string destination = Path.GetFullPath(request.DestinationPath);
        string[] warnings = request.ValidationWarnings?.ToArray() ?? Array.Empty<string>();
        if (documentService.IsEmptyShell(request.Document) && !request.AllowVerifiedEmptyShell)
        {
            return Failure(destination, null, warnings, "EMPTY_SHELL", "The document contains only ZeroSparkVersion and was not written.");
        }
        AtomicFileTransactionResult atomicFileTransactionResult = await transaction.WriteAsync(destination, documentService.Serialize(request.Document), request.CreateBackup, overwriteExisting: true, delegate (byte[] bytes, string stage)
        {
            VerifyDocument(request, documentService.Load(bytes), stage);
        }, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!atomicFileTransactionResult.Success)
        {
            return Failure(destination, atomicFileTransactionResult.BackupPath, warnings, (atomicFileTransactionResult.Exception is OperationCanceledException) ? "WRITE_CANCELLED" : "WRITE_FAILED", atomicFileTransactionResult.Exception?.Message ?? "The atomic write failed.", atomicFileTransactionResult.Exception, atomicFileTransactionResult.RecoveryError);
        }
        JsonEntryAddress[] array = request.RequiredEntries.Distinct().ToArray();
        string[] writtenGroups = array.Select((JsonEntryAddress address) => address.GroupName).Distinct<string>(StringComparer.Ordinal).ToArray();
        return new JsonWriteResult(Success: true, destination, atomicFileTransactionResult.BackupPath, writtenGroups, array, warnings, null);
    }

    private void VerifyDocument(JsonWriteRequest request, SparkForgeJsonDocument actual, string stage)
    {
        if (documentService.IsEmptyShell(actual) && !request.AllowVerifiedEmptyShell)
        {
            throw new InvalidDataException("The " + stage + " file is an empty ZeroSpark shell.");
        }
        foreach (JsonEntryAddress requiredEntry in request.RequiredEntries)
        {
            if (!documentService.ContainsEntry(actual, requiredEntry))
            {
                throw new InvalidDataException($"The {stage} file is missing '{requiredEntry.GroupName}' / '{requiredEntry.EntryName}'.");
            }
        }
        if (!JsonSemanticComparer.AreEquivalent(request.Document.Root, actual.Root))
        {
            throw new InvalidDataException("The " + stage + " file does not semantically match the requested document.");
        }
    }

    private static JsonWriteResult Failure(string destination, string? backupPath, IReadOnlyList<string> warnings, string code, string message, Exception? exception = null, string? recoveryError = null)
    {
        return JsonWriteResult.Failed(destination, backupPath, warnings, new JsonWriteErrorDetails(code, message, exception?.GetType().FullName, recoveryError));
    }
}
