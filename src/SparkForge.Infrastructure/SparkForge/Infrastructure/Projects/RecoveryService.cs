using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;
using SparkForge.Core.Projects;

namespace SparkForge.Infrastructure.Projects;

public sealed class RecoveryService : IRecoveryService
{
    private readonly IJsonDocumentService documentService;

    private readonly IJsonWritePipeline writePipeline;

    private readonly ProjectDocumentInspector inspector;

    public RecoveryService(IJsonDocumentService documentService, IJsonWritePipeline writePipeline, ProjectDocumentInspector inspector)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        this.writePipeline = writePipeline ?? throw new ArgumentNullException("writePipeline");
        this.inspector = inspector ?? throw new ArgumentNullException("inspector");
    }

    public async Task<IReadOnlyList<RecoveryCandidate>> ListAsync(string activeJsonPath, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(activeJsonPath, "activeJsonPath");
        string fullPath = Path.GetFullPath(activeJsonPath);
        string directoryName = Path.GetDirectoryName(fullPath);
        if (directoryName == null || !Directory.Exists(directoryName))
        {
            return Array.Empty<RecoveryCandidate>();
        }
        List<RecoveryCandidate> candidates = new List<RecoveryCandidate>();
        foreach (string path in Directory.EnumerateFiles(directoryName, Path.GetFileName(fullPath) + ".backup_*", SearchOption.TopDirectoryOnly))
        {
            cancellationToken.ThrowIfCancellationRequested();
            FileInfo info = new FileInfo(path);
            ProjectDocumentSummary summary = null;
            string previewError = null;
            try
            {
                byte[] array = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                SparkForgeJsonDocument document = documentService.Load(array);
                summary = inspector.BuildSummary(document, path, ProjectSourceMode.Unknown);
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                previewError = ex.Message;
            }
            candidates.Add(new RecoveryCandidate(path, info.LastWriteTimeUtc, info.Length, summary, previewError, IsLatest: false));
        }
        return candidates.OrderByDescending((RecoveryCandidate candidate) => candidate.LastWriteTimeUtc).ToArray().Select((RecoveryCandidate candidate, int index) => candidate with
        {
            IsLatest = (index == 0)
        })
            .ToArray();
    }

    public async Task<ProjectOperationResult> RestoreToNewFileAsync(string backupPath, string destinationPath, bool overwriteExisting, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath, "backupPath");
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath, "destinationPath");
        string fullPath = Path.GetFullPath(destinationPath);
        if (File.Exists(fullPath) && !overwriteExisting)
        {
            return ProjectOperationResult.Failed("DESTINATION_EXISTS", "The recovery destination already exists and overwrite was not confirmed.", fullPath);
        }
        return await RestoreAsync(backupPath, fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<ProjectOperationResult> RestoreOverCurrentAsync(string backupPath, string currentPath, bool explicitConfirmation, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(backupPath, "backupPath");
        ArgumentException.ThrowIfNullOrWhiteSpace(currentPath, "currentPath");
        string fullPath = Path.GetFullPath(currentPath);
        if (!explicitConfirmation)
        {
            return ProjectOperationResult.Failed("RESTORE_CONFIRMATION_REQUIRED", "Replacing the active file requires explicit confirmation and a safety backup.", fullPath);
        }
        return await RestoreAsync(backupPath, fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<ProjectOperationResult> RestoreAsync(string backupPath, string destination, CancellationToken cancellationToken)
    {
        _ = 1;
        try
        {
            string fullPath = Path.GetFullPath(backupPath);
            if (!File.Exists(fullPath))
            {
                return ProjectOperationResult.Failed("BACKUP_MISSING", "The selected recovery file no longer exists.", destination);
            }
            if (string.Equals(fullPath, destination, StringComparison.OrdinalIgnoreCase))
            {
                return ProjectOperationResult.Failed("INVALID_RECOVERY_DESTINATION", "A recovery file cannot be restored over itself.", destination);
            }
            byte[] array = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            SparkForgeJsonDocument document = documentService.Load(array);
            JsonWriteResult jsonWriteResult = await writePipeline.WriteAsync(new JsonWriteRequest(destination, document, GetEntryAddresses(document)), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            return jsonWriteResult.Success ? ProjectOperationResult.Succeeded("The recovery document was written and verified.", jsonWriteResult.Destination, jsonWriteResult.BackupPath, jsonWriteResult.ValidationWarnings) : ProjectOperationResult.Failed(jsonWriteResult.ErrorDetails?.Code ?? "RECOVERY_WRITE_FAILED", jsonWriteResult.ErrorDetails?.Message ?? "The recovery write failed.", jsonWriteResult.Destination, jsonWriteResult.BackupPath, jsonWriteResult.ValidationWarnings);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            return ProjectOperationResult.Failed("RECOVERY_FAILED", ex.Message, destination);
        }
    }

    private static JsonEntryAddress[] GetEntryAddresses(SparkForgeJsonDocument document)
    {
        return (from @group in document.Root
                where !string.Equals(@group.Key, "ZeroSparkVersion", StringComparison.Ordinal)
                where @group.Value is JsonObject
                select @group).SelectMany((KeyValuePair<string, JsonNode> group) => ((JsonObject)group.Value).Select<KeyValuePair<string, JsonNode>, JsonEntryAddress>((KeyValuePair<string, JsonNode> entry) => new JsonEntryAddress(group.Key, entry.Key))).ToArray();
    }
}
