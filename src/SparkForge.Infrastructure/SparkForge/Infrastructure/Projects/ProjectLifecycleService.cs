using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;
using SparkForge.Core.Projects;

namespace SparkForge.Infrastructure.Projects;

public sealed class ProjectLifecycleService : IProjectLifecycleService
{
    private readonly IJsonDocumentService documentService;

    private readonly IJsonWritePipeline writePipeline;

    private readonly ProjectDocumentInspector inspector;

    private readonly IProjectClassificationService classificationService;

    private readonly IExternalChangeDetector externalChangeDetector;

    private readonly IRecoveryService recoveryService;

    private readonly TimeProvider timeProvider;

    public PackageProject? CurrentProject { get; private set; }

    public event EventHandler? ProjectChanged;

    public ProjectLifecycleService(IJsonDocumentService documentService, IJsonWritePipeline writePipeline, ProjectDocumentInspector inspector, IProjectClassificationService classificationService, IExternalChangeDetector externalChangeDetector, IRecoveryService recoveryService, TimeProvider? timeProvider = null)
    {
        this.documentService = documentService ?? throw new ArgumentNullException("documentService");
        this.writePipeline = writePipeline ?? throw new ArgumentNullException("writePipeline");
        this.inspector = inspector ?? throw new ArgumentNullException("inspector");
        this.classificationService = classificationService ?? throw new ArgumentNullException("classificationService");
        this.externalChangeDetector = externalChangeDetector ?? throw new ArgumentNullException("externalChangeDetector");
        this.recoveryService = recoveryService ?? throw new ArgumentNullException("recoveryService");
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<ProjectOperationResult> OpenAsync(string path, bool discardPendingChanges = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        if (HasPendingChanges() && !discardPendingChanges)
        {
            return ProjectOperationResult.Failed("PENDING_CHANGES", "Apply, revert, save, or explicitly discard the current changes before opening another file.");
        }
        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(path);
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return ProjectOperationResult.Failed("INVALID_PATH", ex.Message, path);
        }
        if (!File.Exists(fullPath))
        {
            return ProjectOperationResult.Failed("FILE_NOT_FOUND", "The selected JSON file does not exist.", fullPath);
        }
        try
        {
            byte[] array = await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            SparkForgeJsonDocument document = documentService.Load(array);
            ProjectClassification projectClassification = classificationService.Classify(fullPath);
            FileFingerprint baselineFingerprint = externalChangeDetector.Capture(fullPath);
            ProjectDocumentSummary summary = inspector.BuildSummary(document, fullPath, projectClassification.SourceMode);
            bool isReadOnly = IsReadOnly(fullPath);
            List<string> warnings = BuildWarnings(summary, projectClassification, isReadOnly);
            PackageProject project = new PackageProject(Path.GetFileNameWithoutExtension(fullPath), fullPath, fullPath, projectClassification, document, summary, baselineFingerprint, timeProvider.GetUtcNow(), isReadOnly, warnings);
            PackageProject packageProject = project;
            packageProject.SetRecoveryCandidates(await recoveryService.ListAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false));
            CurrentProject = project;
            OnProjectChanged();
            return ProjectOperationResult.Succeeded("The JSON document was loaded without modifying the source file.", fullPath, null, warnings);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException || ex3 is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            return ProjectOperationResult.Failed("LOAD_FAILED", ex3.Message, fullPath);
        }
    }

    public IReadOnlyList<ProjectJsonNode> GetDocumentTree()
    {
        if (CurrentProject != null)
        {
            return inspector.BuildTree(CurrentProject.Document);
        }
        return Array.Empty<ProjectJsonNode>();
    }

    public ProjectOperationResult SelectNode(JsonNodeAddress address)
    {
        ArgumentNullException.ThrowIfNull(address, "address");
        if (CurrentProject == null)
        {
            return NoProject();
        }
        if (CurrentProject.HasUnappliedEditorChanges)
        {
            return ProjectOperationResult.Failed("UNAPPLIED_EDITOR", "Apply or revert the current editor text before selecting another node.");
        }
        if (!ProjectDocumentInspector.TryGetNode(CurrentProject.Document, address, out JsonNode node))
        {
            return ProjectOperationResult.Failed("NODE_NOT_FOUND", "The selected group or entry no longer exists in the in-memory document.");
        }
        CurrentProject.SelectNode(address, ProjectDocumentInspector.FormatNode(node));
        OnProjectChanged();
        return ProjectOperationResult.Succeeded("The selected node is loaded into the editor buffer.");
    }

    public EditorValidationResult UpdateEditorText(string text)
    {
        ArgumentNullException.ThrowIfNull(text, "text");
        JsonNodeAddress jsonNodeAddress = CurrentProject?.SelectedNode;
        if ((object)jsonNodeAddress == null)
        {
            return new EditorValidationResult(IsValid: false, "Select a group or entry first.", EditorBufferState.None);
        }
        JsonNode parsed;
        string error;
        bool isValid = TryParseEditorNode(text, jsonNodeAddress.IsGroup, out parsed, out error);
        CurrentProject.UpdateEditor(text, isValid, error);
        OnProjectChanged();
        return new EditorValidationResult(isValid, error, CurrentProject.EditorState);
    }

    public ProjectOperationResult ApplyEditor()
    {
        JsonNodeAddress jsonNodeAddress = CurrentProject?.SelectedNode;
        if ((object)jsonNodeAddress == null)
        {
            return NoProject("Select a group or entry before applying editor text.");
        }
        if (!TryParseEditorNode(CurrentProject.EditorText, jsonNodeAddress.IsGroup, out JsonNode parsed, out string error))
        {
            CurrentProject.UpdateEditor(CurrentProject.EditorText, isValid: false, error);
            OnProjectChanged();
            return ProjectOperationResult.Failed("INVALID_EDITOR_JSON", error);
        }
        if (jsonNodeAddress.IsGroup)
        {
            CurrentProject.Document.Root[jsonNodeAddress.GroupName] = parsed.DeepClone();
        }
        else
        {
            documentService.InsertOrReplaceEntry(CurrentProject.Document, jsonNodeAddress.GroupName, jsonNodeAddress.EntryName, parsed);
        }
        ProjectDocumentInspector.TryGetNode(CurrentProject.Document, jsonNodeAddress, out JsonNode node);
        ProjectDocumentSummary summary = inspector.BuildSummary(CurrentProject.Document, CurrentProject.CurrentSaveDestination, CurrentProject.Classification.SourceMode);
        CurrentProject.MarkEditorApplied(ProjectDocumentInspector.FormatNode(node), summary);
        OnProjectChanged();
        return ProjectOperationResult.Succeeded("Editor text was applied to the in-memory document. It has not been saved to disk.");
    }

    public ProjectOperationResult RevertEditor()
    {
        if (CurrentProject == null)
        {
            return NoProject();
        }
        CurrentProject.RevertEditor();
        OnProjectChanged();
        return ProjectOperationResult.Succeeded("The editor buffer was reverted to the applied in-memory node. No disk file was changed.");
    }

    public Task<ExternalChangeResult> CheckExternalChangeAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (CurrentProject == null)
        {
            return Task.FromResult(new ExternalChangeResult(ExternalChangeKind.None, null, ContentMatchesBaseline: false, ContentMatchesInMemoryDocument: false, "No project is loaded."));
        }
        ExternalChangeResult externalChangeResult = externalChangeDetector.Detect(CurrentProject.CurrentSaveDestination, CurrentProject.BaselineFingerprint, CurrentProject.WasObservedMissing, documentService.Serialize(CurrentProject.Document));
        if ((object)externalChangeResult.DiskFingerprint != null)
        {
            try
            {
                SparkForgeJsonDocument sparkForgeJsonDocument = documentService.Load(File.ReadAllBytes(CurrentProject.CurrentSaveDestination));
                externalChangeResult = externalChangeResult with
                {
                    ContentMatchesInMemoryDocument = JsonSemanticComparer.AreEquivalent(CurrentProject.Document.Root, sparkForgeJsonDocument.Root)
                };
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
            {
                externalChangeResult = externalChangeResult with
                {
                    ContentMatchesInMemoryDocument = false
                };
            }
        }
        if (externalChangeResult.Kind == ExternalChangeKind.TimestampOnly && (object)externalChangeResult.DiskFingerprint != null)
        {
            CurrentProject.AcceptTimestampOnlyFingerprint(externalChangeResult.DiskFingerprint);
        }
        else
        {
            CurrentProject.SetExternalChange(externalChangeResult.Kind, externalChangeResult.RequiresResolution ? externalChangeResult.Message : null);
        }
        OnProjectChanged();
        return Task.FromResult(externalChangeResult);
    }

    public async Task<ProjectOperationResult> ReloadAsync(bool discardPendingChanges = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        if (CurrentProject == null)
        {
            return NoProject();
        }
        if (HasPendingChanges() && !discardPendingChanges)
        {
            return ProjectOperationResult.Failed("PENDING_CHANGES", "Reload would discard applied or unapplied changes and requires explicit confirmation.");
        }
        string path = CurrentProject.CurrentSaveDestination;
        if (!File.Exists(path))
        {
            CurrentProject.SetExternalChange(ExternalChangeKind.Deleted, "The active JSON file is missing.");
            OnProjectChanged();
            return ProjectOperationResult.Failed("FILE_MISSING", "The active JSON file is missing.", path);
        }
        try
        {
            byte[] array = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            SparkForgeJsonDocument document = documentService.Load(array);
            FileFingerprint fingerprint = externalChangeDetector.Capture(path);
            ProjectDocumentSummary summary = inspector.BuildSummary(document, path, CurrentProject.Classification.SourceMode);
            CurrentProject.ReplaceFromDisk(document, summary, fingerprint, timeProvider.GetUtcNow(), IsReadOnly(path));
            await RefreshRecoveryCandidatesAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            OnProjectChanged();
            return ProjectOperationResult.Succeeded("The project was reloaded from disk.", path);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            CurrentProject.MarkFatalError(ex.Message);
            OnProjectChanged();
            return ProjectOperationResult.Failed("RELOAD_FAILED", ex.Message, path);
        }
    }

    public Task<ProjectOperationResult> SaveAsync(bool overwriteExternalChange = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        return SaveToAsync(CurrentProject?.CurrentSaveDestination, isSaveAs: false, overwriteExisting: true, overwriteExternalChange, allowLiveGameDestination, cancellationToken);
    }

    public Task<ProjectOperationResult> SaveAsAsync(string destinationPath, bool overwriteExisting = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        return SaveToAsync(destinationPath, isSaveAs: true, overwriteExisting, overwriteExternalChange: false, allowLiveGameDestination, cancellationToken);
    }

    public async Task<IReadOnlyList<RecoveryCandidate>> RefreshRecoveryCandidatesAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        if (CurrentProject == null)
        {
            return Array.Empty<RecoveryCandidate>();
        }
        IReadOnlyList<RecoveryCandidate> readOnlyList = await recoveryService.ListAsync(CurrentProject.CurrentSaveDestination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        CurrentProject.SetRecoveryCandidates(readOnlyList);
        OnProjectChanged();
        return readOnlyList;
    }

    public async Task<ProjectOperationResult> RestoreBackupToNewFileAsync(string backupPath, string destinationPath, bool overwriteExisting = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        ProjectClassification projectClassification;
        try
        {
            projectClassification = classificationService.Classify(destinationPath);
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return ProjectOperationResult.Failed("INVALID_PATH", ex.Message, destinationPath);
        }
        if (projectClassification.IsInsideLiveGameTree && !allowLiveGameDestination)
        {
            return LiveGameBlocked(destinationPath);
        }
        return await recoveryService.RestoreToNewFileAsync(backupPath, destinationPath, overwriteExisting, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<ProjectOperationResult> RestoreBackupOverCurrentAsync(string backupPath, bool explicitConfirmation, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken))
    {
        if (CurrentProject == null)
        {
            return NoProject();
        }
        if (CurrentProject.IsInsideLiveGameTree && !allowLiveGameDestination)
        {
            return LiveGameBlocked(CurrentProject.CurrentSaveDestination);
        }
        ProjectOperationResult result = await recoveryService.RestoreOverCurrentAsync(backupPath, CurrentProject.CurrentSaveDestination, explicitConfirmation, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (result.Success)
        {
            await CompleteVerifiedDiskStateAsync(CurrentProject.CurrentSaveDestination, result.BackupPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            await RefreshRecoveryCandidatesAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        return result;
    }

    private async Task<ProjectOperationResult> SaveToAsync(string? destinationPath, bool isSaveAs, bool overwriteExisting, bool overwriteExternalChange, bool allowLiveGameDestination, CancellationToken cancellationToken)
    {
        if (CurrentProject == null || string.IsNullOrWhiteSpace(destinationPath))
        {
            return NoProject();
        }
        if (CurrentProject.HasUnappliedEditorChanges)
        {
            return ProjectOperationResult.Failed("UNAPPLIED_EDITOR", "Saving does not apply editor text. Apply or revert the editor buffer first.");
        }
        string destination;
        try
        {
            destination = Path.GetFullPath(destinationPath);
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return ProjectOperationResult.Failed("INVALID_PATH", ex.Message, destinationPath);
        }
        if (classificationService.Classify(destination).IsInsideLiveGameTree && !allowLiveGameDestination)
        {
            return LiveGameBlocked(destination);
        }
        if (isSaveAs && File.Exists(destination) && !overwriteExisting)
        {
            return ProjectOperationResult.Failed("DESTINATION_EXISTS", "Save As will not overwrite an existing file without explicit confirmation.", destination);
        }
        if (!isSaveAs)
        {
            ExternalChangeResult externalChangeResult = await CheckExternalChangeAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (externalChangeResult.RequiresResolution && !overwriteExternalChange)
            {
                CurrentProject.MarkSaveConflict(externalChangeResult.Message);
                OnProjectChanged();
                return ProjectOperationResult.Failed("EXTERNAL_CHANGE_CONFLICT", externalChangeResult.Message, destination);
            }
        }
        CurrentProject.MarkSaveStarted();
        OnProjectChanged();
        try
        {
            JsonWriteResult writeResult = await writePipeline.WriteAsync(new JsonWriteRequest(destination, CurrentProject.Document, GetEntryAddresses(CurrentProject.Document), CurrentProject.Warnings), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!writeResult.Success)
            {
                string message = writeResult.ErrorDetails?.Message ?? "The JSON write failed verification.";
                CurrentProject.MarkSaveFailed(message);
                OnProjectChanged();
                return ProjectOperationResult.Failed(writeResult.ErrorDetails?.Code ?? "SAVE_FAILED", message, writeResult.Destination, writeResult.BackupPath, writeResult.ValidationWarnings);
            }
            await CompleteVerifiedDiskStateAsync(writeResult.Destination, writeResult.BackupPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            await RefreshRecoveryCandidatesAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            OnProjectChanged();
            return ProjectOperationResult.Succeeded("The in-memory document was saved, reopened, and verified.", writeResult.Destination, writeResult.BackupPath, writeResult.ValidationWarnings);
        }
        catch (OperationCanceledException)
        {
            CurrentProject.MarkSaveFailed("The save was cancelled.");
            OnProjectChanged();
            throw;
        }
        catch (Exception ex3) when (((ex3 is IOException || ex3 is UnauthorizedAccessException || ex3 is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            CurrentProject.MarkSaveFailed(ex3.Message);
            OnProjectChanged();
            return ProjectOperationResult.Failed("SAVE_FAILED", ex3.Message, destination);
        }
    }

    private async Task CompleteVerifiedDiskStateAsync(string destination, string? backupPath, CancellationToken cancellationToken)
    {
        byte[] array = await File.ReadAllBytesAsync(destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        SparkForgeJsonDocument sparkForgeJsonDocument = documentService.Load(array);
        ProjectClassification projectClassification = classificationService.Classify(destination);
        ProjectDocumentSummary summary = inspector.BuildSummary(sparkForgeJsonDocument, destination, projectClassification.SourceMode);
        FileFingerprint fingerprint = externalChangeDetector.Capture(destination);
        bool isReadOnly = IsReadOnly(destination);
        CurrentProject.CompleteVerifiedSave(destination, projectClassification, sparkForgeJsonDocument, summary, fingerprint, timeProvider.GetUtcNow(), backupPath, isReadOnly);
        CurrentProject.SetWarnings(BuildWarnings(summary, projectClassification, isReadOnly));
    }

    private bool TryParseEditorNode(string text, bool requireObject, out JsonNode? parsed, out string? error)
    {
        try
        {
            documentService.Load(Encoding.UTF8.GetBytes("{\"Selected\":" + text + "}")).Root.TryGetPropertyValue("Selected", out parsed);
            if (requireObject && !(parsed is JsonObject))
            {
                error = "A selected group must remain a JSON object.";
                return false;
            }
            parsed = parsed?.DeepClone();
            error = null;
            return true;
        }
        catch (JsonDocumentFormatException ex)
        {
            parsed = null;
            error = ex.Message;
            return false;
        }
    }

    private bool HasPendingChanges()
    {
        if (CurrentProject != null)
        {
            if (!CurrentProject.IsDirty)
            {
                return CurrentProject.HasUnappliedEditorChanges;
            }
            return true;
        }
        return false;
    }

    private static bool IsReadOnly(string path)
    {
        if (File.Exists(path))
        {
            return File.GetAttributes(path).HasFlag(FileAttributes.ReadOnly);
        }
        return false;
    }

    private static List<string> BuildWarnings(ProjectDocumentSummary summary, ProjectClassification classification, bool isReadOnly)
    {
        List<string> list = new List<string>();
        if (summary.IsEmptyShell)
        {
            list.Add("This document contains only ZeroSparkVersion and cannot be saved as a successful output.");
        }
        if (summary.UnknownActionCount > 0)
        {
            list.Add("Unknown actions or non-object groups are preserved and remain editable without schema normalization.");
        }
        if (isReadOnly)
        {
            list.Add("The active JSON is read-only. Use Save As or change permissions before saving.");
        }
        if (classification.IsInsideLiveGameTree)
        {
            list.Add("The active destination is inside the configured live game tree. Saving requires explicit confirmation.");
        }
        return list;
    }

    private static JsonEntryAddress[] GetEntryAddresses(SparkForgeJsonDocument document)
    {
        return (from @group in document.Root
                where !string.Equals(@group.Key, "ZeroSparkVersion", StringComparison.Ordinal)
                where @group.Value is JsonObject
                select @group).SelectMany((KeyValuePair<string, JsonNode> group) => ((JsonObject)group.Value).Select<KeyValuePair<string, JsonNode>, JsonEntryAddress>((KeyValuePair<string, JsonNode> entry) => new JsonEntryAddress(group.Key, entry.Key))).ToArray();
    }

    private static ProjectOperationResult NoProject(string? message = null)
    {
        return ProjectOperationResult.Failed("NO_PROJECT", message ?? "No project is loaded.");
    }

    private static ProjectOperationResult LiveGameBlocked(string destination)
    {
        return ProjectOperationResult.Failed("LIVE_GAME_CONFIRMATION_REQUIRED", "The destination is inside the configured live game tree. Explicit confirmation is required.", Path.GetFullPath(destination));
    }

    private void OnProjectChanged()
    {
        this.ProjectChanged?.Invoke(this, EventArgs.Empty);
    }
}
