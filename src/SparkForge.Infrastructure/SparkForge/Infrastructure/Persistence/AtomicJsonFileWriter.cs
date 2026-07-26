using System;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Persistence;

public sealed class AtomicJsonFileWriter : IAtomicJsonFileWriter
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly AtomicFileTransaction transaction;

    public AtomicJsonFileWriter(IJsonFileOperations fileOperations, TimeProvider? timeProvider = null)
    {
        transaction = new AtomicFileTransaction(fileOperations, timeProvider);
    }

    public async Task<AtomicJsonWriteResult> WriteAsync(AtomicJsonWriteRequest request, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        ArgumentNullException.ThrowIfNull(request.Document, "request.Document");
        JsonNode expected = request.Document.DeepClone();
        byte[] array = JsonSerializer.SerializeToUtf8Bytes(expected, SerializerOptions);
        AtomicFileTransactionResult atomicFileTransactionResult = await transaction.WriteAsync(request.DestinationPath, array, request.CreateBackup, request.OverwriteExisting, Verify, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (atomicFileTransactionResult.Success)
        {
            return new AtomicJsonWriteResult(Success: true, atomicFileTransactionResult.Destination, atomicFileTransactionResult.BackupPath, null, null, null);
        }
        return new AtomicJsonWriteResult(Success: false, atomicFileTransactionResult.Destination, atomicFileTransactionResult.BackupPath, (atomicFileTransactionResult.Exception is OperationCanceledException) ? "WRITE_CANCELLED" : "WRITE_FAILED", atomicFileTransactionResult.Exception?.Message, atomicFileTransactionResult.RecoveryError);
        void Verify(byte[] bytes, string stage)
        {
            JsonNode right;
            try
            {
                right = JsonNode.Parse(bytes) ?? throw new InvalidDataException("The " + stage + " JSON contains null.");
            }
            catch (JsonException innerException)
            {
                throw new InvalidDataException("The " + stage + " JSON could not be parsed.", innerException);
            }
            if (!JsonSemanticComparer.AreEquivalent(expected, right))
            {
                throw new InvalidDataException("The " + stage + " JSON does not semantically match the requested document.");
            }
        }
    }
}
