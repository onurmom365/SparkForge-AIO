using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Projects;

public interface IProjectLifecycleService
{
    PackageProject? CurrentProject { get; }

    event EventHandler? ProjectChanged;

    Task<ProjectOperationResult> OpenAsync(string path, bool discardPendingChanges = false, CancellationToken cancellationToken = default(CancellationToken));

    IReadOnlyList<ProjectJsonNode> GetDocumentTree();

    ProjectOperationResult SelectNode(JsonNodeAddress address);

    EditorValidationResult UpdateEditorText(string text);

    ProjectOperationResult ApplyEditor();

    ProjectOperationResult RevertEditor();

    Task<ExternalChangeResult> CheckExternalChangeAsync(CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> ReloadAsync(bool discardPendingChanges = false, CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> SaveAsync(bool overwriteExternalChange = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> SaveAsAsync(string destinationPath, bool overwriteExisting = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken));

    Task<IReadOnlyList<RecoveryCandidate>> RefreshRecoveryCandidatesAsync(CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> RestoreBackupToNewFileAsync(string backupPath, string destinationPath, bool overwriteExisting = false, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken));

    Task<ProjectOperationResult> RestoreBackupOverCurrentAsync(string backupPath, bool explicitConfirmation, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken));
}
