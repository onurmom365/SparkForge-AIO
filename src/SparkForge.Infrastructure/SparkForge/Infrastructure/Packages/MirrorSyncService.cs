using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Packages;

public sealed class MirrorSyncService : IMirrorSyncService
{
    private readonly IJsonDocumentService documents;

    private readonly IJsonWritePipeline writer;

    private readonly IMirrorClassificationService classifier;

    public MirrorSyncService(IJsonDocumentService documents, IJsonWritePipeline writer, IMirrorClassificationService classifier)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
        this.writer = writer ?? throw new ArgumentNullException("writer");
        this.classifier = classifier ?? throw new ArgumentNullException("classifier");
    }

    public async Task<MirrorSyncPreview> PreviewAsync(string sourcePath, string destinationPath, bool isLiveDestination, CancellationToken cancellationToken = default(CancellationToken))
    {
        string source = Path.GetFullPath(sourcePath);
        string destination = Path.GetFullPath(destinationPath);
        byte[] bytes = await File.ReadAllBytesAsync(source, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        documents.Load(bytes);
        IMirrorClassificationService mirrorClassificationService = classifier;
        string? fileName = Path.GetFileName(destination);
        ReadOnlyMemory<byte> proposedContent = bytes;
        IReadOnlyList<string> candidatePaths;
        if (!File.Exists(destination))
        {
            IReadOnlyList<string> readOnlyList = Array.Empty<string>();
            candidatePaths = readOnlyList;
        }
        else
        {
            IReadOnlyList<string> readOnlyList = new global::_003C_003Ez__ReadOnlySingleElementList<string>(destination);
            candidatePaths = readOnlyList;
        }
        MirrorClassificationResult mirrorClassificationResult = await mirrorClassificationService.ClassifyAsync(fileName, proposedContent, candidatePaths, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        List<string> list = new List<string> { "Mirror synchronization is directional and never automatic. Review source and destination before confirming." };
        if (mirrorClassificationResult.Classification == MirrorClassification.SameNameDifferentContents)
        {
            list.Add("The destination has the same filename but different content; overwrite requires explicit review.");
        }
        if (isLiveDestination)
        {
            list.Add("The destination is a live path and requires explicit confirmation.");
        }
        return new MirrorSyncPreview(source, destination, mirrorClassificationResult.Classification, File.Exists(destination), isLiveDestination, Convert.ToHexString(SHA256.HashData(bytes)), list);
    }

    public async Task<MirrorSyncResult> SyncAsync(MirrorSyncPreview preview, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(preview, "preview");
        if (preview.IsLiveDestination && !confirmedLiveWrite)
        {
            throw new InvalidOperationException("Live mirror synchronization requires explicit confirmation.");
        }
        byte[] array = await File.ReadAllBytesAsync(preview.SourcePath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!Convert.ToHexString(SHA256.HashData(array)).Equals(preview.SourceSha256, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("The mirror source changed after preview; refresh before syncing.");
        }
        SparkForgeJsonDocument sparkForgeJsonDocument = documents.Load(array);
        JsonEntryAddress[] requiredEntries = sparkForgeJsonDocument.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Key != "ZeroSparkVersion" && item.Value is JsonObject).SelectMany((KeyValuePair<string, JsonNode> item) => ((JsonObject)item.Value).Select<KeyValuePair<string, JsonNode>, JsonEntryAddress>((KeyValuePair<string, JsonNode> entry) => new JsonEntryAddress(item.Key, entry.Key))).ToArray();
        JsonWriteResult jsonWriteResult = await writer.WriteAsync(new JsonWriteRequest(preview.DestinationPath, sparkForgeJsonDocument, requiredEntries, preview.Warnings, sparkForgeJsonDocument.Root.Count == 1), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return jsonWriteResult.Success ? new MirrorSyncResult(Success: true, preview.DestinationPath, jsonWriteResult.BackupPath, "Mirror destination written and semantically verified.") : new MirrorSyncResult(Success: false, preview.DestinationPath, jsonWriteResult.BackupPath, jsonWriteResult.ErrorDetails?.Message ?? "Mirror synchronization failed.");
    }
}
