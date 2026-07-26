using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.App.Services;
using SparkForge.Core.Packages;
using SparkForge.Core.Projects;
using SparkForge.Core.Settings;

namespace SparkForge.App.ViewModels;

public sealed class ProjectWorkspaceViewModel : INotifyPropertyChanged
{
    private const int MaximumRecentProjects = 10;

    private readonly IProjectLifecycleService lifecycle;

    private readonly ISettingsStore settingsStore;

    private readonly IProjectDialogService dialogs;

    private readonly IPackageCreationService? packageCreation;

    private readonly IPackageRoutingService? packageRouting;

    private readonly IBuiltInTemplateCatalog? templateCatalog;

    private readonly ICreatePackageDialogService? createPackageDialogs;

    private readonly SynchronizationContext? synchronizationContext;

    private SparkForgeSettings settings;

    private string editorText = string.Empty;

    private string statusMessage = "Open a copied ZeroSpark JSON to begin.";

    private RecoveryCandidate? selectedRecoveryCandidate;

    private RecentProject? selectedRecentProject;

    private bool suppressEditorUpdate;

    public ObservableCollection<ProjectJsonNode> DocumentTree { get; } = new ObservableCollection<ProjectJsonNode>();

    public ObservableCollection<RecoveryCandidate> RecoveryCandidates { get; } = new ObservableCollection<RecoveryCandidate>();

    public ObservableCollection<RecentProject> RecentProjects { get; } = new ObservableCollection<RecentProject>();

    public PackageProject? Project => lifecycle.CurrentProject;

    public bool HasProject => Project != null;

    public string ProjectDisplayName => Project?.DisplayName ?? "No project loaded";

    public string ProjectPath => Project?.CurrentSaveDestination ?? "Open a copied JSON file to inspect it.";

    public string SourceModeText => Project?.Classification.SourceMode.ToString() ?? "Unknown";

    public string EncodingText => Project?.Document.CharacterEncoding.ToString() ?? "—";

    public string VersionText => Project?.Summary.ZeroSparkVersion ?? "—";

    public string GroupCountText => Project?.Summary.GroupCount.ToString(CultureInfo.InvariantCulture) ?? "0";

    public string RecognizedCountText => Project?.Summary.RecognizedActionCount.ToString(CultureInfo.InvariantCulture) ?? "0";

    public string UnknownCountText => Project?.Summary.UnknownActionCount.ToString(CultureInfo.InvariantCulture) ?? "0";

    public string EmptyShellText
    {
        get
        {
            if (Project != null)
            {
                if (!Project.IsEmptyShell)
                {
                    return "No";
                }
                return "Yes";
            }
            return "—";
        }
    }

    public string LifecycleStateText
    {
        get
        {
            if (Project != null)
            {
                return $"Editor: {Project.EditorState}  |  Document: {Project.PersistenceState}  |  Disk: {Project.ExternalChangeState}  |  Availability: {Project.AvailabilityState}";
            }
            return "No project loaded";
        }
    }

    public string EditorInstruction
    {
        get
        {
            if ((object)Project?.SelectedNode != null)
            {
                return "Editing text does not change the document or disk. Apply to Document changes memory; Save writes through the verified pipeline.";
            }
            return "Select a group or entry. Editing affects only the buffer until Apply to Document is chosen.";
        }
    }

    public string EditorValidationMessage
    {
        get
        {
            object obj = Project?.EditorValidationError;
            if (obj == null)
            {
                PackageProject? project = Project;
                if (project == null || !project.HasUnappliedEditorChanges)
                {
                    return string.Empty;
                }
                obj = "Valid editor changes are not yet applied.";
            }
            return (string)obj;
        }
    }

    public string BackupPathText => Project?.LastBackupPath ?? "No backup created during this session.";

    public IReadOnlyList<string> Warnings => Project?.Warnings ?? Array.Empty<string>();

    public WindowPlacementSettings WindowPlacement => settings.WindowPlacement;

    public SparkForgeSettings Settings => settings;

    public string EditorText
    {
        get
        {
            return editorText;
        }
        set
        {
            if (SetField(ref editorText, value, "EditorText") && !suppressEditorUpdate)
            {
                lifecycle.UpdateEditorText(value);
                RefreshProjectProperties(refreshCollections: false, refreshEditor: false);
            }
        }
    }

    public string StatusMessage
    {
        get
        {
            return statusMessage;
        }
        private set
        {
            SetField(ref statusMessage, value, "StatusMessage");
        }
    }

    public RecoveryCandidate? SelectedRecoveryCandidate
    {
        get
        {
            return selectedRecoveryCandidate;
        }
        set
        {
            if (SetField(ref selectedRecoveryCandidate, value, "SelectedRecoveryCandidate"))
            {
                RaiseCommandStates();
            }
        }
    }

    public RecentProject? SelectedRecentProject
    {
        get
        {
            return selectedRecentProject;
        }
        set
        {
            SetField(ref selectedRecentProject, value, "SelectedRecentProject");
        }
    }

    public ICommand OpenCommand { get; }

    public ICommand CreatePackageCommand { get; }

    public ICommand OpenRecentCommand { get; }

    public ICommand SaveCommand { get; }

    public ICommand SaveAsCommand { get; }

    public ICommand ReloadCommand { get; }

    public ICommand CheckExternalChangeCommand { get; }

    public ICommand ApplyEditorCommand { get; }

    public ICommand RevertEditorCommand { get; }

    public ICommand SelectNodeCommand { get; }

    public ICommand RefreshRecoveryCommand { get; }

    public ICommand RestoreToNewFileCommand { get; }

    public ICommand RestoreOverCurrentCommand { get; }

    public ICommand OpenContainingFolderCommand { get; }

    public ICommand OpenBackupFolderCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ProjectWorkspaceViewModel(IProjectLifecycleService lifecycle, ISettingsStore settingsStore, IProjectDialogService dialogs, SparkForgeSettings settings, IPackageCreationService? packageCreation = null, IPackageRoutingService? packageRouting = null, IBuiltInTemplateCatalog? templateCatalog = null, ICreatePackageDialogService? createPackageDialogs = null)
    {
        ProjectWorkspaceViewModel projectWorkspaceViewModel = this;
        this.lifecycle = lifecycle ?? throw new ArgumentNullException("lifecycle");
        this.settingsStore = settingsStore ?? throw new ArgumentNullException("settingsStore");
        this.dialogs = dialogs ?? throw new ArgumentNullException("dialogs");
        this.settings = settings ?? throw new ArgumentNullException("settings");
        this.packageCreation = packageCreation;
        this.packageRouting = packageRouting;
        this.templateCatalog = templateCatalog;
        this.createPackageDialogs = createPackageDialogs;
        synchronizationContext = SynchronizationContext.Current;
        OpenCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.OpenAsync());
        CreatePackageCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.CreatePackageAsync(), (object? _) => projectWorkspaceViewModel.CanCreatePackage());
        OpenRecentCommand = new AsyncRelayCommand(OpenRecentAsync, (object? parameter) => parameter is RecentProject);
        SaveCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.SaveAsync(), (object? _) => projectWorkspaceViewModel.CanSave());
        SaveAsCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.SaveAsAsync(), (object? _) => projectWorkspaceViewModel.CanSaveAs());
        ReloadCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.ReloadAsync(), (object? _) => projectWorkspaceViewModel.HasProject);
        CheckExternalChangeCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.CheckExternalChangeAsync(), (object? _) => projectWorkspaceViewModel.HasProject);
        ApplyEditorCommand = new RelayCommand(delegate
        {
            projectWorkspaceViewModel.ApplyEditor();
        }, (object? _) => projectWorkspaceViewModel.CanApplyEditor());
        RevertEditorCommand = new RelayCommand(delegate
        {
            projectWorkspaceViewModel.RevertEditor();
        }, (object? _) => projectWorkspaceViewModel.CanRevertEditor());
        SelectNodeCommand = new RelayCommand(SelectNode, (object? parameter) => parameter is ProjectJsonNode);
        RefreshRecoveryCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.RefreshRecoveryAsync(), (object? _) => projectWorkspaceViewModel.HasProject);
        RestoreToNewFileCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.RestoreToNewFileAsync(), (object? _) => (object)projectWorkspaceViewModel.SelectedRecoveryCandidate != null);
        RestoreOverCurrentCommand = new AsyncRelayCommand((object? _) => projectWorkspaceViewModel.RestoreOverCurrentAsync(), (object? _) => (object)projectWorkspaceViewModel.SelectedRecoveryCandidate != null && projectWorkspaceViewModel.HasProject);
        OpenContainingFolderCommand = new RelayCommand(delegate
        {
            dialogs.OpenContainingFolder(projectWorkspaceViewModel.Project.CurrentSaveDestination);
        }, (object? _) => projectWorkspaceViewModel.HasProject);
        OpenBackupFolderCommand = new RelayCommand(delegate
        {
            dialogs.OpenContainingFolder(projectWorkspaceViewModel.Project.LastBackupPath);
        }, (object? _) => !string.IsNullOrWhiteSpace(projectWorkspaceViewModel.Project?.LastBackupPath));
        foreach (RecentProject recentProject in settings.RecentProjects)
        {
            RecentProjects.Add(recentProject);
        }
        lifecycle.ProjectChanged += LifecycleProjectChanged;
        if (!string.IsNullOrWhiteSpace(settingsStore.LastLoadWarning))
        {
            StatusMessage = settingsStore.LastLoadWarning;
        }
    }

    public void CaptureWindowPlacement(double left, double top, double width, double height, bool isMaximized)
    {
        settings = settings with
        {
            WindowPlacement = new WindowPlacementSettings
            {
                Left = left,
                Top = top,
                Width = width,
                Height = height,
                IsMaximized = isMaximized
            }
        };
    }

    public Task PersistSettingsAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        return settingsStore.SaveAsync(settings, cancellationToken);
    }

    public void UpdateSettings(SparkForgeSettings updatedSettings)
    {
        settings = updatedSettings ?? throw new ArgumentNullException("updatedSettings");
        OnPropertyChanged("Settings");
        OnPropertyChanged("WindowPlacement");
    }

    public void RefreshAfterDocumentMutation(ProjectDocumentSummary summary, string message)
    {
        if (Project == null)
        {
            throw new InvalidOperationException("No project is open.");
        }
        Project.MarkDocumentMutated(summary);
        StatusMessage = message;
        RefreshProjectProperties();
    }

    private async Task OpenAsync()
    {
        string text = dialogs.PickOpenJson(settings.LastOpenFolder);
        if (text != null)
        {
            await OpenPathAsync(text);
        }
    }

    private async Task CreatePackageAsync()
    {
        if (packageCreation == null || packageRouting == null || templateCatalog == null || createPackageDialogs == null)
        {
            return;
        }
        bool flag = false;
        PackageProject project = Project;
        if (project != null && (project.IsDirty || project.HasUnappliedEditorChanges))
        {
            flag = dialogs.ConfirmDiscardChanges("Opening the newly created package after verification");
            if (!flag)
            {
                return;
            }
        }
        CreatePackageViewModel viewModel = new CreatePackageViewModel(packageCreation, packageRouting.CreateProfiles(settings), templateCatalog, dialogs, flag);
        PackageCreationResult packageCreationResult = await createPackageDialogs.ShowAsync(viewModel);
        if ((object)packageCreationResult != null && packageCreationResult.PackageCreated && packageCreationResult.JsonPath != null)
        {
            StatusMessage = packageCreationResult.Message;
            await RememberProjectAsync(packageCreationResult.JsonPath, isSaveFolder: true);
            RefreshProjectProperties();
        }
    }

    private async Task OpenRecentAsync(object? parameter)
    {
        if (parameter is RecentProject recentProject)
        {
            await OpenPathAsync(recentProject.Path);
        }
    }

    private async Task OpenPathAsync(string path)
    {
        bool flag = false;
        PackageProject project = Project;
        if (project != null && (project.IsDirty || project.HasUnappliedEditorChanges))
        {
            flag = dialogs.ConfirmDiscardChanges("Opening another project");
            if (!flag)
            {
                return;
            }
        }
        ProjectOperationResult projectOperationResult = await lifecycle.OpenAsync(path, flag);
        HandleResult(projectOperationResult, "Open failed");
        if (projectOperationResult.Success)
        {
            await RememberProjectAsync(path, isSaveFolder: false);
        }
        RefreshProjectProperties();
    }

    private async Task SaveAsync()
    {
        ExternalChangeResult externalChangeResult = await lifecycle.CheckExternalChangeAsync();
        if (externalChangeResult.RequiresResolution)
        {
            switch (dialogs.ResolveExternalChange(externalChangeResult))
            {
                case ExternalChangeChoice.Reload:
                    {
                        PackageProject project = Project;
                        if (project == null || (!project.IsDirty && !project.HasUnappliedEditorChanges) || dialogs.ConfirmDiscardChanges("Reloading from disk"))
                        {
                            HandleResult(await lifecycle.ReloadAsync(discardPendingChanges: true), "Reload failed");
                            RefreshProjectProperties();
                        }
                        break;
                    }
                case ExternalChangeChoice.Compare:
                    dialogs.ShowInformation("Disk comparison", $"{externalChangeResult.Message}\n\nChange type: {externalChangeResult.Kind}\nMatches loaded baseline: {externalChangeResult.ContentMatchesBaseline}\nMatches current in-memory document: {externalChangeResult.ContentMatchesInMemoryDocument}");
                    break;
                case ExternalChangeChoice.SaveAs:
                    await SaveAsAsync();
                    break;
                case ExternalChangeChoice.Overwrite:
                    await ExecuteSaveAsync(overwriteExternalChange: true);
                    break;
                default:
                    StatusMessage = "Save cancelled because the disk copy changed.";
                    break;
            }
        }
        else
        {
            await ExecuteSaveAsync(overwriteExternalChange: false);
        }
    }

    private async Task ExecuteSaveAsync(bool overwriteExternalChange)
    {
        ProjectOperationResult projectOperationResult = await lifecycle.SaveAsync(overwriteExternalChange);
        if (projectOperationResult.Code == "LIVE_GAME_CONFIRMATION_REQUIRED" && projectOperationResult.Destination != null && dialogs.ConfirmLiveGameWrite(projectOperationResult.Destination))
        {
            projectOperationResult = await lifecycle.SaveAsync(overwriteExternalChange, allowLiveGameDestination: true);
        }
        HandleResult(projectOperationResult, "Save failed");
        RefreshProjectProperties();
    }

    private async Task SaveAsAsync()
    {
        if (Project == null)
        {
            return;
        }
        string fileName = Path.GetFileName(Project.CurrentSaveDestination);
        string destination = dialogs.PickSaveJson(settings.LastSaveFolder, fileName);
        if (destination == null)
        {
            return;
        }
        bool overwrite = File.Exists(destination) && dialogs.ConfirmOverwrite(destination);
        if (File.Exists(destination) && !overwrite)
        {
            StatusMessage = "Save As cancelled; the existing destination was not changed.";
            return;
        }
        ProjectOperationResult projectOperationResult = await lifecycle.SaveAsAsync(destination, overwrite);
        if (projectOperationResult.Code == "LIVE_GAME_CONFIRMATION_REQUIRED" && dialogs.ConfirmLiveGameWrite(destination))
        {
            projectOperationResult = await lifecycle.SaveAsAsync(destination, overwrite, allowLiveGameDestination: true);
        }
        HandleResult(projectOperationResult, "Save As failed");
        if (projectOperationResult.Success)
        {
            await RememberProjectAsync(projectOperationResult.Destination, isSaveFolder: true);
        }
        RefreshProjectProperties();
    }

    private void ApplyEditor()
    {
        HandleResult(lifecycle.ApplyEditor(), "Apply failed");
        RefreshProjectProperties();
    }

    private void RevertEditor()
    {
        HandleResult(lifecycle.RevertEditor(), "Revert failed");
        RefreshProjectProperties();
    }

    private void SelectNode(object? parameter)
    {
        if (parameter is ProjectJsonNode projectJsonNode)
        {
            ProjectOperationResult result = lifecycle.SelectNode(projectJsonNode.Address);
            HandleResult(result, "Selection blocked");
            RefreshProjectProperties(refreshCollections: false);
        }
    }

    private async Task ReloadAsync()
    {
        PackageProject project = Project;
        bool flag = project != null && (project.IsDirty || project.HasUnappliedEditorChanges);
        if (!flag || dialogs.ConfirmDiscardChanges("Reloading from disk"))
        {
            HandleResult(await lifecycle.ReloadAsync(flag), "Reload failed");
            RefreshProjectProperties();
        }
    }

    private async Task CheckExternalChangeAsync()
    {
        StatusMessage = (await lifecycle.CheckExternalChangeAsync()).Message;
        RefreshProjectProperties();
    }

    private async Task RefreshRecoveryAsync()
    {
        await lifecycle.RefreshRecoveryCandidatesAsync();
        StatusMessage = $"Recovery scan complete: {Project?.RecoveryCandidates.Count ?? 0} candidate(s).";
        RefreshProjectProperties();
    }

    private async Task RestoreToNewFileAsync()
    {
        if ((object)SelectedRecoveryCandidate == null)
        {
            return;
        }
        string suggestedFileName = Path.GetFileNameWithoutExtension(Project?.CurrentSaveDestination) + "_recovered.json";
        string destination = dialogs.PickSaveJson(settings.LastSaveFolder, suggestedFileName);
        if (destination == null)
        {
            return;
        }
        bool overwrite = File.Exists(destination) && dialogs.ConfirmOverwrite(destination);
        if (!File.Exists(destination) || overwrite)
        {
            ProjectOperationResult projectOperationResult = await lifecycle.RestoreBackupToNewFileAsync(SelectedRecoveryCandidate.Path, destination, overwrite);
            if (projectOperationResult.Code == "LIVE_GAME_CONFIRMATION_REQUIRED" && dialogs.ConfirmLiveGameWrite(destination))
            {
                projectOperationResult = await lifecycle.RestoreBackupToNewFileAsync(SelectedRecoveryCandidate.Path, destination, overwrite, allowLiveGameDestination: true);
            }
            HandleResult(projectOperationResult, "Recovery failed");
            if (projectOperationResult.Success)
            {
                settings = settings with
                {
                    LastSaveFolder = Path.GetDirectoryName(destination)
                };
                await TryPersistSettingsAsync();
            }
            RefreshProjectProperties();
        }
    }

    private async Task RestoreOverCurrentAsync()
    {
        if ((object)SelectedRecoveryCandidate != null && Project != null && dialogs.ConfirmRestoreOverCurrent(SelectedRecoveryCandidate.Path, Project.CurrentSaveDestination))
        {
            ProjectOperationResult projectOperationResult = await lifecycle.RestoreBackupOverCurrentAsync(SelectedRecoveryCandidate.Path, explicitConfirmation: true);
            if (projectOperationResult.Code == "LIVE_GAME_CONFIRMATION_REQUIRED" && dialogs.ConfirmLiveGameWrite(Project.CurrentSaveDestination))
            {
                projectOperationResult = await lifecycle.RestoreBackupOverCurrentAsync(SelectedRecoveryCandidate.Path, explicitConfirmation: true, allowLiveGameDestination: true);
            }
            HandleResult(projectOperationResult, "Recovery failed");
            RefreshProjectProperties();
        }
    }

    private async Task RememberProjectAsync(string path, bool isSaveFolder)
    {
        string fullPath = Path.GetFullPath(path);
        RecentProject[] array = settings.RecentProjects.Where((RecentProject recentProject) => !string.Equals(recentProject.Path, fullPath, StringComparison.OrdinalIgnoreCase)).Prepend(new RecentProject(fullPath, Path.GetFileNameWithoutExtension(fullPath), DateTimeOffset.UtcNow)).Take(10)
            .ToArray();
        string directoryName = Path.GetDirectoryName(fullPath);
        settings = settings with
        {
            RecentProjects = array,
            LastOpenFolder = (isSaveFolder ? settings.LastOpenFolder : directoryName),
            LastSaveFolder = (isSaveFolder ? directoryName : settings.LastSaveFolder)
        };
        RecentProjects.Clear();
        RecentProject[] array2 = array;
        foreach (RecentProject item in array2)
        {
            RecentProjects.Add(item);
        }
        await TryPersistSettingsAsync();
    }

    private void LifecycleProjectChanged(object? sender, EventArgs e)
    {
        if (synchronizationContext == null || SynchronizationContext.Current == synchronizationContext)
        {
            RefreshProjectProperties(refreshCollections: false);
            return;
        }
        synchronizationContext.Post(delegate
        {
            RefreshProjectProperties(refreshCollections: false);
        }, null);
    }

    private async Task TryPersistSettingsAsync()
    {
        try
        {
            await PersistSettingsAsync();
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException) ? 1 : 0) != 0)
        {
            StatusMessage = "The project operation succeeded, but application settings were not saved: " + ex.Message;
        }
    }

    private void RefreshProjectProperties(bool refreshCollections = true, bool refreshEditor = true)
    {
        if (refreshCollections)
        {
            DocumentTree.Clear();
            foreach (ProjectJsonNode item in lifecycle.GetDocumentTree())
            {
                DocumentTree.Add(item);
            }
            RecoveryCandidates.Clear();
            foreach (RecoveryCandidate item2 in Project?.RecoveryCandidates ?? Array.Empty<RecoveryCandidate>())
            {
                RecoveryCandidates.Add(item2);
            }
        }
        if (refreshEditor)
        {
            suppressEditorUpdate = true;
            try
            {
                EditorText = Project?.EditorText ?? string.Empty;
            }
            finally
            {
                suppressEditorUpdate = false;
            }
        }
        OnPropertyChanged("Project");
        OnPropertyChanged("HasProject");
        OnPropertyChanged("ProjectDisplayName");
        OnPropertyChanged("ProjectPath");
        OnPropertyChanged("SourceModeText");
        OnPropertyChanged("EncodingText");
        OnPropertyChanged("VersionText");
        OnPropertyChanged("GroupCountText");
        OnPropertyChanged("RecognizedCountText");
        OnPropertyChanged("UnknownCountText");
        OnPropertyChanged("EmptyShellText");
        OnPropertyChanged("LifecycleStateText");
        OnPropertyChanged("EditorInstruction");
        OnPropertyChanged("EditorValidationMessage");
        OnPropertyChanged("BackupPathText");
        OnPropertyChanged("Warnings");
        RaiseCommandStates();
    }

    private bool CanSave()
    {
        PackageProject project = Project;
        bool flag = project != null && !project.HasUnappliedEditorChanges && project.PersistenceState != DocumentPersistenceState.SaveInProgress;
        if (flag)
        {
            bool flag2 = project.IsDirty;
            if (!flag2)
            {
                ExternalChangeKind externalChangeState = project.ExternalChangeState;
                bool flag3 = (uint)(externalChangeState - 2) <= 3u;
                flag2 = flag3;
            }
            flag = flag2;
        }
        return flag;
    }

    private bool CanSaveAs()
    {
        if (HasProject)
        {
            return !Project.HasUnappliedEditorChanges;
        }
        return false;
    }

    private bool CanApplyEditor()
    {
        PackageProject? project = Project;
        if (project == null)
        {
            return false;
        }
        return project.EditorState == EditorBufferState.UnappliedValid;
    }

    private bool CanRevertEditor()
    {
        return Project?.HasUnappliedEditorChanges ?? false;
    }

    private bool CanCreatePackage()
    {
        if (packageCreation != null && packageRouting != null && templateCatalog != null)
        {
            return createPackageDialogs != null;
        }
        return false;
    }

    private void RaiseCommandStates()
    {
        ICommand[] array = new ICommand[14]
        {
            OpenRecentCommand, CreatePackageCommand, SaveCommand, SaveAsCommand, ReloadCommand, CheckExternalChangeCommand, ApplyEditorCommand, RevertEditorCommand, SelectNodeCommand, RefreshRecoveryCommand,
            RestoreToNewFileCommand, RestoreOverCurrentCommand, OpenContainingFolderCommand, OpenBackupFolderCommand
        };
        foreach (ICommand command in array)
        {
            if (!(command is RelayCommand relayCommand))
            {
                if (command is AsyncRelayCommand asyncRelayCommand)
                {
                    asyncRelayCommand.NotifyCanExecuteChanged();
                }
            }
            else
            {
                relayCommand.NotifyCanExecuteChanged();
            }
        }
    }

    private void HandleResult(ProjectOperationResult result, string errorTitle)
    {
        StatusMessage = result.Message;
        if (!result.Success)
        {
            dialogs.ShowError(errorTitle, result.Message + "\n\nCode: " + result.Code);
        }
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
