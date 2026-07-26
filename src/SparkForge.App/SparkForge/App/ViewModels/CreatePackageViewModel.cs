using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.App.Services;
using SparkForge.Core.Packages;

namespace SparkForge.App.ViewModels;

public sealed class CreatePackageViewModel : INotifyPropertyChanged
{
    private readonly IPackageCreationService creation;

    private readonly IProjectDialogService dialogs;

    private readonly bool discardCurrentProjectChangesWhenOpening;

    private string packageName = string.Empty;

    private PackageOutputProfile selectedProfile;

    private PackageTemplateChoice selectedTemplate;

    private string jsonFilenameOverride = string.Empty;

    private string destinationOverride = string.Empty;

    private bool registerWithJsonFiles;

    private bool allowExistingEmptyFolder;

    private bool advancedOptionsVisible;

    private bool isPreviewStep;

    private bool isCompleted;

    private bool isBusy;

    private string statusMessage = "Enter a package name and review the detected destination.";

    private PackageCreationPreview? preview;

    private PackageCreationResult? result;

    public IReadOnlyList<PackageOutputProfile> OutputProfiles { get; }

    public IReadOnlyList<PackageTemplateChoice> TemplateChoices { get; }

    public ICommand PreviewCommand { get; }

    public ICommand CreateCommand { get; }

    public ICommand BackCommand { get; }

    public ICommand BrowseDestinationCommand { get; }

    public ICommand RetryRegistrationCommand { get; }

    public ICommand OpenPackageFolderCommand { get; }

    public ICommand OpenJsonFolderCommand { get; }

    public ICommand DoneCommand { get; }

    public ICommand CancelCommand { get; }

    public string PackageName
    {
        get
        {
            return packageName;
        }
        set
        {
            if (SetField(ref packageName, value, "PackageName"))
            {
                RaiseCommandStates();
            }
        }
    }

    public PackageOutputProfile SelectedProfile
    {
        get
        {
            return selectedProfile;
        }
        set
        {
            if (SetField(ref selectedProfile, value, "SelectedProfile"))
            {
                RegisterWithJsonFiles &= value.JsonFilesRegistrationApplicable;
                OnPropertyChanged("DetectedDestination");
                OnPropertyChanged("RegistrationAvailable");
                OnPropertyChanged("ProfileWarning");
                RaiseCommandStates();
            }
        }
    }

    public PackageTemplateChoice SelectedTemplate
    {
        get
        {
            return selectedTemplate;
        }
        set
        {
            SetField(ref selectedTemplate, value, "SelectedTemplate");
        }
    }

    public string JsonFilenameOverride
    {
        get
        {
            return jsonFilenameOverride;
        }
        set
        {
            SetField(ref jsonFilenameOverride, value, "JsonFilenameOverride");
        }
    }

    public string DestinationOverride
    {
        get
        {
            return destinationOverride;
        }
        set
        {
            if (SetField(ref destinationOverride, value, "DestinationOverride"))
            {
                OnPropertyChanged("DetectedDestination");
            }
        }
    }

    public bool RegisterWithJsonFiles
    {
        get
        {
            return registerWithJsonFiles;
        }
        set
        {
            SetField(ref registerWithJsonFiles, value, "RegisterWithJsonFiles");
        }
    }

    public bool AllowExistingEmptyFolder
    {
        get
        {
            return allowExistingEmptyFolder;
        }
        set
        {
            SetField(ref allowExistingEmptyFolder, value, "AllowExistingEmptyFolder");
        }
    }

    public bool AdvancedOptionsVisible
    {
        get
        {
            return advancedOptionsVisible;
        }
        set
        {
            SetField(ref advancedOptionsVisible, value, "AdvancedOptionsVisible");
        }
    }

    public bool IsPreviewStep
    {
        get
        {
            return isPreviewStep;
        }
        private set
        {
            if (SetField(ref isPreviewStep, value, "IsPreviewStep"))
            {
                OnPropertyChanged("IsEntryStep");
                RaiseCommandStates();
            }
        }
    }

    public bool IsEntryStep => !IsPreviewStep;

    public bool IsCompleted
    {
        get
        {
            return isCompleted;
        }
        private set
        {
            if (SetField(ref isCompleted, value, "IsCompleted"))
            {
                RaiseCommandStates();
            }
        }
    }

    public bool IsBusy
    {
        get
        {
            return isBusy;
        }
        private set
        {
            if (SetField(ref isBusy, value, "IsBusy"))
            {
                RaiseCommandStates();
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

    public PackageCreationPreview? Preview
    {
        get
        {
            return preview;
        }
        private set
        {
            if (SetField(ref preview, value, "Preview"))
            {
                OnPropertyChanged("PreviewTree");
                OnPropertyChanged("PreviewOperations");
                OnPropertyChanged("PreviewWarnings");
                OnPropertyChanged("PreviewErrors");
                OnPropertyChanged("PreviewDestination");
                OnPropertyChanged("PreviewManifestStatus");
                OnPropertyChanged("PreviewRegistrationStatus");
                OnPropertyChanged("RegistrationBeforeAfter");
                OnPropertyChanged("MirrorStatus");
                RaiseCommandStates();
            }
        }
    }

    public PackageCreationResult? Result
    {
        get
        {
            return result;
        }
        private set
        {
            if (SetField(ref result, value, "Result"))
            {
                OnPropertyChanged("ResultSummary");
                OnPropertyChanged("ResultPaths");
                OnPropertyChanged("ResultBackup");
                RaiseCommandStates();
            }
        }
    }

    public string DetectedDestination
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(DestinationOverride))
            {
                return DestinationOverride;
            }
            return SelectedProfile.RootPath ?? "Not configured — use Advanced / Browse";
        }
    }

    public bool RegistrationAvailable => SelectedProfile.JsonFilesRegistrationApplicable;

    public string ProfileWarning => string.Join(" ", SelectedProfile.Warnings.Concat(SelectedProfile.MissingDependencies));

    public string PreviewTree => string.Join(Environment.NewLine, Preview?.DirectoryTree ?? Array.Empty<string>());

    public string PreviewOperations => string.Join(Environment.NewLine, (Preview?.Operations ?? Array.Empty<string>()).Select((string operation) => "• " + operation));

    public string PreviewWarnings => string.Join(Environment.NewLine, (Preview?.Warnings ?? Array.Empty<string>()).Select((string warning) => "⚠ " + warning));

    public string PreviewErrors => string.Join(Environment.NewLine, (Preview?.Errors ?? Array.Empty<string>()).Select((string error) => "✕ " + error));

    public string PreviewDestination => Preview?.ProposedJsonPath ?? string.Empty;

    public string PreviewManifestStatus
    {
        get
        {
            if (Preview?.ProposedModJsonPath != null)
            {
                return "mod.json: neutral audited manifest at " + Preview.ProposedModJsonPath;
            }
            return "mod.json: not applicable";
        }
    }

    public string PreviewRegistrationStatus
    {
        get
        {
            JsonFilesRegistrationPreview jsonFilesRegistrationPreview = Preview?.RegistrationPreview;
            if ((object)jsonFilesRegistrationPreview != null)
            {
                if (jsonFilesRegistrationPreview.IsValid)
                {
                    if (jsonFilesRegistrationPreview.AlreadyRegistered)
                    {
                        return "JsonFiles.json: already registered; no duplicate write";
                    }
                    JsonFilesRegistrationPreview jsonFilesRegistrationPreview2 = jsonFilesRegistrationPreview;
                    return "JsonFiles.json: add bare name '" + jsonFilesRegistrationPreview2.RegistrationName + "' to " + jsonFilesRegistrationPreview2.Section;
                }
                return "JsonFiles.json: invalid preview (" + string.Join(" ", jsonFilesRegistrationPreview.Errors) + ")";
            }
            return "JsonFiles.json: no registration requested";
        }
    }

    public string RegistrationBeforeAfter
    {
        get
        {
            if ((object)Preview?.RegistrationPreview != null)
            {
                return $"Before:{Environment.NewLine}{Preview.RegistrationPreview.BeforeJson}{Environment.NewLine}{Environment.NewLine}After:{Environment.NewLine}" + Preview.RegistrationPreview.AfterJson;
            }
            return string.Empty;
        }
    }

    public string MirrorStatus => Preview?.MirrorStatus.Message ?? string.Empty;

    public string ResultSummary
    {
        get
        {
            if ((object)Result != null)
            {
                return $"{Result.Status}: {Result.Message}";
            }
            return string.Empty;
        }
    }

    public string ResultPaths
    {
        get
        {
            if ((object)Result != null)
            {
                return string.Join(Environment.NewLine, new string[3]
                {
                    (Result.PackageRoot == null) ? null : ("Package: " + Result.PackageRoot),
                    (Result.JsonPath == null) ? null : ("JSON: " + Result.JsonPath),
                    (Result.ModJsonPath == null) ? null : ("Manifest: " + Result.ModJsonPath)
                }.Where((string value) => value != null));
            }
            return string.Empty;
        }
    }

    public string ResultBackup
    {
        get
        {
            if (Result?.Registration?.BackupPath != null)
            {
                return "JsonFiles backup: " + Result.Registration.BackupPath;
            }
            return string.Empty;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? RequestClose;

    public CreatePackageViewModel(IPackageCreationService creation, IReadOnlyList<PackageOutputProfile> profiles, IBuiltInTemplateCatalog templates, IProjectDialogService dialogs, bool discardCurrentProjectChangesWhenOpening)
    {
        this.creation = creation ?? throw new ArgumentNullException("creation");
        ArgumentNullException.ThrowIfNull(profiles, "profiles");
        ArgumentNullException.ThrowIfNull(templates, "templates");
        this.dialogs = dialogs ?? throw new ArgumentNullException("dialogs");
        this.discardCurrentProjectChangesWhenOpening = discardCurrentProjectChangesWhenOpening;
        OutputProfiles = profiles;
        if (profiles.Count == 0)
        {
            throw new ArgumentException("At least one output profile is required.", "profiles");
        }
        selectedProfile = profiles[0];
        foreach (PackageOutputProfile profile in profiles)
        {
            if (profile.ValidationState != OutputProfileValidationState.Invalid)
            {
                selectedProfile = profile;
                break;
            }
        }
        List<PackageTemplateChoice> list = new List<PackageTemplateChoice>();
        list.Add(new PackageTemplateChoice("Empty ZeroSpark JSON", PackageStarterSource.Empty));
        list.AddRange(templates.Templates.Select((BuiltInTemplateDescriptor descriptor) => new PackageTemplateChoice(descriptor.DisplayName, new PackageStarterSource(PackageStarterKind.BuiltInTemplate, descriptor.Id))));
        TemplateChoices = new _003C_003Ez__ReadOnlyList<PackageTemplateChoice>(list);
        selectedTemplate = TemplateChoices[0];
        PreviewCommand = new AsyncRelayCommand((object? _) => PreviewAsync(), (object? _) => CanPreview());
        CreateCommand = new AsyncRelayCommand((object? _) => CreateAsync(), (object? _) => CanCreate());
        BackCommand = new RelayCommand(delegate
        {
            Back();
        }, (object? _) => IsPreviewStep && !IsCompleted && !IsBusy);
        BrowseDestinationCommand = new RelayCommand(delegate
        {
            BrowseDestination();
        }, (object? _) => !IsBusy);
        RetryRegistrationCommand = new AsyncRelayCommand((object? _) => RetryRegistrationAsync(), (object? _) => CanRetryRegistration());
        OpenPackageFolderCommand = new RelayCommand(delegate
        {
            OpenPackageFolder();
        }, (object? _) => Result?.PackageRoot != null);
        OpenJsonFolderCommand = new RelayCommand(delegate
        {
            OpenJsonFolder();
        }, (object? _) => Result?.JsonPath != null);
        DoneCommand = new RelayCommand(delegate
        {
            this.RequestClose?.Invoke(this, EventArgs.Empty);
        });
        CancelCommand = new RelayCommand(delegate
        {
            this.RequestClose?.Invoke(this, EventArgs.Empty);
        }, (object? _) => !IsBusy);
    }

    private bool CanPreview()
    {
        if (!IsBusy && !IsCompleted)
        {
            return !string.IsNullOrWhiteSpace(PackageName);
        }
        return false;
    }

    private bool CanCreate()
    {
        if (!IsBusy && !IsCompleted && IsPreviewStep)
        {
            return Preview?.IsValid ?? false;
        }
        return false;
    }

    private async Task PreviewAsync()
    {
        IsBusy = true;
        try
        {
            Preview = await creation.PreviewAsync(BuildRequest());
            IsPreviewStep = true;
            StatusMessage = (Preview.IsValid ? "Review the exact operations, warnings, and destinations, then confirm Create." : "The preview found issues that must be resolved before creation.");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task CreateAsync()
    {
        if ((object)Preview == null)
        {
            return;
        }
        bool flag = Preview.DestinationSafety != DestinationSafety.LiveGameTree || dialogs.ConfirmLiveGameWrite(Preview.ProposedJsonPath);
        if (!flag)
        {
            StatusMessage = "Package creation was cancelled before any write.";
            return;
        }
        IsBusy = true;
        try
        {
            PackageCreationResult packageCreationResult = (Result = await creation.CreateAsync(BuildRequest(), Preview, flag));
            Preview = packageCreationResult.Preview;
            StatusMessage = packageCreationResult.Message;
            if (packageCreationResult.PackageCreated)
            {
                IsCompleted = true;
                return;
            }
            dialogs.ShowError("Package creation did not complete", $"{packageCreationResult.Message}\n\nStatus: {packageCreationResult.Status}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task RetryRegistrationAsync()
    {
        if ((object)Result == null)
        {
            return;
        }
        IsBusy = true;
        try
        {
            JsonFilesRegistrationResult jsonFilesRegistrationResult = await creation.RetryRegistrationAsync(Result);
            Result = Result with
            {
                Registration = jsonFilesRegistrationResult,
                Status = ((!jsonFilesRegistrationResult.Success || !Result.ProjectOpened) ? Result.Status : PackageTransactionStatus.CompleteSuccess),
                Message = jsonFilesRegistrationResult.Message
            };
            StatusMessage = jsonFilesRegistrationResult.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool CanRetryRegistration()
    {
        if (!IsBusy)
        {
            PackageCreationResult packageCreationResult = Result;
            if ((object)packageCreationResult != null)
            {
                return packageCreationResult.Status == PackageTransactionStatus.PackageCreatedRegistrationFailed;
            }
            return false;
        }
        return false;
    }

    private void Back()
    {
        IsPreviewStep = false;
        Preview = null;
        StatusMessage = "Adjust the package name, destination, or template and preview again.";
    }

    private void BrowseDestination()
    {
        string text = dialogs.PickFolder(string.IsNullOrWhiteSpace(DestinationOverride) ? SelectedProfile.RootPath : DestinationOverride, "Choose isolated or live package output root");
        if (text != null)
        {
            DestinationOverride = text;
        }
    }

    private void OpenPackageFolder()
    {
        if (Result?.PackageRoot != null)
        {
            dialogs.OpenContainingFolder(Result.PackageRoot);
        }
    }

    private void OpenJsonFolder()
    {
        if (Result?.JsonPath != null)
        {
            dialogs.OpenContainingFolder(Result.JsonPath);
        }
    }

    private PackageCreationRequest BuildRequest()
    {
        return new PackageCreationRequest(PackageName, SelectedProfile.Mode, SelectedProfile, (AdvancedOptionsVisible && !string.IsNullOrWhiteSpace(JsonFilenameOverride)) ? JsonFilenameOverride : null, (AdvancedOptionsVisible && !string.IsNullOrWhiteSpace(DestinationOverride)) ? DestinationOverride : null, SelectedTemplate.Source, RegistrationAvailable && RegisterWithJsonFiles, PackageOverwritePolicy.Reject, AdvancedOptionsVisible && AllowExistingEmptyFolder, OpenProjectAutomatically: true, discardCurrentProjectChangesWhenOpening);
    }

    private void RaiseCommandStates()
    {
        ICommand[] array = new ICommand[8] { PreviewCommand, CreateCommand, BackCommand, BrowseDestinationCommand, RetryRegistrationCommand, OpenPackageFolderCommand, OpenJsonFolderCommand, CancelCommand };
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
