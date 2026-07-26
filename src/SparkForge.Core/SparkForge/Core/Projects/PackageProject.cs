using System;
using System.Collections.Generic;
using System.IO;
using SparkForge.Core.Json;

namespace SparkForge.Core.Projects;

public sealed class PackageProject
{
    public string DisplayName { get; private set; }

    public string SourceJsonPath { get; }

    public string CurrentSaveDestination { get; private set; }

    public ProjectClassification Classification { get; private set; }

    public SparkForgeJsonDocument Document { get; private set; }

    public ProjectDocumentSummary Summary { get; private set; }

    public FileFingerprint BaselineFingerprint { get; private set; }

    public DateTimeOffset LoadedAtUtc { get; private set; }

    public DateTimeOffset? LastSuccessfulSaveTimeUtc { get; private set; }

    public string? LastBackupPath { get; private set; }

    public IReadOnlyList<RecoveryCandidate> RecoveryCandidates { get; private set; } = Array.Empty<RecoveryCandidate>();

    public IReadOnlyList<string> Warnings { get; private set; }

    public string? TemplateProvenance { get; private set; }

    public ProjectAvailabilityState AvailabilityState { get; private set; }

    public EditorBufferState EditorState { get; private set; }

    public DocumentPersistenceState PersistenceState { get; private set; }

    public ExternalChangeKind ExternalChangeState { get; private set; }

    public JsonNodeAddress? SelectedNode { get; private set; }

    public string EditorText { get; private set; } = string.Empty;

    public string AppliedNodeText { get; private set; } = string.Empty;

    public string? EditorValidationError { get; private set; }

    public string? LastError { get; private set; }

    public bool IsReadOnly { get; private set; }

    public bool WasObservedMissing { get; private set; }

    public bool IsDirty
    {
        get
        {
            DocumentPersistenceState persistenceState = PersistenceState;
            if (persistenceState == DocumentPersistenceState.Dirty || (uint)(persistenceState - 4) <= 1u)
            {
                return true;
            }
            return false;
        }
    }

    public bool HasUnappliedEditorChanges
    {
        get
        {
            EditorBufferState editorState = EditorState;
            if ((uint)(editorState - 2) <= 1u)
            {
                return true;
            }
            return false;
        }
    }

    public bool IsEmptyShell => Summary.IsEmptyShell;

    public bool IsInsideLiveGameTree => Classification.IsInsideLiveGameTree;

    public PackageProject(string displayName, string sourceJsonPath, string currentSaveDestination, ProjectClassification classification, SparkForgeJsonDocument document, ProjectDocumentSummary summary, FileFingerprint baselineFingerprint, DateTimeOffset loadedAtUtc, bool isReadOnly, IReadOnlyList<string>? warnings = null)
    {
        DisplayName = displayName;
        SourceJsonPath = sourceJsonPath;
        CurrentSaveDestination = currentSaveDestination;
        Classification = classification;
        Document = document;
        Summary = summary;
        BaselineFingerprint = baselineFingerprint;
        LoadedAtUtc = loadedAtUtc;
        IsReadOnly = isReadOnly;
        Warnings = warnings ?? Array.Empty<string>();
    }

    public void SelectNode(JsonNodeAddress address, string formattedJson)
    {
        SelectedNode = address;
        AppliedNodeText = formattedJson;
        EditorText = formattedJson;
        EditorValidationError = null;
        EditorState = EditorBufferState.Clean;
    }

    public void UpdateEditor(string text, bool isValid, string? validationError)
    {
        EditorText = text;
        EditorValidationError = validationError;
        EditorState = (string.Equals(text, AppliedNodeText, StringComparison.Ordinal) ? EditorBufferState.Clean : (isValid ? EditorBufferState.UnappliedValid : EditorBufferState.UnappliedInvalid));
    }

    public void RevertEditor()
    {
        EditorText = AppliedNodeText;
        EditorValidationError = null;
        EditorState = (((object)SelectedNode != null) ? EditorBufferState.Clean : EditorBufferState.None);
    }

    public void MarkEditorApplied(string formattedJson, ProjectDocumentSummary summary)
    {
        AppliedNodeText = formattedJson;
        EditorText = formattedJson;
        EditorValidationError = null;
        EditorState = EditorBufferState.Clean;
        Summary = summary;
        PersistenceState = DocumentPersistenceState.Dirty;
        LastError = null;
    }

    public void MarkDocumentMutated(ProjectDocumentSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary, "summary");
        Summary = summary;
        PersistenceState = DocumentPersistenceState.Dirty;
        LastError = null;
    }

    public void MarkSaveStarted()
    {
        PersistenceState = DocumentPersistenceState.SaveInProgress;
        LastError = null;
    }

    public void MarkSaveConflict(string message)
    {
        PersistenceState = DocumentPersistenceState.SaveConflict;
        LastError = message;
    }

    public void MarkSaveFailed(string message)
    {
        PersistenceState = DocumentPersistenceState.SaveFailed;
        LastError = message;
    }

    public void CompleteVerifiedSave(string destination, ProjectClassification classification, SparkForgeJsonDocument reloadedDocument, ProjectDocumentSummary summary, FileFingerprint fingerprint, DateTimeOffset savedAtUtc, string? backupPath, bool isReadOnly)
    {
        CurrentSaveDestination = destination;
        DisplayName = Path.GetFileNameWithoutExtension(destination);
        Classification = classification;
        Document = reloadedDocument;
        Summary = summary;
        BaselineFingerprint = fingerprint;
        LastSuccessfulSaveTimeUtc = savedAtUtc;
        LastBackupPath = backupPath;
        IsReadOnly = isReadOnly;
        PersistenceState = DocumentPersistenceState.SavedVerified;
        ExternalChangeState = ExternalChangeKind.None;
        AvailabilityState = ProjectAvailabilityState.Loaded;
        WasObservedMissing = false;
        LastError = null;
    }

    public void ReplaceFromDisk(SparkForgeJsonDocument document, ProjectDocumentSummary summary, FileFingerprint fingerprint, DateTimeOffset loadedAtUtc, bool isReadOnly)
    {
        Document = document;
        Summary = summary;
        BaselineFingerprint = fingerprint;
        LoadedAtUtc = loadedAtUtc;
        IsReadOnly = isReadOnly;
        PersistenceState = DocumentPersistenceState.Clean;
        ExternalChangeState = ExternalChangeKind.None;
        AvailabilityState = ProjectAvailabilityState.Loaded;
        WasObservedMissing = false;
        SelectedNode = null;
        AppliedNodeText = string.Empty;
        EditorText = string.Empty;
        EditorState = EditorBufferState.None;
        EditorValidationError = null;
        LastError = null;
    }

    public void SetExternalChange(ExternalChangeKind kind, string? message = null)
    {
        ExternalChangeState = kind;
        AvailabilityState = ((kind == ExternalChangeKind.Deleted) ? ProjectAvailabilityState.FileMissing : ProjectAvailabilityState.Loaded);
        WasObservedMissing |= kind == ExternalChangeKind.Deleted;
        LastError = message;
    }

    public void AcceptTimestampOnlyFingerprint(FileFingerprint fingerprint)
    {
        BaselineFingerprint = fingerprint;
        ExternalChangeState = ExternalChangeKind.TimestampOnly;
    }

    public void SetRecoveryCandidates(IReadOnlyList<RecoveryCandidate> candidates)
    {
        RecoveryCandidates = candidates;
    }

    public void SetWarnings(IReadOnlyList<string> warnings)
    {
        Warnings = warnings;
    }

    public void SetTemplateProvenance(string? templateName)
    {
        TemplateProvenance = templateName;
    }

    public void MarkFatalError(string message)
    {
        AvailabilityState = ProjectAvailabilityState.FatalError;
        LastError = message;
    }
}
