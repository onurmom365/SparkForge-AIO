using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.App.Services;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Packages;
using SparkForge.Core.Persistence;
using SparkForge.Core.Projects;
using SparkForge.Core.Schemas;
using SparkForge.Core.Settings;

namespace SparkForge.App.ViewModels;

public sealed class ConvergenceWorkspaceViewModel : INotifyPropertyChanged, IDisposable
{
    private static readonly JsonSerializerOptions SettingsJsonOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true
    };

    private static readonly string[] WorkflowNames = new string[12]
    {
        "Create / Clone", "Rename / Identity", "Customize", "Aura / Visuals", "Transformation", "Transformation Chain", "Reciprocal Fusion", "Additional Blast", "Personalize Attack", "Costume / UI",
        "Audio", "Advanced Action Builder"
    };

    private readonly ICharacterCatalogService catalogService;

    private readonly ICharacterPortraitService portraitService;

    private readonly IDonorLibraryService donorService;

    private readonly ISchemaActionBuilderService builderService;

    private readonly IJsonReferenceIndexService indexService;

    private readonly IProjectDiagnosticsService diagnosticsService;

    private readonly IConflictRepairService conflictRepairService;

    private readonly IDependencyDiscoveryService dependencyService;

    private readonly IDpEditorService dpService;

    private readonly IIconManagerService iconService;

    private readonly IUploadPreparationService uploadService;

    private readonly IMirrorSyncService mirrorService;

    private readonly IBuiltInTemplateCatalog templateCatalog;

    private readonly ITemplateLibraryService templateLibrary;

    private readonly IProjectSnapshotService snapshotService;

    private readonly IDocumentMaintenanceService maintenanceService;

    private readonly IJsonDocumentService documents;

    private readonly IAtomicJsonFileWriter atomicWriter;

    private readonly string snapshotRoot;

    private readonly ProjectDocumentInspector inspector;

    private readonly IAppLogService logs;

    private readonly IProjectDialogService dialogs;

    private readonly Dictionary<string, Dictionary<string, string>> retainedBuilderValues = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

    private CharacterCatalogSnapshot? catalog;

    private JsonReferenceIndexSnapshot? index;

    private IReadOnlyList<DonorPreset> allDonors = Array.Empty<DonorPreset>();

    private BuilderPreview? preview;

    private DpEditPreview? dpPreview;

    private UploadPreparationPreview? uploadPreview;

    private MirrorSyncPreview? mirrorPreview;

    private int selectedDestinationIndex;

    private string characterSearchText = string.Empty;

    private string selectedCharacterSortField = "Name";

    private bool characterSortDescending;

    private CharacterRecord? selectedCharacter;

    private JsonReference? selectedAssociatedReference;

    private string portraitPath = string.Empty;

    private string portraitExplanation = "Select a character to resolve an image.";

    private string portraitBadge = "No icon";

    private string selectedWorkflow = WorkflowNames[0];

    private ActionSchema selectedAdvancedAction = ZeroSparkActionSchemas.All[0];

    private string groupName = "SparkForgeGroup";

    private string entryName = "";

    private string primaryCharacterId = "0000_00";

    private string secondaryCharacterId = "0020_00";

    private string resultingCharacterId = "9999_00";

    private string displayName = "Custom Character";

    private string formName = string.Empty;

    private string chainSteps = "0000_00 > 0000_01, 0, 1\n0000_01 > 0000_02, 1, 1";

    private string builderPreviewText = "Choose a workflow and preview its sparse JSON output.";

    private string builderStatus = "Preview does not change the project or disk.";

    private string statusMessage = "Native convergence workspace ready.";

    private string dpValue = "5";

    private string dpStatus = "Configure a Mastaklo DP Editor config path to use this optional workflow.";

    private bool confirmLiveWrite;

    private string uploadDestination = string.Empty;

    private string uploadStatus = "Choose an empty destination outside the current package.";

    private string donorSearchText = string.Empty;

    private DonorPreset? selectedDonor;

    private string donorEditorName = string.Empty;

    private string donorEditorPart1 = string.Empty;

    private string donorEditorPart2 = string.Empty;

    private string donorEditorType = "transformation";

    private string donorEditorNotes = string.Empty;

    private string donorEditorPrerequisites = string.Empty;

    private string donorEditorAnimation = string.Empty;

    private string donorEditorSlot = string.Empty;

    private bool donorEditorExperimental;

    private string donorExchangePath = string.Empty;

    private string donorStatus = "Built-in presets are immutable; user presets are stored separately.";

    private TemplateChoice? selectedTemplate;

    private TemplateLibraryItem? selectedLibraryTemplate;

    private ProjectSnapshot? selectedSnapshot;

    private DuplicateRecord? selectedDuplicate;

    private TransformationReference? selectedTransformationReference;

    private ConflictRecord? selectedConflict;

    private CharacterConflictGroupViewModel? selectedConflictGroup;

    private ConflictFileChoice? selectedConflictFile;

    private ConflictRepairPreview? conflictRepairPreview;

    private bool confirmConflictRepair;

    private string conflictRepairStatus = "Select one conflict and one file to review a safe, one-entry repair. No bulk changes are performed.";

    private string? lastConflictBackupPath;

    private string? lastConflictRepairDestination;

    private DocumentMutationPreview? maintenancePreview;

    private string templateName = "My Template";

    private string templateExchangePath = string.Empty;

    private string templateStatus = "Built-ins are immutable; user templates are stored separately.";

    private string templateFieldPreview = "Select a template to inspect its fields.";

    private string templateActionsText = "No template selected.";

    private string snapshotName = "Before edit";

    private string snapshotRestoreDestination = string.Empty;

    private string snapshotStatus = "Named snapshots copy and hash package files without touching the source.";

    private string retargetOldId = string.Empty;

    private string retargetNewId = string.Empty;

    private string maintenanceStatus = "Maintenance commands preview in memory and require the verified Save pipeline for disk changes.";

    private string mirrorSourcePath = string.Empty;

    private string mirrorDestinationPath = string.Empty;

    private string mirrorStatus = "Mirror sync is directional, previewed, backed up, and never automatic.";

    private string settingsExchangePath = string.Empty;

    private string manualCharacterId = string.Empty;

    private string manualCharacterName = string.Empty;

    private IconFileRecord? selectedIcon;

    private IconCopyPlan? iconCopyPlan;

    private string iconDestinationFolder = string.Empty;

    private bool iconDestinationIsLive;

    private string iconStatus = "Scan configured sources, select an icon, then preview a destination. No in-game effect is guaranteed.";

    private CancellationTokenSource? builderDebounce;

    private CancellationTokenSource? activeScan;

    private int previewConflictCount;

    private bool confirmBuilderConflict;

    private bool isScanning;

    private double scanProgress;

    private string scanStatus = "No background scan is running.";

    private bool disposed;

    private string resourceSearchText = string.Empty;

    private ResourceArticle? selectedResourceArticle;

    private string diagnosticReportPath = string.Empty;

    public ProjectWorkspaceViewModel Project { get; }

    public QuickBuildViewModel? QuickBuild { get; }

    public IReadOnlyList<string> Workflows { get; }

    public IReadOnlyList<ActionSchema> AdvancedActions { get; }

    public IReadOnlyList<PngIconType> PngIconTypes { get; } = Enum.GetValues<PngIconType>();

    public IReadOnlyList<string> ThemeChoices { get; } = AppThemeService.Choices;

    public IReadOnlyList<string> CharacterSortFields { get; } = new[]
    {
        "Name",
        "Character ID",
        "Roster type"
    };

    public ObservableCollection<CharacterRecord> Characters { get; } = new ObservableCollection<CharacterRecord>();

    public ObservableCollection<JsonReference> AssociatedReferences { get; } = new ObservableCollection<JsonReference>();

    public ObservableCollection<BuilderFieldViewModel> BuilderFields { get; } = new ObservableCollection<BuilderFieldViewModel>();

    public ObservableCollection<DonorPreset> Donors { get; } = new ObservableCollection<DonorPreset>();

    public ObservableCollection<DependencyStatus> Dependencies { get; } = new ObservableCollection<DependencyStatus>();

    public ObservableCollection<ConflictRecord> Conflicts { get; } = new ObservableCollection<ConflictRecord>();

    public ObservableCollection<CharacterConflictGroupViewModel> ConflictGroups { get; } = new();

    public ObservableCollection<ConflictFileChoice> ConflictFiles { get; } = new ObservableCollection<ConflictFileChoice>();

    public ObservableCollection<DuplicateRecord> Duplicates { get; } = new ObservableCollection<DuplicateRecord>();

    public string DiagnosticSummary
    {
        get
        {
            int confirmedConflicts = Conflicts.Count(item => item.Severity == FindingSeverity.Error);
            int potentialConflicts = Conflicts.Count - confirmedConflicts;
            int sameFileDuplicates = Duplicates.Count(item => item.IsExactSameFileDuplicate);
            int crossFileDuplicates = Duplicates.Count - sameFileDuplicates;
            return $"{confirmedConflicts} same-file conflict coordinate(s), {potentialConflicts} potential cross-file coordinate(s), " +
                   $"{sameFileDuplicates} same-file duplicate group(s), and {crossFileDuplicates} potential cross-file duplicate group(s). " +
                   $"{ConflictGroups.Count} character ID(s) need conflict review. Exact Direct/Unverum mirrors are collapsed.";
        }
    }

    public ObservableCollection<TransformationReference> TransformMap { get; } = new ObservableCollection<TransformationReference>();

    public string TransformMapSummary => SelectedCharacter == null
        ? "Choose a character on the Characters tab to map its indexed transformation and fusion routes."
        : TransformMap.Count == 0
            ? $"No indexed transformation or fusion routes were found for {SelectedCharacter.Name} ({SelectedCharacter.Id})."
            : $"{TransformMap.Count} route{(TransformMap.Count == 1 ? string.Empty : "s")} reference {SelectedCharacter.Name} ({SelectedCharacter.Id}). Select a route to see its source file, direction, coordinate, cost, and donor details.";

    public ObservableCollection<ReadinessFinding> Readiness { get; } = new ObservableCollection<ReadinessFinding>();

    public ObservableCollection<IconFileRecord> Icons { get; } = new ObservableCollection<IconFileRecord>();

    public ObservableCollection<UploadFileDecision> UploadFiles { get; } = new ObservableCollection<UploadFileDecision>();

    public ObservableCollection<TemplateChoice> Templates { get; } = new ObservableCollection<TemplateChoice>();

    public ObservableCollection<TemplateLibraryItem> LibraryTemplates { get; } = new ObservableCollection<TemplateLibraryItem>();

    public ObservableCollection<ProjectSnapshot> Snapshots { get; } = new ObservableCollection<ProjectSnapshot>();

    public ObservableCollection<ResourceArticle> ResourceArticles { get; } = new ObservableCollection<ResourceArticle>();

    public int SelectedDestinationIndex
    {
        get
        {
            return selectedDestinationIndex;
        }
        set
        {
            SetField(ref selectedDestinationIndex, Math.Clamp(value, 0, 6), "SelectedDestinationIndex");
        }
    }

    public SparkForgeMode Mode => Project.Settings.Mode;

    public bool IsAdvanced => Mode == SparkForgeMode.Advanced;

    public string ModeLabel
    {
        get
        {
            if (!IsAdvanced)
            {
                return "Simple mode";
            }
            return "Advanced mode";
        }
    }

    public string CharacterSearchText
    {
        get
        {
            return characterSearchText;
        }
        set
        {
            if (SetField(ref characterSearchText, value, "CharacterSearchText"))
            {
                FilterCharacters();
            }
        }
    }

    public string SelectedCharacterSortField
    {
        get => selectedCharacterSortField;
        set
        {
            if (SetField(ref selectedCharacterSortField, value ?? "Name", nameof(SelectedCharacterSortField)))
            {
                FilterCharacters();
            }
        }
    }

    public bool CharacterSortDescending
    {
        get => characterSortDescending;
        private set
        {
            if (SetField(ref characterSortDescending, value, nameof(CharacterSortDescending)))
            {
                OnPropertyChanged(nameof(CharacterSortDirectionLabel));
                OnPropertyChanged(nameof(CharacterSortDirectionGlyph));
                FilterCharacters();
            }
        }
    }

    public string CharacterSortDirectionLabel => CharacterSortDescending ? "Descending" : "Ascending";

    public string CharacterSortDirectionGlyph => CharacterSortDescending ? "↓" : "↑";

    public bool ShowHiddenCharacters
    {
        get
        {
            return Project.Settings.ShowHiddenCharacters;
        }
        set
        {
            if (Project.Settings.ShowHiddenCharacters == value)
            {
                return;
            }
            UpdateSettings(Project.Settings with
            {
                ShowHiddenCharacters = value
            });
            OnPropertyChanged("ShowHiddenCharacters");
            FilterCharacters();
            StatusMessage = value
                ? "Showing entries from the configured CSS hidden catalog."
                : "CSS hidden characters are filtered out. Normal CSS mod characters remain visible.";
        }
    }

    public string ManualCharacterId
    {
        get
        {
            return manualCharacterId;
        }
        set
        {
            SetField(ref manualCharacterId, value, "ManualCharacterId");
        }
    }

    public string ManualCharacterName
    {
        get
        {
            return manualCharacterName;
        }
        set
        {
            SetField(ref manualCharacterName, value, "ManualCharacterName");
        }
    }

    public IconFileRecord? SelectedIcon
    {
        get
        {
            return selectedIcon;
        }
        set
        {
            if (SetField(ref selectedIcon, value, "SelectedIcon"))
            {
                ((RelayCommand)PreviewIconCopyCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string IconDestinationFolder
    {
        get
        {
            return iconDestinationFolder;
        }
        set
        {
            SetField(ref iconDestinationFolder, value, "IconDestinationFolder");
        }
    }

    public bool IconDestinationIsLive
    {
        get
        {
            return iconDestinationIsLive;
        }
        set
        {
            SetField(ref iconDestinationIsLive, value, "IconDestinationIsLive");
        }
    }

    public string IconStatus
    {
        get
        {
            return iconStatus;
        }
        private set
        {
            SetField(ref iconStatus, value, "IconStatus");
        }
    }

    public CharacterRecord? SelectedCharacter
    {
        get
        {
            return selectedCharacter;
        }
        set
        {
            if (SetField(ref selectedCharacter, value, "SelectedCharacter"))
            {
                ((RelayCommand)UseSelectedCharacterCommand).NotifyCanExecuteChanged();
                _ = RunGuardedAsync(ResolvePortraitAsync, "Portrait resolution");
                RefreshCharacterReferences();
            }
        }
    }

    public JsonReference? SelectedAssociatedReference
    {
        get
        {
            return selectedAssociatedReference;
        }
        set
        {
            if (SetField(ref selectedAssociatedReference, value, "SelectedAssociatedReference"))
            {
                ((RelayCommand)OpenAssociatedInChainCommand).NotifyCanExecuteChanged();
                OnPropertyChanged("AssociatedOpenActionLabel");
            }
        }
    }

    public string AssociatedReferenceSummary => AssociatedReferences.Count == 0
        ? "No indexed JSON references were found for this character."
        : $"{AssociatedReferences.Count} indexed instance(s) across {AssociatedReferences.Select(item => item.Path).Distinct(StringComparer.OrdinalIgnoreCase).Count()} file(s). Select a connection entry to open its complete JSON as a read-only working copy.";

    public string AssociatedOpenActionLabel
    {
        get
        {
            if (index != null
                && SelectedAssociatedReference != null
                && index.Transformations.Any(item =>
                    item.Path.Equals(SelectedAssociatedReference.Path, StringComparison.OrdinalIgnoreCase)
                    && !string.IsNullOrWhiteSpace(item.SupportCharacterId)))
            {
                return "Open selected fusion connection";
            }
            return "Open selected transformation connection";
        }
    }

    public string PortraitPath
    {
        get
        {
            return portraitPath;
        }
        private set
        {
            SetField(ref portraitPath, value, "PortraitPath");
        }
    }

    public string PortraitExplanation
    {
        get
        {
            return portraitExplanation;
        }
        private set
        {
            SetField(ref portraitExplanation, value, "PortraitExplanation");
        }
    }

    public string PortraitBadge
    {
        get
        {
            return portraitBadge;
        }
        private set
        {
            SetField(ref portraitBadge, value, "PortraitBadge");
        }
    }

    public string SelectedWorkflow
    {
        get
        {
            return selectedWorkflow;
        }
        set
        {
            SaveBuilderValues();
            if (SetField(ref selectedWorkflow, value, "SelectedWorkflow"))
            {
                RebuildBuilderFields();
            }
        }
    }

    public ActionSchema SelectedAdvancedAction
    {
        get
        {
            return selectedAdvancedAction;
        }
        set
        {
            SaveBuilderValues();
            if (SetField(ref selectedAdvancedAction, value, "SelectedAdvancedAction"))
            {
                RebuildBuilderFields();
            }
        }
    }

    public string GroupName
    {
        get
        {
            return groupName;
        }
        set
        {
            if (SetField(ref groupName, value, "GroupName"))
            {
                ScheduleBuilderPreview();
            }
        }
    }

    public string EntryName
    {
        get
        {
            return entryName;
        }
        set
        {
            if (SetField(ref entryName, value, "EntryName"))
            {
                ScheduleBuilderPreview();
            }
        }
    }

    public string PrimaryCharacterId
    {
        get
        {
            return primaryCharacterId;
        }
        set
        {
            if (SetField(ref primaryCharacterId, value, "PrimaryCharacterId"))
            {
                OnPropertyChanged("PrimaryCharacterName");
                ScheduleBuilderPreview();
            }
        }
    }

    public string SecondaryCharacterId
    {
        get
        {
            return secondaryCharacterId;
        }
        set
        {
            if (SetField(ref secondaryCharacterId, value, "SecondaryCharacterId"))
            {
                OnPropertyChanged("SecondaryCharacterName");
                ScheduleBuilderPreview();
            }
        }
    }

    public string ResultingCharacterId
    {
        get
        {
            return resultingCharacterId;
        }
        set
        {
            if (SetField(ref resultingCharacterId, value, "ResultingCharacterId"))
            {
                OnPropertyChanged("ResultingCharacterName");
                ScheduleBuilderPreview();
            }
        }
    }

    public string PrimaryCharacterName => NameForId(PrimaryCharacterId);

    public string SecondaryCharacterName => NameForId(SecondaryCharacterId);

    public string ResultingCharacterName => NameForId(ResultingCharacterId);

    public string DisplayName
    {
        get
        {
            return displayName;
        }
        set
        {
            SetField(ref displayName, value, "DisplayName");
        }
    }

    public string FormName
    {
        get
        {
            return formName;
        }
        set
        {
            SetField(ref formName, value, "FormName");
        }
    }

    public string ChainSteps
    {
        get
        {
            return chainSteps;
        }
        set
        {
            SetField(ref chainSteps, value, "ChainSteps");
        }
    }

    public string BuilderPreviewText
    {
        get
        {
            return builderPreviewText;
        }
        private set
        {
            SetField(ref builderPreviewText, value, "BuilderPreviewText");
        }
    }

    public string BuilderStatus
    {
        get
        {
            return builderStatus;
        }
        private set
        {
            SetField(ref builderStatus, value, "BuilderStatus");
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

    public bool IsScanning
    {
        get
        {
            return isScanning;
        }
        private set
        {
            if (SetField(ref isScanning, value, "IsScanning"))
            {
                ((RelayCommand)CancelScanCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public double ScanProgress
    {
        get
        {
            return scanProgress;
        }
        private set
        {
            SetField(ref scanProgress, value, "ScanProgress");
        }
    }

    public string ScanStatus
    {
        get
        {
            return scanStatus;
        }
        private set
        {
            SetField(ref scanStatus, value, "ScanStatus");
        }
    }

    public string DiagnosticReportPath
    {
        get
        {
            return diagnosticReportPath;
        }
        set
        {
            SetField(ref diagnosticReportPath, value, "DiagnosticReportPath");
        }
    }

    public string DpValue
    {
        get
        {
            return dpValue;
        }
        set
        {
            SetField(ref dpValue, value, "DpValue");
        }
    }

    public string DpStatus
    {
        get
        {
            return dpStatus;
        }
        private set
        {
            SetField(ref dpStatus, value, "DpStatus");
        }
    }

    public bool ConfirmLiveWrite
    {
        get
        {
            return confirmLiveWrite;
        }
        set
        {
            SetField(ref confirmLiveWrite, value, "ConfirmLiveWrite");
        }
    }

    public bool ConfirmBuilderConflict
    {
        get
        {
            return confirmBuilderConflict;
        }
        set
        {
            if (SetField(ref confirmBuilderConflict, value, "ConfirmBuilderConflict"))
            {
                ((RelayCommand)ApplyBuilderCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string UploadDestination
    {
        get
        {
            return uploadDestination;
        }
        set
        {
            SetField(ref uploadDestination, value, "UploadDestination");
        }
    }

    public string UploadStatus
    {
        get
        {
            return uploadStatus;
        }
        private set
        {
            SetField(ref uploadStatus, value, "UploadStatus");
        }
    }

    public string DonorSearchText
    {
        get
        {
            return donorSearchText;
        }
        set
        {
            if (SetField(ref donorSearchText, value, "DonorSearchText"))
            {
                FilterDonors();
            }
        }
    }

    public DonorPreset? SelectedDonor
    {
        get
        {
            return selectedDonor;
        }
        set
        {
            if (SetField(ref selectedDonor, value, "SelectedDonor"))
            {
                if ((object)value != null)
                {
                    PopulateDonorEditor(value);
                }
                ((RelayCommand)UseSelectedDonorCommand).NotifyCanExecuteChanged();
                ((RelayCommand)DuplicateDonorCommand).NotifyCanExecuteChanged();
                ((AsyncRelayCommand)DeleteDonorCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string DonorEditorName
    {
        get
        {
            return donorEditorName;
        }
        set
        {
            SetField(ref donorEditorName, value, "DonorEditorName");
        }
    }

    public string DonorEditorPart1
    {
        get
        {
            return donorEditorPart1;
        }
        set
        {
            SetField(ref donorEditorPart1, value, "DonorEditorPart1");
        }
    }

    public string DonorEditorPart2
    {
        get
        {
            return donorEditorPart2;
        }
        set
        {
            SetField(ref donorEditorPart2, value, "DonorEditorPart2");
        }
    }

    public string DonorEditorType
    {
        get
        {
            return donorEditorType;
        }
        set
        {
            SetField(ref donorEditorType, value, "DonorEditorType");
        }
    }

    public string DonorEditorNotes
    {
        get
        {
            return donorEditorNotes;
        }
        set
        {
            SetField(ref donorEditorNotes, value, "DonorEditorNotes");
        }
    }

    public string DonorEditorPrerequisites
    {
        get
        {
            return donorEditorPrerequisites;
        }
        set
        {
            SetField(ref donorEditorPrerequisites, value, "DonorEditorPrerequisites");
        }
    }

    public string DonorEditorAnimation
    {
        get
        {
            return donorEditorAnimation;
        }
        set
        {
            SetField(ref donorEditorAnimation, value, "DonorEditorAnimation");
        }
    }

    public string DonorEditorSlot
    {
        get
        {
            return donorEditorSlot;
        }
        set
        {
            SetField(ref donorEditorSlot, value, "DonorEditorSlot");
        }
    }

    public bool DonorEditorExperimental
    {
        get
        {
            return donorEditorExperimental;
        }
        set
        {
            SetField(ref donorEditorExperimental, value, "DonorEditorExperimental");
        }
    }

    public string DonorExchangePath
    {
        get
        {
            return donorExchangePath;
        }
        set
        {
            SetField(ref donorExchangePath, value, "DonorExchangePath");
        }
    }

    public string DonorStatus
    {
        get
        {
            return donorStatus;
        }
        private set
        {
            SetField(ref donorStatus, value, "DonorStatus");
        }
    }

    public TemplateChoice? SelectedTemplate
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

    public TemplateLibraryItem? SelectedLibraryTemplate
    {
        get
        {
            return selectedLibraryTemplate;
        }
        set
        {
            if (SetField(ref selectedLibraryTemplate, value, "SelectedLibraryTemplate"))
            {
                NotifyTemplateCommandStates();
                UpdateTemplateFieldPreview(value);
                TemplateStatus = (((object)value == null) ? "Select a template." : $"{value.DisplayName}: {string.Join(", ", value.Actions.DefaultIfEmpty("Empty JSON"))}. {value.PlaceholderWarnings.Count} placeholder warning(s).");
            }
        }
    }

    public string TemplateName
    {
        get
        {
            return templateName;
        }
        set
        {
            SetField(ref templateName, value, "TemplateName");
        }
    }

    public string TemplateExchangePath
    {
        get
        {
            return templateExchangePath;
        }
        set
        {
            SetField(ref templateExchangePath, value, "TemplateExchangePath");
        }
    }

    public string TemplateStatus
    {
        get
        {
            return templateStatus;
        }
        private set
        {
            SetField(ref templateStatus, value, "TemplateStatus");
        }
    }

    public string TemplateFieldPreview
    {
        get
        {
            return templateFieldPreview;
        }
        private set
        {
            SetField(ref templateFieldPreview, value, "TemplateFieldPreview");
        }
    }

    public string TemplateActionsText
    {
        get
        {
            return templateActionsText;
        }
        private set
        {
            SetField(ref templateActionsText, value, "TemplateActionsText");
        }
    }

    public string TemplateInsertAvailability
    {
        get
        {
            if (!Project.HasProject)
            {
                return "To insert into a document, open a JSON first. Built-in workflow templates can still start a projectless Quick Build task.";
            }
            return "Insert adds a fresh copy to the open document in memory; Save remains a separate verified action.";
        }
    }

    public ProjectSnapshot? SelectedSnapshot
    {
        get
        {
            return selectedSnapshot;
        }
        set
        {
            if (SetField(ref selectedSnapshot, value, "SelectedSnapshot"))
            {
                ((AsyncRelayCommand)RestoreSnapshotCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string SnapshotName
    {
        get
        {
            return snapshotName;
        }
        set
        {
            SetField(ref snapshotName, value, "SnapshotName");
        }
    }

    public string SnapshotRestoreDestination
    {
        get
        {
            return snapshotRestoreDestination;
        }
        set
        {
            SetField(ref snapshotRestoreDestination, value, "SnapshotRestoreDestination");
        }
    }

    public string SnapshotStatus
    {
        get
        {
            return snapshotStatus;
        }
        private set
        {
            SetField(ref snapshotStatus, value, "SnapshotStatus");
        }
    }

    public DuplicateRecord? SelectedDuplicate
    {
        get
        {
            return selectedDuplicate;
        }
        set
        {
            if (SetField(ref selectedDuplicate, value, "SelectedDuplicate"))
            {
                ((RelayCommand)PreviewDuplicateRemovalCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public TransformationReference? SelectedTransformationReference
    {
        get => selectedTransformationReference;
        set => SetField(ref selectedTransformationReference, value, nameof(SelectedTransformationReference));
    }

    public string RetargetOldId
    {
        get
        {
            return retargetOldId;
        }
        set
        {
            SetField(ref retargetOldId, value, "RetargetOldId");
        }
    }

    public string RetargetNewId
    {
        get
        {
            return retargetNewId;
        }
        set
        {
            SetField(ref retargetNewId, value, "RetargetNewId");
        }
    }

    public string MaintenanceStatus
    {
        get
        {
            return maintenanceStatus;
        }
        private set
        {
            SetField(ref maintenanceStatus, value, "MaintenanceStatus");
        }
    }

    public string MirrorSourcePath
    {
        get
        {
            return mirrorSourcePath;
        }
        set
        {
            SetField(ref mirrorSourcePath, value, "MirrorSourcePath");
        }
    }

    public string MirrorDestinationPath
    {
        get
        {
            return mirrorDestinationPath;
        }
        set
        {
            SetField(ref mirrorDestinationPath, value, "MirrorDestinationPath");
        }
    }

    public string MirrorStatus
    {
        get
        {
            return mirrorStatus;
        }
        private set
        {
            SetField(ref mirrorStatus, value, "MirrorStatus");
        }
    }

    public string ResourceSearchText
    {
        get
        {
            return resourceSearchText;
        }
        set
        {
            if (SetField(ref resourceSearchText, value, "ResourceSearchText"))
            {
                OnPropertyChanged("FilteredResources");
                OnPropertyChanged("FilteredResourceGroups");
            }
        }
    }

    public IReadOnlyList<ResourceArticle> FilteredResources => ResourceArticles.Where((ResourceArticle article) => string.IsNullOrWhiteSpace(ResourceSearchText) || article.SearchText.Contains(ResourceSearchText, StringComparison.OrdinalIgnoreCase)).ToArray();

    public IReadOnlyList<ResourceCategory> FilteredResourceGroups => (from @group in FilteredResources.GroupBy<ResourceArticle, string>((ResourceArticle article) => article.Category, StringComparer.Ordinal)
                                                                      select new ResourceCategory(@group.Key, @group.ToArray())).ToArray();

    public ResourceArticle? SelectedResourceArticle
    {
        get
        {
            return selectedResourceArticle;
        }
        set
        {
            SetField(ref selectedResourceArticle, value, "SelectedResourceArticle");
        }
    }

    public string GameRoot
    {
        get
        {
            return Project.Settings.GameRoot ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                GameRoot = EmptyToNull(value)
            });
        }
    }

    public string ZeroSparkJsonFolder
    {
        get
        {
            return Project.Settings.ZeroSparkJsonFolder ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                ZeroSparkJsonFolder = EmptyToNull(value)
            });
        }
    }

    public string JsonFilesPath
    {
        get
        {
            return Project.Settings.JsonFilesPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                JsonFilesPath = EmptyToNull(value)
            });
        }
    }

    public string ZeroSparkPngsFolder
    {
        get
        {
            return Project.Settings.ZeroSparkPngsFolder ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                ZeroSparkPngsFolder = EmptyToNull(value)
            });
        }
    }

    public string CssConfigPath
    {
        get
        {
            return Project.Settings.CssConfigPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CssConfigPath = EmptyToNull(value)
            });
        }
    }

    public string CssHiddenPath
    {
        get
        {
            return Project.Settings.CssHiddenPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CssHiddenPath = EmptyToNull(value)
            });
        }
    }

    public string CssChronoPath
    {
        get
        {
            return Project.Settings.CssChronoPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CssChronoPath = EmptyToNull(value)
            });
        }
    }

    public string CssImagesFolder
    {
        get
        {
            return Project.Settings.CssImagesFolder ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CssImagesFolder = EmptyToNull(value)
            });
        }
    }

    public string DpEditorConfigPath
    {
        get
        {
            return Project.Settings.DpEditorConfigPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                DpEditorConfigPath = EmptyToNull(value)
            });
        }
    }

    public string DirectIconsFolder
    {
        get
        {
            return Project.Settings.DirectCharacterRendererIconsFolder ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                DirectCharacterRendererIconsFolder = EmptyToNull(value)
            });
        }
    }

    public string UnverumIconsFolder
    {
        get
        {
            return Project.Settings.UnverumCharacterRendererIconsFolder ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                UnverumCharacterRendererIconsFolder = EmptyToNull(value)
            });
        }
    }

    public string UnverumModsRoot
    {
        get
        {
            return Project.Settings.UnverumModsRoot ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                UnverumModsRoot = EmptyToNull(value)
            });
        }
    }

    public string DonorLibraryPath
    {
        get
        {
            return Project.Settings.DonorLibraryPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                DonorLibraryPath = EmptyToNull(value)
            });
        }
    }

    public string CustomCatalogPath
    {
        get
        {
            return Project.Settings.CustomCatalogPath ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CustomCatalogPath = EmptyToNull(value)
            });
        }
    }

    public string CustomScanRootsText
    {
        get
        {
            return string.Join("; ", Project.Settings.CustomScanRoots);
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CustomScanRoots = SplitPaths(value)
            });
        }
    }

    public string CustomPortraitFoldersText
    {
        get
        {
            return string.Join("; ", Project.Settings.CustomPortraitFolders);
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CustomPortraitFolders = SplitPaths(value)
            });
        }
    }

    public PngIconType SelectedPngIconType
    {
        get
        {
            return Project.Settings.SelectedPngIconType;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                SelectedPngIconType = value
            });
        }
    }

    public string PortraitPriorityText
    {
        get
        {
            return string.Join(", ", Project.Settings.PreviewSourcePriority);
        }
        set
        {
            PreviewSource[] array = (from item in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                                     select (!Enum.TryParse<PreviewSource>(item, ignoreCase: true, out var result)) ? ((PreviewSource?)null) : new PreviewSource?(result) into item
                                     where item.HasValue
                                     select item.Value).Distinct().ToArray();
            if (array.Length != 0)
            {
                UpdateSettings(Project.Settings with
                {
                    PreviewSourcePriority = array
                });
            }
        }
    }

    public bool PortableMode
    {
        get
        {
            return Project.Settings.PortableMode;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                PortableMode = value
            });
        }
    }

    public string Theme
    {
        get
        {
            return Project.Settings.Theme;
        }
        set
        {
            string text = ThemeChoices.FirstOrDefault((string item) => item.Equals(value, StringComparison.OrdinalIgnoreCase)) ?? "System";
            AppThemeService.Apply(text);
            UpdateSettings(Project.Settings with
            {
                Theme = text
            });
        }
    }

    public string TransformationPanelDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.TransformationPanel?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    TransformationPanel = (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? new int?(result) : ((int?)null))
                }
            });
        }
    }

    public string FusionPanelDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.FusionPanel?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    FusionPanel = (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? new int?(result) : ((int?)null))
                }
            });
        }
    }

    public string TransformationHpDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.TransformationHpRecovery?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    TransformationHpRecovery = (double.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? new double?(result) : ((double?)null))
                }
            });
        }
    }

    public string FusionHpDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.FusionHpRecovery?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    FusionHpRecovery = (double.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var result) ? new double?(result) : ((double?)null))
                }
            });
        }
    }

    public string TransformationBlastDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.TransformationBlastStock?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    TransformationBlastStock = (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? new int?(result) : ((int?)null))
                }
            });
        }
    }

    public string FusionBlastDefault
    {
        get
        {
            return Project.Settings.BuilderDefaults.FusionBlastStock?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    FusionBlastStock = (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) ? new int?(result) : ((int?)null))
                }
            });
        }
    }

    public string UpwardDonorPart1Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.UpwardDonorPart1 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    UpwardDonorPart1 = EmptyToNull(value)
                }
            });
        }
    }

    public string UpwardDonorPart2Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.UpwardDonorPart2 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    UpwardDonorPart2 = EmptyToNull(value)
                }
            });
        }
    }

    public string RevertDonorPart1Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.RevertDonorPart1 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    RevertDonorPart1 = EmptyToNull(value)
                }
            });
        }
    }

    public string RevertDonorPart2Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.RevertDonorPart2 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    RevertDonorPart2 = EmptyToNull(value)
                }
            });
        }
    }

    public string FusionDonorPart1Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.FusionDonorPart1 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    FusionDonorPart1 = EmptyToNull(value)
                }
            });
        }
    }

    public string FusionDonorPart2Default
    {
        get
        {
            return Project.Settings.BuilderDefaults.FusionDonorPart2 ?? string.Empty;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                BuilderDefaults = Project.Settings.BuilderDefaults with
                {
                    FusionDonorPart2 = EmptyToNull(value)
                }
            });
        }
    }

    public bool ScanOnStartup
    {
        get
        {
            return Project.Settings.ScanOnStartup;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                ScanOnStartup = value
            });
        }
    }

    public bool CacheIndexes
    {
        get
        {
            return Project.Settings.CacheIndexes;
        }
        set
        {
            UpdateSettings(Project.Settings with
            {
                CacheIndexes = value
            });
        }
    }

    public string LogDirectory => logs.LogDirectory;

    public string SettingsExchangePath
    {
        get
        {
            return settingsExchangePath;
        }
        set
        {
            SetField(ref settingsExchangePath, value, "SettingsExchangePath");
        }
    }

    public ICommand NavigateCommand { get; }

    public ICommand EditLoadedJsonCommand { get; }

    public ICommand ToggleModeCommand { get; }

    public ICommand ToggleCharacterSortDirectionCommand { get; }

    public ICommand ClearCharacterSearchCommand { get; }

    public ICommand ClearResourceSearchCommand { get; }

    public ICommand ClearDonorSearchCommand { get; }

    public ICommand RefreshCatalogCommand { get; }

    public ICommand RefreshIndexCommand { get; }

    public ICommand CancelScanCommand { get; }

    public ICommand PreviewBuilderCommand { get; }

    public ICommand ApplyBuilderCommand { get; }

    public ICommand UseSelectedCharacterCommand { get; }

    public ICommand OpenAssociatedInChainCommand { get; }

    public ICommand UseSelectedDonorCommand { get; }

    public ICommand NewDonorCommand { get; }

    public ICommand SaveDonorCommand { get; }

    public ICommand DuplicateDonorCommand { get; }

    public ICommand DeleteDonorCommand { get; }

    public ICommand ImportDonorsCommand { get; }

    public ICommand ExportDonorsCommand { get; }

    public ICommand RefreshReadinessCommand { get; }

    public ICommand ExportDiagnosticsCommand { get; }

    public ICommand PreviewConflictRepairCommand { get; }

    public ICommand ApplyConflictRepairCommand { get; }

    public ICommand RestoreConflictBackupCommand { get; }

    public ICommand PreviewDpCommand { get; }

    public ICommand ApplyDpCommand { get; }

    public ICommand ScanIconsCommand { get; }

    public ICommand PreviewUploadCommand { get; }

    public ICommand PrepareUploadCommand { get; }

    public ICommand RefreshTemplatesCommand { get; }

    public ICommand OpenTemplateInQuickBuildCommand { get; }

    public ICommand InsertTemplateCommand { get; }

    public ICommand SaveUserTemplateCommand { get; }

    public ICommand DuplicateTemplateCommand { get; }

    public ICommand DeleteTemplateCommand { get; }

    public ICommand ImportTemplateCommand { get; }

    public ICommand ExportTemplateCommand { get; }

    public ICommand CaptureSnapshotCommand { get; }

    public ICommand RefreshSnapshotsCommand { get; }

    public ICommand RestoreSnapshotCommand { get; }

    public ICommand PreviewDuplicateRemovalCommand { get; }

    public ICommand PreviewRetargetCommand { get; }

    public ICommand PreviewAssetCleanCommand { get; }

    public ICommand ApplyMaintenanceCommand { get; }

    public ICommand PreviewMirrorCommand { get; }

    public ICommand SyncMirrorCommand { get; }

    public ICommand ImportSettingsCommand { get; }

    public ICommand ExportSettingsCommand { get; }

    public ICommand DiscoverGameCommand { get; }

    public ICommand ResetSettingsCommand { get; }

    public ICommand OpenLogsCommand { get; }

    public ICommand AddManualCharacterCommand { get; }

    public ICommand ExportCustomCatalogCommand { get; }

    public ICommand PreviewIconCopyCommand { get; }

    public ICommand ExecuteIconCopyCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ConvergenceWorkspaceViewModel(ProjectWorkspaceViewModel project, ICharacterCatalogService catalogService, ICharacterPortraitService portraitService, IDonorLibraryService donorService, ISchemaActionBuilderService builderService, IJsonReferenceIndexService indexService, IProjectDiagnosticsService diagnosticsService, IConflictRepairService conflictRepairService, IDependencyDiscoveryService dependencyService, IDpEditorService dpService, IIconManagerService iconService, IUploadPreparationService uploadService, IMirrorSyncService mirrorService, IBuiltInTemplateCatalog templateCatalog, ITemplateLibraryService templateLibrary, IProjectSnapshotService snapshotService, IDocumentMaintenanceService maintenanceService, IJsonDocumentService documents, IAtomicJsonFileWriter atomicWriter, string snapshotRoot, ProjectDocumentInspector inspector, IAppLogService logs, QuickBuildViewModel? quickBuild = null, IProjectDialogService? projectDialogs = null)
    {
        Project = project ?? throw new ArgumentNullException("project");
        this.catalogService = catalogService ?? throw new ArgumentNullException("catalogService");
        this.portraitService = portraitService ?? throw new ArgumentNullException("portraitService");
        this.donorService = donorService ?? throw new ArgumentNullException("donorService");
        this.builderService = builderService ?? throw new ArgumentNullException("builderService");
        this.indexService = indexService ?? throw new ArgumentNullException("indexService");
        this.diagnosticsService = diagnosticsService ?? throw new ArgumentNullException("diagnosticsService");
        this.conflictRepairService = conflictRepairService ?? throw new ArgumentNullException("conflictRepairService");
        this.dependencyService = dependencyService ?? throw new ArgumentNullException("dependencyService");
        this.dpService = dpService ?? throw new ArgumentNullException("dpService");
        this.iconService = iconService ?? throw new ArgumentNullException("iconService");
        this.uploadService = uploadService ?? throw new ArgumentNullException("uploadService");
        this.mirrorService = mirrorService ?? throw new ArgumentNullException("mirrorService");
        this.templateCatalog = templateCatalog ?? throw new ArgumentNullException("templateCatalog");
        this.templateLibrary = templateLibrary ?? throw new ArgumentNullException("templateLibrary");
        this.snapshotService = snapshotService ?? throw new ArgumentNullException("snapshotService");
        this.maintenanceService = maintenanceService ?? throw new ArgumentNullException("maintenanceService");
        this.documents = documents ?? throw new ArgumentNullException("documents");
        this.atomicWriter = atomicWriter ?? throw new ArgumentNullException("atomicWriter");
        ArgumentException.ThrowIfNullOrWhiteSpace(snapshotRoot, "snapshotRoot");
        this.snapshotRoot = Path.GetFullPath(snapshotRoot);
        this.inspector = inspector ?? throw new ArgumentNullException("inspector");
        this.logs = logs ?? throw new ArgumentNullException("logs");
        dialogs = projectDialogs ?? new WindowsProjectDialogService();
        QuickBuild = quickBuild;
        Project.PropertyChanged += ProjectPropertyChanged;
        Workflows = WorkflowNames;
        AdvancedActions = ZeroSparkActionSchemas.All;
        NavigateCommand = new RelayCommand(delegate (object? parameter)
        {
            SelectedDestinationIndex = Convert.ToInt32(parameter, CultureInfo.InvariantCulture);
        });
        EditLoadedJsonCommand = new RelayCommand(
            delegate { EditLoadedJson(); },
            delegate
            {
                return QuickBuild != null
                    && Project.HasProject
                    && Project.Project?.HasUnappliedEditorChanges != true;
            });
        ToggleModeCommand = new RelayCommand(delegate
        {
            ToggleMode();
        });
        ToggleCharacterSortDirectionCommand = new RelayCommand(delegate
        {
            CharacterSortDescending = !CharacterSortDescending;
        });
        ClearCharacterSearchCommand = new RelayCommand(delegate
        {
            CharacterSearchText = string.Empty;
        });
        ClearResourceSearchCommand = new RelayCommand(delegate
        {
            ResourceSearchText = string.Empty;
        });
        ClearDonorSearchCommand = new RelayCommand(delegate
        {
            DonorSearchText = string.Empty;
        });
        RefreshCatalogCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(RefreshCatalogAsync, "Catalog refresh"));
        RefreshIndexCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(RefreshIndexAsync, "JSON index refresh"));
        CancelScanCommand = new RelayCommand(delegate
        {
            activeScan?.Cancel();
        }, (object? _) => IsScanning);
        PreviewBuilderCommand = new RelayCommand(delegate
        {
            PreviewBuilder();
        });
        ApplyBuilderCommand = new RelayCommand(delegate
        {
            ApplyBuilder();
        }, delegate
        {
            BuilderPreview? builderPreview = preview;
            return (object)builderPreview != null && builderPreview.IsValid && Project.HasProject && (previewConflictCount == 0 || ConfirmBuilderConflict);
        });
        UseSelectedCharacterCommand = new RelayCommand(UseSelectedCharacter, (object? _) => (object)SelectedCharacter != null);
        OpenAssociatedInChainCommand = new RelayCommand(delegate
        {
            OpenAssociatedInChain();
        }, (object? _) => QuickBuild != null
            && SelectedAssociatedReference?.ActionName?.Equals("SetTransformation", StringComparison.Ordinal) == true);
        UseSelectedDonorCommand = new RelayCommand(delegate
        {
            UseSelectedDonor();
        }, (object? _) => (object)SelectedDonor != null);
        NewDonorCommand = new RelayCommand(delegate
        {
            ClearDonorEditor();
        });
        SaveDonorCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(SaveDonorAsync, "Save donor preset"));
        DuplicateDonorCommand = new RelayCommand(delegate
        {
            DuplicateDonor();
        }, (object? _) => (object)SelectedDonor != null);
        DeleteDonorCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(DeleteDonorAsync, "Delete donor preset"), delegate
        {
            DonorPreset donorPreset = SelectedDonor;
            return (object)donorPreset != null && !donorPreset.BuiltIn;
        });
        ImportDonorsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ImportDonorsAsync, "Import donor presets"));
        ExportDonorsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExportDonorsAsync, "Export donor presets"));
        RefreshReadinessCommand = new RelayCommand(delegate
        {
            RefreshReadiness();
        });
        ExportDiagnosticsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExportDiagnosticsAsync, "Diagnostic report export"), (object? _) => (object)index != null);
        PreviewConflictRepairCommand = new RelayCommand(
            delegate
            {
                PreviewConflictRepair();
            },
            (object? _) => index != null && SelectedConflict != null && SelectedConflictFile != null);
        ApplyConflictRepairCommand = new AsyncRelayCommand(
            (object? _) => RunGuardedAsync(ApplyConflictRepairAsync, "One-file conflict repair"),
            (object? _) => conflictRepairPreview != null && ConfirmConflictRepair);
        RestoreConflictBackupCommand = new AsyncRelayCommand(
            (object? _) => RunGuardedAsync(RestoreConflictBackupAsync, "Conflict backup restore"),
            (object? _) => !string.IsNullOrWhiteSpace(lastConflictBackupPath)
                && !string.IsNullOrWhiteSpace(lastConflictRepairDestination)
                && File.Exists(lastConflictBackupPath));
        PreviewDpCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(PreviewDpAsync, "DP preview"));
        ApplyDpCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ApplyDpAsync, "DP write"), (object? _) => (object)dpPreview != null);
        ScanIconsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ScanIconsAsync, "Icon scan"));
        PreviewUploadCommand = new RelayCommand(delegate
        {
            PreviewUpload();
        });
        PrepareUploadCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(PrepareUploadAsync, "Prepare Upload"), (object? _) => (object)uploadPreview != null);
        RefreshTemplatesCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(RefreshTemplatesAsync, "Template refresh"));
        OpenTemplateInQuickBuildCommand = new RelayCommand(delegate
        {
            OpenTemplateInQuickBuild();
        }, (object? _) => (SelectedLibraryTemplate?.BuiltInId).HasValue && QuickBuild != null);
        InsertTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(InsertTemplateAsync, "Template insert"), (object? _) => (object)SelectedLibraryTemplate != null && Project.HasProject);
        SaveUserTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(SaveUserTemplateAsync, "Save user template"), (object? _) => Project.HasProject);
        DuplicateTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(DuplicateTemplateAsync, "Duplicate template"), delegate
        {
            TemplateLibraryItem templateLibraryItem = SelectedLibraryTemplate;
            return (object)templateLibraryItem != null && !templateLibraryItem.IsBuiltIn;
        });
        DeleteTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(DeleteTemplateAsync, "Delete template"), delegate
        {
            TemplateLibraryItem templateLibraryItem = SelectedLibraryTemplate;
            return (object)templateLibraryItem != null && !templateLibraryItem.IsBuiltIn;
        });
        ImportTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ImportTemplateAsync, "Import template"));
        ExportTemplateCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExportTemplateAsync, "Export template"), (object? _) => (object)SelectedLibraryTemplate != null);
        CaptureSnapshotCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(CaptureSnapshotAsync, "Capture snapshot"), (object? _) => Project.HasProject);
        RefreshSnapshotsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(RefreshSnapshotsAsync, "Snapshot refresh"));
        RestoreSnapshotCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(RestoreSnapshotAsync, "Snapshot restore"), (object? _) => (object)SelectedSnapshot != null);
        PreviewDuplicateRemovalCommand = new RelayCommand(delegate
        {
            PreviewDuplicateRemoval();
        }, (object? _) => (object)SelectedDuplicate != null && Project.HasProject);
        PreviewRetargetCommand = new RelayCommand(delegate
        {
            PreviewRetarget();
        }, (object? _) => Project.HasProject);
        PreviewAssetCleanCommand = new RelayCommand(delegate
        {
            PreviewAssetClean();
        }, (object? _) => Project.HasProject);
        ApplyMaintenanceCommand = new RelayCommand(delegate
        {
            ApplyMaintenance();
        }, delegate
        {
            DocumentMutationPreview? documentMutationPreview = maintenancePreview;
            return (object)documentMutationPreview != null && documentMutationPreview.IsValid && Project.HasProject;
        });
        PreviewMirrorCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(PreviewMirrorAsync, "Mirror preview"));
        SyncMirrorCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(SyncMirrorAsync, "Mirror sync"), (object? _) => (object)mirrorPreview != null);
        ImportSettingsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ImportSettingsAsync, "Settings import"));
        ExportSettingsCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExportSettingsAsync, "Settings export"));
        DiscoverGameCommand = new RelayCommand(delegate
        {
            DiscoverGame();
        });
        ResetSettingsCommand = new RelayCommand(delegate
        {
            ResetSettings();
        });
        OpenLogsCommand = new RelayCommand(delegate
        {
            OpenLogs();
        });
        AddManualCharacterCommand = new RelayCommand(delegate
        {
            AddManualCharacter();
        });
        ExportCustomCatalogCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExportCustomCatalogAsync, "Custom catalog export"));
        PreviewIconCopyCommand = new RelayCommand(delegate
        {
            PreviewIconCopy();
        }, (object? _) => (object)SelectedIcon != null);
        ExecuteIconCopyCommand = new AsyncRelayCommand((object? _) => RunGuardedAsync(ExecuteIconCopyAsync, "Icon copy"), (object? _) => (object)iconCopyPlan != null);
        foreach (BuiltInTemplateDescriptor template in templateCatalog.Templates)
        {
            Templates.Add(new TemplateChoice(template.DisplayName, IsUserTemplate: false, template.Id));
        }
        Templates.Insert(0, new TemplateChoice("Empty JSON", IsUserTemplate: false, null));
        SelectedTemplate = Templates[0];
        foreach (ResourceArticle item in ResourceArticle.CreateBuiltIns())
        {
            ResourceArticles.Add(item);
        }
        SelectedResourceArticle = ResourceArticles.FirstOrDefault();
        RebuildBuilderFields();
    }

    public async Task InitializeAsync()
    {
        await RunGuardedAsync(async delegate
        {
            await RefreshCatalogAsync().ConfigureAwait(continueOnCapturedContext: true);
            if (QuickBuild != null)
            {
                await QuickBuild.InitializeAsync().ConfigureAwait(continueOnCapturedContext: true);
            }
            await LoadDonorsAsync().ConfigureAwait(continueOnCapturedContext: true);
            await RefreshTemplatesAsync().ConfigureAwait(continueOnCapturedContext: true);
            await RefreshSnapshotsAsync().ConfigureAwait(continueOnCapturedContext: true);
            RefreshDependencies();
            RefreshReadiness();
            if (Project.Settings.ScanOnStartup)
            {
                await RefreshIndexAsync().ConfigureAwait(continueOnCapturedContext: true);
            }
        }, "Startup indexing").ConfigureAwait(continueOnCapturedContext: true);
    }

    public Task PersistSettingsAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        return Project.PersistSettingsAsync(cancellationToken);
    }

    public BuilderPreview PreviewAdvancedForExport()
    {
        SelectedWorkflow = "Advanced Action Builder";
        PreviewBuilder();
        return preview ?? throw new InvalidOperationException("The Advanced Action Builder did not produce a preview.");
    }

    public void Dispose()
    {
        if (!disposed)
        {
            Project.PropertyChanged -= ProjectPropertyChanged;
            builderDebounce?.Cancel();
            builderDebounce?.Dispose();
            activeScan?.Cancel();
            activeScan?.Dispose();
            QuickBuild?.Dispose();
            disposed = true;
            GC.SuppressFinalize(this);
        }
    }

    private void ToggleMode()
    {
        SaveBuilderValues();
        SparkForgeMode mode = ((!IsAdvanced) ? SparkForgeMode.Advanced : SparkForgeMode.Simple);
        UpdateSettings(Project.Settings with
        {
            Mode = mode
        });
        OnPropertyChanged("Mode");
        OnPropertyChanged("IsAdvanced");
        OnPropertyChanged("ModeLabel");
        RebuildBuilderFields();
    }

    private async Task RefreshCatalogAsync()
    {
        CancellationTokenSource scan = BeginScan("Loading character sources…");
        Progress<CharacterCatalogProgress> progress = new Progress<CharacterCatalogProgress>(delegate (CharacterCatalogProgress item)
        {
            ReportScan(item.Stage, item.Completed, item.Total);
        });
        try
        {
            catalog = await catalogService.LoadAsync(Project.Settings, progress, scan.Token).ConfigureAwait(continueOnCapturedContext: true);
            FilterCharacters();
            await RebuildConflictGroupsAsync().ConfigureAwait(continueOnCapturedContext: true);
            OnPropertyChanged("PrimaryCharacterName");
            OnPropertyChanged("SecondaryCharacterName");
            OnPropertyChanged("ResultingCharacterName");
            StatusMessage = $"Loaded {catalog.Characters.Count} characters from the native catalog and configured sources.";
        }
        finally
        {
            EndScan(scan);
        }
    }

    private void FilterCharacters()
    {
        if ((object)catalog == null)
        {
            return;
        }
        string selectedId = SelectedCharacter?.Id;
        Characters.Clear();
        IEnumerable<CharacterRecord> results = catalogService.Search(catalog, new CharacterSearchQuery(CharacterSearchText, null, IncludeVanilla: true, IncludeModded: true, IncludeHidden: ShowHiddenCharacters, IncludeChrono: true, MaximumResults: 5000));
        results = (SelectedCharacterSortField, CharacterSortDescending) switch
        {
            ("Character ID", true) => results.OrderByDescending(item => item.Id, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
            ("Character ID", false) => results.OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase),
            ("Roster type", true) => results.OrderByDescending(item => item.RosterKind).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id, StringComparer.OrdinalIgnoreCase),
            ("Roster type", false) => results.OrderBy(item => item.RosterKind).ThenBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id, StringComparer.OrdinalIgnoreCase),
            (_, true) => results.OrderByDescending(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id, StringComparer.OrdinalIgnoreCase),
            _ => results.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
        };
        foreach (CharacterRecord item in results)
        {
            Characters.Add(item);
        }
        SelectedCharacter = Characters.FirstOrDefault((CharacterRecord item) => item.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase)) ?? Characters.FirstOrDefault();
    }

    private string NameForId(string id)
    {
        return catalog?.Characters.FirstOrDefault((CharacterRecord item) => item.Id.Equals(id.Trim(), StringComparison.OrdinalIgnoreCase))?.Name ?? "Manual / unresolved ID";
    }

    private void AddManualCharacter()
    {
        CharacterRecord record = catalogService.CreateManual(Required(ManualCharacterId, "Manual character ID"), ManualCharacterName);
        CharacterRecord[] array = (catalog?.Characters ?? Array.Empty<CharacterRecord>()).Where((CharacterRecord item) => !item.Id.Equals(record.Id, StringComparison.OrdinalIgnoreCase)).Append(record).ToArray();
        catalog = new CharacterCatalogSnapshot(array, catalog?.Warnings ?? Array.Empty<string>(), (from item in array.SelectMany((CharacterRecord item) => item.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(item.Source))
                                                                                                   group item by item).ToDictionary((IGrouping<CharacterSource, CharacterSource> item) => item.Key, (IGrouping<CharacterSource, CharacterSource> item) => item.Count()), DateTimeOffset.UtcNow, catalog?.IsPartial ?? false);
        FilterCharacters();
        SelectedCharacter = Characters.FirstOrDefault((CharacterRecord item) => item.Id.Equals(record.Id, StringComparison.OrdinalIgnoreCase));
        StatusMessage = "Added manual character " + record.Id + " to the current catalog. Export to persist it.";
    }

    private async Task ExportCustomCatalogAsync()
    {
        if ((object)catalog == null)
        {
            throw new InvalidOperationException("Load the character catalog first.");
        }
        string path = Required(Project.Settings.CustomCatalogPath, "Custom catalog path in Settings");
        CharacterRecord[] custom = catalog.Characters.Where(delegate (CharacterRecord item)
        {
            CharacterSource source = item.Source;
            return ((source == CharacterSource.Custom || source == CharacterSource.Manual) ? true : false) || (item.Sources?.Any((CharacterSource characterSource) => (characterSource == CharacterSource.Custom || characterSource == CharacterSource.Manual) ? true : false) ?? false);
        }).ToArray();
        await catalogService.ExportCustomAsync(path, custom).ConfigureAwait(continueOnCapturedContext: true);
        StatusMessage = $"Exported {custom.Length} custom/manual character(s) atomically.";
    }

    private async Task ResolvePortraitAsync()
    {
        if ((object)SelectedCharacter == null)
        {
            PortraitPath = string.Empty;
            PortraitExplanation = "Select a character to resolve an image.";
            PortraitBadge = "No icon";
        }
        else
        {
            PortraitResolution portraitResolution = await portraitService.ResolveAsync(SelectedCharacter, Project.Settings).ConfigureAwait(continueOnCapturedContext: true);
            PortraitPath = portraitResolution.Selected?.Path ?? string.Empty;
            PortraitExplanation = portraitResolution.Explanation;
            PortraitBadge = PortraitSourceBadge(portraitResolution.Selected?.Source);
        }
    }

    private static string PortraitSourceBadge(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return "No icon";
        }
        if (source.Contains("CSS", StringComparison.OrdinalIgnoreCase))
        {
            return "CSS icon";
        }
        if (source.Contains("Renderer", StringComparison.OrdinalIgnoreCase))
        {
            return "Renderer icon";
        }
        if (source.Contains("ZeroSpark", StringComparison.OrdinalIgnoreCase))
        {
            return "ZeroSpark icon";
        }
        return "Custom icon";
    }

    private async Task LoadDonorsAsync()
    {
        allDonors = await donorService.LoadAsync().ConfigureAwait(continueOnCapturedContext: true);
        FilterDonors();
    }

    private void FilterDonors()
    {
        Donors.Clear();
        foreach (DonorPreset item in donorService.Search(allDonors, DonorSearchText))
        {
            Donors.Add(item);
        }
    }

    private void ClearDonorEditor()
    {
        selectedDonor = null;
        OnPropertyChanged("SelectedDonor");
        DonorEditorName = string.Empty;
        DonorEditorPart1 = string.Empty;
        DonorEditorPart2 = string.Empty;
        DonorEditorType = "transformation";
        DonorEditorNotes = string.Empty;
        DonorEditorPrerequisites = string.Empty;
        DonorEditorAnimation = string.Empty;
        DonorEditorSlot = string.Empty;
        DonorEditorExperimental = false;
        DonorStatus = "New user preset. Exact IDs remain editable and are never inferred.";
        ((RelayCommand)UseSelectedDonorCommand).NotifyCanExecuteChanged();
        ((RelayCommand)DuplicateDonorCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)DeleteDonorCommand).NotifyCanExecuteChanged();
    }

    private void PopulateDonorEditor(DonorPreset donor)
    {
        DonorEditorName = donor.Name;
        DonorEditorPart1 = donor.Part1CharacterId ?? string.Empty;
        DonorEditorPart2 = donor.Part2CharacterId ?? string.Empty;
        DonorEditorType = donor.Type;
        DonorEditorNotes = donor.Notes ?? string.Empty;
        DonorEditorPrerequisites = string.Join("; ", donor.Prerequisites);
        DonorEditorAnimation = donor.AnimationSelection?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        DonorEditorSlot = donor.OverwriteSlot?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
        DonorEditorExperimental = donor.Experimental;
        DonorStatus = (donor.BuiltIn ? "Built-in preset selected. Use Duplicate to start an editable user preset." : "User preset selected. Save updates it atomically; Delete never affects built-ins.");
    }

    private async Task SaveDonorAsync()
    {
        DonorPreset donorPreset = SelectedDonor;
        string selectedUserId = (((object)donorPreset != null && !donorPreset.BuiltIn) ? SelectedDonor.Id : null);
        int result;
        int result2;
        DonorPreset preset = new DonorPreset(Required(DonorEditorName, "Donor name"), EmptyToNull(DonorEditorPart1), EmptyToNull(DonorEditorPart2), "User donor library", "User preset; runtime compatibility unverified", DonorEditorPrerequisites.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), Tested: false, DonorEditorExperimental, EmptyToNull(DonorEditorNotes), string.IsNullOrWhiteSpace(DonorEditorType) ? "transformation" : DonorEditorType.Trim(), int.TryParse(DonorEditorAnimation, NumberStyles.Integer, CultureInfo.InvariantCulture, out result) ? new int?(result) : ((int?)null), int.TryParse(DonorEditorSlot, NumberStyles.Integer, CultureInfo.InvariantCulture, out result2) ? new int?(result2) : ((int?)null), selectedUserId);
        await donorService.SaveUserPresetAsync(preset).ConfigureAwait(continueOnCapturedContext: true);
        await LoadDonorsAsync().ConfigureAwait(continueOnCapturedContext: true);
        SelectedDonor = allDonors.FirstOrDefault(delegate (DonorPreset item)
        {
            string? id = item.Id;
            return (id != null && id.Equals(selectedUserId, StringComparison.OrdinalIgnoreCase)) || (!item.BuiltIn && item.Name.Equals(preset.Name, StringComparison.OrdinalIgnoreCase));
        });
        DonorStatus = "User donor preset saved atomically.";
    }

    private void DuplicateDonor()
    {
        DonorPreset donorPreset = SelectedDonor;
        if ((object)donorPreset != null)
        {
            PopulateDonorEditor(donorPreset with
            {
                Name = donorPreset.Name + " Copy",
                Id = null,
                BuiltIn = false
            });
            selectedDonor = null;
            OnPropertyChanged("SelectedDonor");
            DonorStatus = "Editable copy prepared. Change an ID or type if it duplicates an existing pair, then Save.";
            ((RelayCommand)DuplicateDonorCommand).NotifyCanExecuteChanged();
            ((AsyncRelayCommand)DeleteDonorCommand).NotifyCanExecuteChanged();
        }
    }

    private async Task DeleteDonorAsync()
    {
        DonorPreset donorPreset = SelectedDonor;
        if ((object)donorPreset != null && !donorPreset.BuiltIn)
        {
            string id = donorPreset.Id;
            if (id != null && id.Length > 0)
            {
                bool removed = await donorService.DeleteUserPresetAsync(id).ConfigureAwait(continueOnCapturedContext: true);
                await LoadDonorsAsync().ConfigureAwait(continueOnCapturedContext: true);
                ClearDonorEditor();
                DonorStatus = (removed ? "User donor preset deleted." : "The preset was not deleted.");
            }
        }
    }

    private async Task ImportDonorsAsync()
    {
        int accepted = await donorService.ImportUserPresetsAsync(Required(DonorExchangePath, "Donor import path")).ConfigureAwait(continueOnCapturedContext: true);
        await LoadDonorsAsync().ConfigureAwait(continueOnCapturedContext: true);
        DonorStatus = $"Imported {accepted} new user donor preset(s); duplicates and built-ins were not replaced.";
    }

    private async Task ExportDonorsAsync()
    {
        await donorService.ExportUserPresetsAsync(Required(DonorExchangePath, "Donor export path")).ConfigureAwait(continueOnCapturedContext: true);
        DonorStatus = "Exported user donor presets atomically; built-ins remain embedded and unchanged.";
    }

    private async Task RefreshIndexAsync()
    {
        SparkForgeSettings settings = Project.Settings;
        List<JsonScanRoot> roots = new List<JsonScanRoot>();
        AddRoot(settings.ZeroSparkJsonFolder, "Direct");
        AddRoot(settings.UnverumModsRoot, "Unverum");
        for (int i = 0; i < settings.CustomScanRoots.Count; i++)
        {
            AddRoot(settings.CustomScanRoots[i], $"Custom {i + 1}");
        }
        CancellationTokenSource scan = BeginScan("Scanning configured JSON roots asynchronously…");
        Progress<JsonIndexProgress> progress = new Progress<JsonIndexProgress>(delegate (JsonIndexProgress item)
        {
            ReportScan(item.Stage, item.Completed, item.Total);
        });
        try
        {
            index = await indexService.ScanAsync(roots, progress, scan.Token).ConfigureAwait(continueOnCapturedContext: true);
            QuickBuild?.SetReferenceIndex(index);
            ConflictRecord? previousConflict = SelectedConflict;
            Conflicts.ReplaceWith(diagnosticsService.FindConflicts(index));
            await RebuildConflictGroupsAsync(
                previousConflict == null ? null : ConflictCharacterId(previousConflict),
                previousConflict).ConfigureAwait(continueOnCapturedContext: true);
            Duplicates.ReplaceWith(diagnosticsService.FindDuplicates(index));
            SelectedDuplicate = Duplicates.FirstOrDefault();
            OnPropertyChanged("DiagnosticSummary");
            RefreshCharacterReferences();
            RefreshReadiness();
            StatusMessage = $"Indexed {index.FilesParsed} of {index.FilesDiscovered} files; {index.Warnings.Count} isolated warning(s).";
            ((AsyncRelayCommand)ExportDiagnosticsCommand).NotifyCanExecuteChanged();
        }
        finally
        {
            EndScan(scan);
        }
        void AddRoot(string? path, string bucket)
        {
            if (!string.IsNullOrWhiteSpace(path))
            {
                roots.Add(new JsonScanRoot(path, bucket));
            }
        }
    }

    private void RefreshCharacterReferences()
    {
        AssociatedReferences.Clear();
        TransformMap.Clear();
        if ((object)index != null && (object)SelectedCharacter != null)
        {
            AssociatedReferences.ReplaceWith(indexService.FindReferences(index, SelectedCharacter.Id));
            TransformMap.ReplaceWith(diagnosticsService.BuildTransformMap(index, SelectedCharacter.Id));
        }
        SelectedTransformationReference = TransformMap.FirstOrDefault();
        SelectedAssociatedReference = AssociatedReferences.FirstOrDefault(item => item.ActionName?.Equals("SetTransformation", StringComparison.Ordinal) == true)
            ?? AssociatedReferences.FirstOrDefault();
        OnPropertyChanged("AssociatedReferenceSummary");
        OnPropertyChanged(nameof(TransformMapSummary));
        ((RelayCommand)OpenAssociatedInChainCommand).NotifyCanExecuteChanged();
    }

    private void OpenAssociatedInChain()
    {
        if (QuickBuild == null || SelectedCharacter == null || SelectedAssociatedReference == null)
        {
            return;
        }
        if (!string.Equals(SelectedAssociatedReference.ActionName, "SetTransformation", StringComparison.Ordinal))
        {
            StatusMessage = "Choose a SetTransformation reference to open it in the Chain Wizard.";
            return;
        }
        if (QuickBuild.ImportChainJson(SelectedAssociatedReference.Path, SelectedCharacter))
        {
            SelectedDestinationIndex = 2;
            StatusMessage = $"Loaded {SelectedAssociatedReference.FileName} into the {(QuickBuild.Graph.IsFusionStyle ? "Fusion Connection Wizard" : "Transformation Chain Wizard")} as an in-memory working copy. No disk file was changed.";
        }
    }

    private void EditLoadedJson()
    {
        if (QuickBuild == null || Project.Project == null)
        {
            StatusMessage = "Open a JSON before continuing in a guided editor.";
            return;
        }
        if (Project.Project.HasUnappliedEditorChanges)
        {
            StatusMessage = "Apply or revert the pending document-editor text before opening its guided working copy.";
            return;
        }
        QuickBuild.ImportExistingJson(
            Project.Project.Document,
            Project.Project.CurrentSaveDestination);
        SelectedDestinationIndex = 2;
        StatusMessage = QuickBuild.Status;
    }

    public ConflictRecord? SelectedConflict
    {
        get
        {
            return selectedConflict;
        }
        set
        {
            if (SetField(ref selectedConflict, value, "SelectedConflict"))
            {
                RebuildConflictFiles();
                ((RelayCommand)PreviewConflictRepairCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public CharacterConflictGroupViewModel? SelectedConflictGroup
    {
        get => selectedConflictGroup;
        set
        {
            if (SetField(ref selectedConflictGroup, value, nameof(SelectedConflictGroup)))
            {
                SelectedConflict = value?.Conflicts.FirstOrDefault();
            }
        }
    }

    private async Task RebuildConflictGroupsAsync(
        string? preferredCharacterId = null,
        ConflictRecord? preferredConflict = null)
    {
        string? selectedId = preferredCharacterId ?? SelectedConflictGroup?.CharacterId;
        ConflictGroups.Clear();
        foreach (IGrouping<string, ConflictRecord> group in Conflicts
                     .GroupBy(ConflictCharacterId, StringComparer.OrdinalIgnoreCase)
                     .OrderBy(item => CharacterName(item.Key), StringComparer.OrdinalIgnoreCase)
                     .ThenBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
        {
            CharacterRecord? character = catalog?.Characters.FirstOrDefault(
                item => item.Id.Equals(group.Key, StringComparison.OrdinalIgnoreCase));
            string portraitPath = string.Empty;
            if (character != null)
            {
                PortraitResolution resolution = await portraitService
                    .ResolveAsync(character, Project.Settings)
                    .ConfigureAwait(continueOnCapturedContext: true);
                portraitPath = resolution.Selected?.Path ?? string.Empty;
            }
            ConflictGroups.Add(new CharacterConflictGroupViewModel(
                group.Key,
                character?.Name ?? "Unresolved character",
                portraitPath,
                group
                    .OrderByDescending(item => item.Severity)
                    .ThenBy(item => item.Message, StringComparer.OrdinalIgnoreCase)
                    .ToArray()));
        }
        SelectedConflictGroup = ConflictGroups.FirstOrDefault(
                                    item => item.CharacterId.Equals(selectedId, StringComparison.OrdinalIgnoreCase))
                                ?? ConflictGroups.FirstOrDefault();
        if (preferredConflict != null && SelectedConflictGroup != null)
        {
            SelectedConflict = SelectedConflictGroup.Conflicts.FirstOrDefault(item =>
                                   item.Code == preferredConflict.Code
                                   && item.Path.Equals(preferredConflict.Path, StringComparison.OrdinalIgnoreCase)
                                   && item.GroupName.Equals(preferredConflict.GroupName, StringComparison.Ordinal)
                                   && item.EntryName.Equals(preferredConflict.EntryName, StringComparison.Ordinal))
                               ?? SelectedConflictGroup.Conflicts.FirstOrDefault();
        }
        OnPropertyChanged(nameof(DiagnosticSummary));
    }

    private static string ConflictCharacterId(ConflictRecord conflict)
    {
        return conflict.Routes?.FirstOrDefault()?.TargetCharacterId ?? "UNRESOLVED";
    }

    private string CharacterName(string characterId)
    {
        return catalog?.Characters.FirstOrDefault(
                   item => item.Id.Equals(characterId, StringComparison.OrdinalIgnoreCase))?.Name
               ?? characterId;
    }

    public ConflictFileChoice? SelectedConflictFile
    {
        get
        {
            return selectedConflictFile;
        }
        set
        {
            if (SetField(ref selectedConflictFile, value, "SelectedConflictFile"))
            {
                conflictRepairPreview = null;
                ConfirmConflictRepair = false;
                OnPropertyChanged("ConflictRepairPreviewText");
                ConflictRepairStatus = value == null
                    ? "Choose one file from the selected conflict."
                    : "Ready to preview one entry in " + value.FileName + ". No file has been changed.";
                ((RelayCommand)PreviewConflictRepairCommand).NotifyCanExecuteChanged();
                ((AsyncRelayCommand)ApplyConflictRepairCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public bool ConfirmConflictRepair
    {
        get
        {
            return confirmConflictRepair;
        }
        set
        {
            if (SetField(ref confirmConflictRepair, value, "ConfirmConflictRepair"))
            {
                ((AsyncRelayCommand)ApplyConflictRepairCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string ConflictRepairPreviewText => conflictRepairPreview?.Summary
        ?? "Preview has not been generated. Disk remains unchanged.";

    public string ConflictRepairStatus
    {
        get
        {
            return conflictRepairStatus;
        }
        private set
        {
            SetField(ref conflictRepairStatus, value, "ConflictRepairStatus");
        }
    }

    public string LastConflictBackupLabel => string.IsNullOrWhiteSpace(lastConflictBackupPath)
        ? "No conflict-repair backup has been created this session."
        : "Restorable safety backup: " + lastConflictBackupPath;

    private void RebuildConflictFiles()
    {
        string? previousPath = SelectedConflictFile?.Path;
        ConflictFiles.Clear();
        if (SelectedConflict?.Routes != null)
        {
            foreach (IGrouping<string, TransformationReference> file in SelectedConflict.Routes
                         .GroupBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
                         .OrderBy(item => Path.GetFileName(item.Key), StringComparer.OrdinalIgnoreCase)
                         .ThenBy(item => item.Key, StringComparer.OrdinalIgnoreCase))
            {
                TransformationReference first = file.First();
                ConflictFiles.Add(new ConflictFileChoice(file.Key, first.SourceBucket, file.Count()));
            }
        }
        SelectedConflictFile = ConflictFiles.FirstOrDefault(item =>
                                   item.Path.Equals(previousPath, StringComparison.OrdinalIgnoreCase))
                               ?? ConflictFiles.FirstOrDefault(item =>
                                   item.Path.Equals(SelectedConflict?.Path, StringComparison.OrdinalIgnoreCase))
                               ?? ConflictFiles.FirstOrDefault();
    }

    private void PreviewConflictRepair()
    {
        if (index == null || SelectedConflict == null || SelectedConflictFile == null)
        {
            ConflictRepairStatus = "Select a conflict and one file first.";
            return;
        }
        conflictRepairPreview = conflictRepairService.Preview(
            index,
            SelectedConflict,
            SelectedConflictFile.Path);
        ConfirmConflictRepair = false;
        OnPropertyChanged("ConflictRepairPreviewText");
        ConflictRepairStatus = "Preview ready. Review the exact entry and coordinate change, then approve or leave the file untouched.";
        ((AsyncRelayCommand)ApplyConflictRepairCommand).NotifyCanExecuteChanged();
    }

    private async Task ApplyConflictRepairAsync()
    {
        ConflictRepairPreview repair = conflictRepairPreview
            ?? throw new InvalidOperationException("Preview one repair before applying it.");
        if (!ConfirmConflictRepair)
        {
            throw new InvalidOperationException("Approve the reviewed one-file repair before writing.");
        }
        if (IsInside(Project.Settings.GameRoot, repair.SourcePath)
            && !dialogs.ConfirmLiveGameWrite(repair.SourcePath))
        {
            ConflictRepairStatus = "Live-file repair cancelled. No file was changed.";
            return;
        }
        AtomicJsonWriteResult result = await conflictRepairService
            .ApplyAsync(repair, approved: true)
            .ConfigureAwait(continueOnCapturedContext: true);
        if (!result.Success)
        {
            throw new IOException("Conflict repair failed (" + result.ErrorCode + "): " + result.ErrorMessage);
        }
        lastConflictBackupPath = result.BackupPath;
        lastConflictRepairDestination = result.DestinationPath;
        conflictRepairPreview = null;
        ConfirmConflictRepair = false;
        OnPropertyChanged("ConflictRepairPreviewText");
        OnPropertyChanged("LastConflictBackupLabel");
        ((AsyncRelayCommand)RestoreConflictBackupCommand).NotifyCanExecuteChanged();
        ConflictRepairStatus = "One file was written and verified. Original safety backup: " + result.BackupPath;
        await RefreshIndexAsync().ConfigureAwait(continueOnCapturedContext: true);
    }

    private async Task RestoreConflictBackupAsync()
    {
        string backupPath = Required(lastConflictBackupPath, "Conflict repair backup");
        string destination = Required(lastConflictRepairDestination, "Conflict repair destination");
        if (!dialogs.ConfirmRestoreOverCurrent(backupPath, destination))
        {
            ConflictRepairStatus = "Restore cancelled. No file was changed.";
            return;
        }
        if (IsInside(Project.Settings.GameRoot, destination)
            && !dialogs.ConfirmLiveGameWrite(destination))
        {
            ConflictRepairStatus = "Live-file restore cancelled. No file was changed.";
            return;
        }
        AtomicJsonWriteResult result = await conflictRepairService
            .RestoreAsync(backupPath, destination, approved: true)
            .ConfigureAwait(continueOnCapturedContext: true);
        if (!result.Success)
        {
            throw new IOException("Conflict backup restore failed (" + result.ErrorCode + "): " + result.ErrorMessage);
        }
        lastConflictBackupPath = result.BackupPath;
        lastConflictRepairDestination = result.DestinationPath;
        OnPropertyChanged("LastConflictBackupLabel");
        ((AsyncRelayCommand)RestoreConflictBackupCommand).NotifyCanExecuteChanged();
        ConflictRepairStatus = "The prior file was restored and verified. The replaced repaired version was also backed up: " + result.BackupPath;
        await RefreshIndexAsync().ConfigureAwait(continueOnCapturedContext: true);
    }

    private async Task ExportDiagnosticsAsync()
    {
        if ((object)index == null)
        {
            throw new InvalidOperationException("Scan configured JSON roots before exporting a report.");
        }
        var value = (from @group in index.Entries.GroupBy<IndexedJsonEntry, string>((IndexedJsonEntry item) => Path.GetDirectoryName(item.Path) ?? string.Empty, StringComparer.OrdinalIgnoreCase)
                     select new
                     {
                         Folder = @group.Key,
                         Entries = @group.Count(),
                         Files = @group.Select((IndexedJsonEntry item) => item.Path).Distinct<string>(StringComparer.OrdinalIgnoreCase).Count()
                     } into item
                     orderby item.Entries descending
                     select item).ToArray();
        JsonObject document = new JsonObject
        {
            ["generatedAtUtc"] = DateTimeOffset.UtcNow,
            ["warning"] = "This explicitly requested diagnostic report can contain local paths. Do not place it in a public package.",
            ["filesDiscovered"] = index.FilesDiscovered,
            ["filesParsed"] = index.FilesParsed,
            ["isPartial"] = index.IsPartial,
            ["warnings"] = JsonSerializer.SerializeToNode(index.Warnings),
            ["folderPressure"] = JsonSerializer.SerializeToNode(value),
            ["conflicts"] = JsonSerializer.SerializeToNode(Conflicts),
            ["duplicates"] = JsonSerializer.SerializeToNode(Duplicates),
            ["transformMap"] = JsonSerializer.SerializeToNode(TransformMap),
            ["readiness"] = JsonSerializer.SerializeToNode(Readiness)
        };
        string text = Required(DiagnosticReportPath, "Diagnostic report destination");
        AtomicJsonWriteResult atomicJsonWriteResult = await atomicWriter.WriteAsync(new AtomicJsonWriteRequest(text, document, File.Exists(text))).ConfigureAwait(continueOnCapturedContext: true);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("Diagnostic export failed (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
        StatusMessage = "Diagnostic report exported and verified: " + atomicJsonWriteResult.DestinationPath;
    }

    private void RefreshDependencies()
    {
        string text;
        switch (SelectedWorkflow)
        {
            case "Transformation":
            case "Transformation Chain":
            case "Reciprocal Fusion":
                text = "Character catalog";
                break;
            default:
                text = ((SelectedDestinationIndex != 1) ? null : "Character catalog");
                break;
        }
        string selectedFeature = text;
        Dependencies.ReplaceWith(dependencyService.Inspect(Project.Settings, selectedFeature));
    }

    private void RefreshReadiness()
    {
        RefreshDependencies();
        Dictionary<string, bool> dependencies = Dependencies.ToDictionary((DependencyStatus item) => item.Name, (DependencyStatus item) => item.State == DependencyState.Found);
        Readiness.ReplaceWith(diagnosticsService.BuildReadinessReport(Project.Project?.Document, index, dependencies));
        PackageProject project = Project.Project;
        if (project == null)
        {
            return;
        }
        Readiness.Add(new ReadinessFinding("PROJECT_STATE", (project.IsDirty || project.HasUnappliedEditorChanges) ? FindingSeverity.Warning : FindingSeverity.Information, $"Destination {(File.Exists(project.CurrentSaveDestination) ? "exists" : "is missing")}; encoding {project.Document.CharacterEncoding}; save state {project.PersistenceState}; external state {project.ExternalChangeState}; recovery candidates {project.RecoveryCandidates.Count}."));
        Readiness.Add(new ReadinessFinding("DOCUMENT_COUNTS", FindingSeverity.Information, $"{project.Summary.GroupCount} group(s), {project.Summary.RecognizedActionCount} recognized action(s), {project.Summary.UnknownActionCount} unknown action(s)."));
        if (project.Classification.SourceMode == ProjectSourceMode.Unverum)
        {
            string modJsonPath = project.Classification.ModJsonPath;
            Readiness.Add(new ReadinessFinding("UNVERUM_MANIFEST", (modJsonPath == null || !File.Exists(modJsonPath)) ? FindingSeverity.Error : FindingSeverity.Information, (modJsonPath != null && File.Exists(modJsonPath)) ? "Unverum mod.json is present." : "Unverum package mod.json is missing.", modJsonPath));
        }
        else if (project.Classification.SourceMode == ProjectSourceMode.DirectZeroSpark)
        {
            bool flag = false;
            try
            {
                flag = !string.IsNullOrWhiteSpace(Project.Settings.JsonFilesPath) && File.Exists(Project.Settings.JsonFilesPath) && File.ReadAllText(Project.Settings.JsonFilesPath).Contains(Path.GetFileNameWithoutExtension(project.CurrentSaveDestination), StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
            }
            Readiness.Add(new ReadinessFinding("DIRECT_REGISTRATION", (!flag) ? FindingSeverity.Warning : FindingSeverity.Information, flag ? "Direct JSON appears registered in JsonFiles.json." : "Direct registration was not confirmed."));
        }
        int confirmedConflicts = Conflicts.Count(item => item.Severity == FindingSeverity.Error);
        int potentialConflicts = Conflicts.Count - confirmedConflicts;
        if (confirmedConflicts > 0)
        {
            Readiness.Add(new ReadinessFinding("KNOWN_CONFLICTS", FindingSeverity.Error, $"{confirmedConflicts} same-file slot collision coordinate(s) require correction."));
        }
        if (potentialConflicts > 0)
        {
            Readiness.Add(new ReadinessFinding("POTENTIAL_CROSS_FILE_CONFLICTS", FindingSeverity.Warning, $"{potentialConflicts} potential cross-file collision coordinate(s) require enabled-mod review; exact Direct/Unverum mirrors are already collapsed."));
        }
        if (Duplicates.Count > 0)
        {
            Readiness.Add(new ReadinessFinding("KNOWN_DUPLICATES", FindingSeverity.Warning, $"{Duplicates.Count} non-mirror semantic duplicate group(s) require inspection; none are removed automatically."));
        }
        string text = Encoding.UTF8.GetString(documents.Serialize(project.Document));
        if (text.Contains("C:\\Users\\", StringComparison.OrdinalIgnoreCase) || text.Contains("C:\\\\Users\\\\", StringComparison.OrdinalIgnoreCase))
        {
            Readiness.Add(new ReadinessFinding("PRIVATE_PATH_LEAK", FindingSeverity.Error, "The project JSON contains a local Windows user-profile path and is not upload-clean."));
        }
        DonorPreset donorPreset = SelectedDonor;
        if ((object)donorPreset != null && donorPreset.Experimental)
        {
            Readiness.Add(new ReadinessFinding("EXPERIMENTAL_DONOR", FindingSeverity.Warning, "Selected donor '" + donorPreset.Name + "' is experimental. " + string.Join("; ", donorPreset.Prerequisites)));
        }
        if ((object)uploadPreview != null)
        {
            Readiness.Add(new ReadinessFinding("UPLOAD_PREVIEW", (uploadPreview.Warnings.Count != 0) ? FindingSeverity.Warning : FindingSeverity.Information, $"Upload preview includes {uploadPreview.Files.Count((UploadFileDecision item) => item.Included)} and excludes {uploadPreview.Files.Count((UploadFileDecision item) => !item.Included)} file(s)."));
        }
    }

    private void PreviewBuilder()
    {
        try
        {
            preview = BuildPreview();
            BuilderPreviewText = preview.FormattedJson;
            previewConflictCount = FindLivePreviewConflicts(preview);
            ConfirmBuilderConflict = false;
            BuilderStatus = (preview.IsValid ? $"Valid preview: {preview.Entries.Count} action(s), {preview.Warnings.Count} schema warning(s), {previewConflictCount} live slot conflict(s)." : string.Join(Environment.NewLine, preview.Errors));
            ((RelayCommand)ApplyBuilderCommand).NotifyCanExecuteChanged();
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is InvalidOperationException || ex is FormatException) ? 1 : 0) != 0)
        {
            preview = null;
            previewConflictCount = 0;
            BuilderStatus = ex.Message;
            ((RelayCommand)ApplyBuilderCommand).NotifyCanExecuteChanged();
        }
    }

    private BuilderPreview BuildPreview()
    {
        if (SelectedWorkflow == "Create / Clone")
        {
            int dp = ReadIntegerField("DP", 5);
            return builderService.BuildCompleteClone(new CompleteCloneRequest(Required(GroupName, "Group name"), Required(ResultingCharacterId, "New character ID"), Required(PrimaryCharacterId, "Base character ID"), Required(DisplayName, "Display name"), FormName, dp, CloneCostumes: true, CloneItems: true, Field("IconPath"), Field("BPCHRPath"), Field("FaceChip1P"), Field("FaceChip2P"), Field("FaceChipTransformation"), Field("English"), Field("Japanese"), Field("SFX")));
        }
        if (SelectedWorkflow == "Reciprocal Fusion")
        {
            return builderService.BuildFusion(new FusionBuildRequest(Required(GroupName, "Group name"), Required(PrimaryCharacterId, "Character 1"), Required(SecondaryCharacterId, "Character 2"), Required(ResultingCharacterId, "Fusion result"), Field("CopyPart1TransformationAnimationFrom"), Field("CopyPart2TransformationAnimationFrom"), ReadIntegerField("SlotNumber", 0), ReadIntegerField("Panel", 2), ReadIntegerField("SelectAnimationToCopy", 4), ReadIntegerField("AnimationSlotToOverwrite", 3), ReadIntegerField("ConsumeBlastStock", 2), ReadDecimalField("HPRecovery", 10000m)));
        }
        if (SelectedWorkflow == "Transformation Chain")
        {
            return builderService.BuildMany(ParseChain());
        }
        IReadOnlyList<ActionSchema> schemas = SchemasForWorkflow();
        ActionBuildRequest[] requests = schemas.Select((ActionSchema schema, int indexValue) => CreateActionRequest(schema, (schemas.Count > 1) ? schema.CanonicalName : EntryName)).ToArray();
        return builderService.BuildMany(requests);
    }

    private ActionBuildRequest CreateActionRequest(ActionSchema schema, string requestedEntry)
    {
        Dictionary<string, JsonNode> fields = schema.Fields.ToDictionary((ActionFieldSchema field) => field.JsonName, (ActionFieldSchema field) => ValueFor(field));
        string entry = (string.IsNullOrWhiteSpace(requestedEntry) ? schema.CanonicalName : requestedEntry.Trim());
        if (!entry.StartsWith(schema.CanonicalName, StringComparison.Ordinal) && schema.AcceptedJsonNames.All((string name) => !entry.StartsWith(name, StringComparison.Ordinal)))
        {
            entry = schema.CanonicalName + "(" + entry + ")";
        }
        return new ActionBuildRequest(schema.CanonicalName, Required(GroupName, "Group name"), entry, fields);
    }

    private List<ActionBuildRequest> ParseChain()
    {
        List<ActionBuildRequest> list = new List<ActionBuildRequest>();
        string[] array = ChainSteps.Split(new char[2] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int i = 0; i < array.Length; i++)
        {
            string[] array2 = array[i].Split('>', 2, StringSplitOptions.TrimEntries);
            string[] array3 = ((array2.Length == 2) ? array2[1].Split(',', StringSplitOptions.TrimEntries) : Array.Empty<string>());
            if (array2.Length != 2 || array3.Length == 0)
            {
                throw new FormatException($"Chain line {i + 1} must be 'source > result, slot, panel'.");
            }
            string text = Required(array2[0], $"Chain source {i + 1}");
            string text2 = Required(array3[0], $"Chain result {i + 1}");
            int num = ((array3.Length > 1) ? int.Parse(array3[1], CultureInfo.InvariantCulture) : i);
            int num2 = ((array3.Length <= 2) ? 1 : int.Parse(array3[2], CultureInfo.InvariantCulture));
            list.Add(new ActionBuildRequest("SetTransformation", Required(GroupName, "Group name"), $"SetTransformation(Chain{i + 1})", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = text,
                ["ResultingCharacter"] = text2,
                ["SlotNumber"] = num,
                ["Panel"] = num2,
                ["CopyPart1TransformationAnimationFrom"] = Field("CopyPart1TransformationAnimationFrom"),
                ["CopyPart2TransformationAnimationFrom"] = Field("CopyPart2TransformationAnimationFrom"),
                ["SelectAnimationToCopy"] = ReadIntegerField("SelectAnimationToCopy", 0),
                ["AnimationSlotToOverwrite"] = ReadIntegerField("AnimationSlotToOverwrite", 1)
            }));
        }
        return list;
    }

    private JsonNode? ValueFor(ActionFieldSchema field)
    {
        string text = Field(field.JsonName);
        string text2;
        switch (field.JsonName)
        {
            case "TargetCharacterID":
            case "SourceCharacterID":
            case "BaseCharacterID":
                text2 = PrimaryCharacterId;
                break;
            case "NewCharacterID":
            case "ResultingCharacter":
                text2 = ResultingCharacterId;
                break;
            case "SupportCharacter1":
            case "SupportCharacter2":
            case "SupportCharacter":
                text2 = SecondaryCharacterId;
                break;
            case "Name":
                text2 = DisplayName;
                break;
            case "FormName":
                text2 = FormName;
                break;
            default:
                text2 = null;
                break;
        }
        string text3 = text2;
        string text4 = (string.IsNullOrWhiteSpace(text) ? text3 : text);
        if (string.IsNullOrWhiteSpace(text4))
        {
            return null;
        }
        switch (field.Type)
        {
            case JsonFieldType.Boolean:
                return JsonValue.Create(bool.Parse(text4));
            case JsonFieldType.WholeNumber:
                return JsonValue.Create(int.Parse(text4, CultureInfo.InvariantCulture));
            case JsonFieldType.DecimalNumber:
                return JsonValue.Create(decimal.Parse(text4, CultureInfo.InvariantCulture));
            case JsonFieldType.CharacterIdArray:
            case JsonFieldType.StringArray:
            case JsonFieldType.AssetPathArray:
                return ParseArray(text4);
            default:
                return JsonValue.Create(text4);
        }
    }

    private void ApplyBuilder()
    {
        if ((object)preview != null && preview.IsValid && Project.Project != null)
        {
            if (previewConflictCount > 0 && !ConfirmBuilderConflict)
            {
                BuilderStatus = "High-confidence live slot collisions require explicit confirmation before applying to memory.";
                return;
            }
            builderService.Apply(Project.Project.Document, preview);
            ProjectDocumentSummary summary = inspector.BuildSummary(Project.Project.Document, Project.Project.CurrentSaveDestination, Project.Project.Classification.SourceMode);
            Project.RefreshAfterDocumentMutation(summary, $"Applied {preview.Entries.Count} builder action(s) to memory. Save is still required.");
            RefreshReadiness();
            BuilderStatus = $"Applied {preview.Entries.Count} action(s) to memory; disk is unchanged until Save.";
            ConfirmBuilderConflict = false;
        }
    }

    private int FindLivePreviewConflicts(BuilderPreview built)
    {
        if ((object)index == null)
        {
            return 0;
        }
        return built.Entries.Count((BuiltActionEntry entry) => entry.ActionName == "SetTransformation" && entry.Value["TargetCharacterID"] is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string target) && entry.Value["SlotNumber"] is JsonValue jsonValue2 && jsonValue2.TryGetValue<int>(out var slot) && index.Transformations.Any((TransformationReference item) => item.TargetCharacterId.Equals(target, StringComparison.OrdinalIgnoreCase) && item.Slot == slot));
    }

    private async Task PreviewDpAsync()
    {
        if ((object)SelectedCharacter == null)
        {
            throw new InvalidOperationException("Select a character first.");
        }
        if (string.IsNullOrWhiteSpace(Project.Settings.DpEditorConfigPath))
        {
            throw new InvalidOperationException("Configure the optional Mastaklo DP config path in Settings.");
        }
        int value = int.Parse(DpValue, CultureInfo.InvariantCulture);
        DpConfigSnapshot snapshot = await dpService.LoadAsync(Project.Settings.DpEditorConfigPath).ConfigureAwait(continueOnCapturedContext: true);
        dpPreview = dpService.Preview(snapshot, SelectedCharacter.Id, value, IsAdvanced);
        DpStatus = $"Preview: {SelectedCharacter.Id} DP {dpPreview.PreviousDp?.ToString(CultureInfo.InvariantCulture) ?? "not present"} → {value}. No write has occurred.";
        ((AsyncRelayCommand)ApplyDpCommand).NotifyCanExecuteChanged();
    }

    private async Task ApplyDpAsync()
    {
        if ((object)dpPreview != null)
        {
            DpStatus = "DP config saved and verified. Backup: " + await dpService.ApplyAsync(dpPreview, ConfirmLiveWrite).ConfigureAwait(continueOnCapturedContext: true);
            ConfirmLiveWrite = false;
        }
    }

    private async Task ScanIconsAsync()
    {
        SparkForgeSettings settings = Project.Settings;
        Dictionary<string, string> roots = new Dictionary<string, string>
        {
            ["Renderer Direct"] = settings.DirectCharacterRendererIconsFolder,
            ["Renderer Unverum"] = settings.UnverumCharacterRendererIconsFolder,
            ["ZeroSpark PNGs"] = settings.ZeroSparkPngsFolder,
            ["CSS images"] = settings.CssImagesFolder
        };
        CancellationTokenSource scan = BeginScan("Scanning configured icon roots asynchronously…");
        Progress<JsonIndexProgress> progress = new Progress<JsonIndexProgress>(delegate (JsonIndexProgress item)
        {
            ReportScan(item.Stage, item.Completed, item.Total);
        });
        try
        {
            IReadOnlyList<IconFileRecord> readOnlyList = await iconService.ScanAsync(roots, SelectedCharacter?.Id, progress, scan.Token).ConfigureAwait(continueOnCapturedContext: true);
            Icons.ReplaceWith(readOnlyList);
            StatusMessage = $"Found {readOnlyList.Count} matching icon file(s). Raw-PNG loader behavior is not guaranteed.";
        }
        finally
        {
            EndScan(scan);
        }
    }

    private CancellationTokenSource BeginScan(string message)
    {
        activeScan?.Cancel();
        activeScan?.Dispose();
        activeScan = new CancellationTokenSource();
        ScanProgress = 0.0;
        ScanStatus = message;
        StatusMessage = message;
        IsScanning = true;
        return activeScan;
    }

    private void ReportScan(string stage, int completed, int? total)
    {
        bool flag = ((!total.HasValue || total.GetValueOrDefault() <= 0) ? true : false);
        ScanProgress = (flag ? 0.0 : Math.Clamp((double)completed * 100.0 / (double)total.Value, 0.0, 100.0));
        flag = ((!total.HasValue || total.GetValueOrDefault() <= 0) ? true : false);
        ScanStatus = (flag ? stage : $"{stage}: {completed} / {total}");
    }

    private void EndScan(CancellationTokenSource scan)
    {
        if (activeScan == scan)
        {
            scan.Dispose();
            activeScan = null;
            IsScanning = false;
            if (ScanProgress >= 100.0)
            {
                ScanStatus += " — complete";
            }
        }
    }

    private void PreviewIconCopy()
    {
        if ((object)SelectedIcon != null)
        {
            iconCopyPlan = iconService.PreviewCopy(SelectedIcon.Path, Required(IconDestinationFolder, "Icon destination folder"), IconDestinationIsLive);
            IconStatus = $"Dry run: {iconCopyPlan.SourcePath} -> {iconCopyPlan.DestinationPath}. {iconCopyPlan.Warning}";
            ((AsyncRelayCommand)ExecuteIconCopyCommand).NotifyCanExecuteChanged();
        }
    }

    private async Task ExecuteIconCopyAsync()
    {
        if ((object)iconCopyPlan != null)
        {
            string text = await iconService.ExecuteCopyAsync(iconCopyPlan, ConfirmLiveWrite).ConfigureAwait(continueOnCapturedContext: true);
            IconStatus = "Icon copy staged, hash-verified, and installed." + ((text == null) ? string.Empty : (" Backup: " + text));
            ConfirmLiveWrite = false;
            iconCopyPlan = null;
            ((AsyncRelayCommand)ExecuteIconCopyCommand).NotifyCanExecuteChanged();
        }
    }

    private void PreviewUpload()
    {
        if (Project.Project == null)
        {
            UploadStatus = "Open a project package first.";
            return;
        }
        string directoryName = Path.GetDirectoryName(Project.Project.CurrentSaveDestination);
        uploadPreview = uploadService.Preview(directoryName, Required(UploadDestination, "Upload destination"));
        UploadFiles.ReplaceWith(uploadPreview.Files);
        UploadStatus = $"Preview includes {uploadPreview.Files.Count((UploadFileDecision item) => item.Included)} and excludes {uploadPreview.Files.Count((UploadFileDecision item) => !item.Included)} file(s). Source remains read-only.";
        RefreshReadiness();
        ((AsyncRelayCommand)PrepareUploadCommand).NotifyCanExecuteChanged();
    }

    private async Task PrepareUploadAsync()
    {
        if ((object)uploadPreview != null && Project.Project != null)
        {
            UploadPreparationResult uploadPreparationResult = await uploadService.PrepareAsync(uploadPreview, Project.Project.DisplayName).ConfigureAwait(continueOnCapturedContext: true);
            UploadStatus = $"Prepared {uploadPreparationResult.FilesCopied} clean file(s) at {uploadPreparationResult.Destination}.";
        }
    }

    private async Task PreviewMirrorAsync()
    {
        string text = Required(MirrorDestinationPath, "Mirror destination path");
        bool isLiveDestination = text.Contains("steamapps", StringComparison.OrdinalIgnoreCase) || text.Contains("SparkingZERO", StringComparison.OrdinalIgnoreCase);
        mirrorPreview = await mirrorService.PreviewAsync(Required(MirrorSourcePath, "Mirror source path"), text, isLiveDestination).ConfigureAwait(continueOnCapturedContext: true);
        MirrorStatus = $"{mirrorPreview.Classification}: source hash {mirrorPreview.SourceSha256.Substring(0, 12)}. No write has occurred. {string.Join(" ", mirrorPreview.Warnings)}";
        ((AsyncRelayCommand)SyncMirrorCommand).NotifyCanExecuteChanged();
    }

    private async Task SyncMirrorAsync()
    {
        if ((object)mirrorPreview != null)
        {
            MirrorSyncResult mirrorSyncResult = await mirrorService.SyncAsync(mirrorPreview, ConfirmLiveWrite).ConfigureAwait(continueOnCapturedContext: true);
            MirrorStatus = mirrorSyncResult.Message + ((mirrorSyncResult.BackupPath == null) ? string.Empty : (" Backup: " + mirrorSyncResult.BackupPath));
            ConfirmLiveWrite = false;
            mirrorPreview = null;
            ((AsyncRelayCommand)SyncMirrorCommand).NotifyCanExecuteChanged();
        }
    }

    private async Task ImportSettingsAsync()
    {
        string fullPath = Path.GetFullPath(Required(SettingsExchangePath, "Settings import path"));
        await using FileStream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
        SparkForgeSettings sparkForgeSettings = (await JsonSerializer.DeserializeAsync<SparkForgeSettings>((Stream)stream, SettingsJsonOptions, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: true)) ?? throw new InvalidDataException("The imported settings file contains null.");
        if (sparkForgeSettings.Version <= 0)
        {
            throw new InvalidDataException("The imported settings version is invalid.");
        }
        UpdateSettings(sparkForgeSettings);
        await Project.PersistSettingsAsync().ConfigureAwait(continueOnCapturedContext: true);
        StatusMessage = "Settings imported, validated, and saved. Portable-location changes take effect after restart.";
    }

    private async Task ExportSettingsAsync()
    {
        string fullPath = Path.GetFullPath(Required(SettingsExchangePath, "Settings export path"));
        JsonNode document = JsonSerializer.SerializeToNode(Project.Settings, SettingsJsonOptions) ?? throw new InvalidDataException("Settings could not be serialized.");
        AtomicJsonWriteResult atomicJsonWriteResult = await atomicWriter.WriteAsync(new AtomicJsonWriteRequest(fullPath, document, File.Exists(fullPath))).ConfigureAwait(continueOnCapturedContext: true);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("Settings export failed (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
        StatusMessage = "Settings exported atomically to " + atomicJsonWriteResult.DestinationPath + ".";
    }

    private void DiscoverGame()
    {
        string text = dependencyService.DiscoverGameRoot();
        if (text == null)
        {
            StatusMessage = "Steam game discovery found no standard Sparking ZERO installation. Manual paths remain available.";
            return;
        }
        GameRoot = text;
        StatusMessage = "Discovered game root: " + text + ". No game file was changed.";
    }

    private void ResetSettings()
    {
        bool portableMode = Project.Settings.PortableMode;
        UpdateSettings(new SparkForgeSettings
        {
            PortableMode = portableMode
        });
        StatusMessage = "Settings reset to safe defaults in memory. The current portable-mode choice was retained.";
    }

    private void OpenLogs()
    {
        Directory.CreateDirectory(logs.LogDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = logs.LogDirectory,
            UseShellExecute = true
        });
        StatusMessage = "Opened the local structured-log folder.";
    }

    private async Task RefreshTemplatesAsync()
    {
        string selectedId = SelectedLibraryTemplate?.Id;
        ObservableCollection<TemplateLibraryItem> libraryTemplates = LibraryTemplates;
        libraryTemplates.ReplaceWith(await templateLibrary.LoadAsync().ConfigureAwait(continueOnCapturedContext: true));
        SelectedLibraryTemplate = LibraryTemplates.FirstOrDefault((TemplateLibraryItem item) => item.Id == selectedId) ?? LibraryTemplates.FirstOrDefault();
        TemplateStatus = $"Loaded {LibraryTemplates.Count} templates. Built-ins are immutable; personal templates are stored in SparkForge app data.";
    }

    private void OpenTemplateInQuickBuild()
    {
        TemplateLibraryItem templateLibraryItem = SelectedLibraryTemplate;
        QuickBuildViewModel quickBuild = QuickBuild;
        BuiltInTemplateId? builtInTemplateId = templateLibraryItem?.BuiltInId;
        if (builtInTemplateId.HasValue)
        {
            BuiltInTemplateId valueOrDefault = builtInTemplateId.GetValueOrDefault();
            if (quickBuild != null)
            {
                QuickBuildTask task = valueOrDefault switch
                {
                    BuiltInTemplateId.CompleteClone => QuickBuildTask.CompleteClone,
                    BuiltInTemplateId.Customize => QuickBuildTask.CustomizeCharacter,
                    BuiltInTemplateId.Transformation => QuickBuildTask.Transformation,
                    BuiltInTemplateId.TransformationWithRevert => QuickBuildTask.Transformation,
                    BuiltInTemplateId.TransformationChain => QuickBuildTask.TransformationChain,
                    BuiltInTemplateId.ReciprocalFusion => QuickBuildTask.Fusion,
                    BuiltInTemplateId.AdditionalBlast => QuickBuildTask.AdditionalBlast,
                    BuiltInTemplateId.PersonalizeAttack => QuickBuildTask.PersonalizeAttack,
                    BuiltInTemplateId.CostumeUi => QuickBuildTask.CostumeUi,
                    BuiltInTemplateId.Audio => QuickBuildTask.Audio,
                    BuiltInTemplateId.ExperimentalRenameOverride => QuickBuildTask.RenameIdentity,
                    _ => QuickBuildTask.AdvancedAction,
                };
                quickBuild.SelectedTask = quickBuild.TaskChoices.Single((QuickBuildTaskChoice choice) => choice.Task == task);
                SelectedDestinationIndex = 2;
                TemplateStatus = "Opened " + templateLibraryItem.DisplayName + " in Quick Build. Choose characters and fill in the highlighted workflow fields.";
                return;
            }
        }
        TemplateStatus = "Select a built-in workflow template first.";
    }

    private void UpdateTemplateFieldPreview(TemplateLibraryItem? item)
    {
        if ((object)item == null)
        {
            TemplateActionsText = "No template selected.";
            TemplateFieldPreview = "Select a template to inspect its fields.";
            return;
        }
        TemplateActionsText = ((item.Actions.Count == 0) ? "Empty JSON starter" : string.Join(" · ", item.Actions));
        JsonObject jsonObject = new JsonObject { ["ZeroSparkVersion"] = 1 };
        if (item.Actions.Count == 0)
        {
            TemplateFieldPreview = jsonObject.ToJsonString(SettingsJsonOptions);
            return;
        }
        JsonObject jsonObject2 = new JsonObject();
        foreach (string action in item.Actions)
        {
            ActionSchema actionSchema = ZeroSparkActionSchemas.All.FirstOrDefault((ActionSchema candidate) => candidate.CanonicalName.Equals(action, StringComparison.Ordinal));
            if ((object)actionSchema == null)
            {
                jsonObject2[action + "(<entry name>)"] = new JsonObject();
                continue;
            }
            JsonObject jsonObject3 = new JsonObject();
            foreach (ActionFieldSchema field in actionSchema.Fields)
            {
                jsonObject3[field.JsonName] = null;
            }
            jsonObject2[actionSchema.CanonicalName + "(<entry name>)"] = jsonObject3;
        }
        jsonObject["<group name>"] = jsonObject2;
        TemplateFieldPreview = jsonObject.ToJsonString(SettingsJsonOptions);
    }

    private async Task InsertTemplateAsync()
    {
        if ((object)SelectedLibraryTemplate == null || Project.Project == null)
        {
            return;
        }
        TemplateDocumentResult templateDocumentResult = await templateLibrary.OpenAsync(SelectedLibraryTemplate).ConfigureAwait(continueOnCapturedContext: true);
        int num = 0;
        foreach (KeyValuePair<string, JsonNode> item in templateDocumentResult.Document.Root.Where<KeyValuePair<string, JsonNode>>((KeyValuePair<string, JsonNode> item) => item.Key != "ZeroSparkVersion"))
        {
            if (!(item.Value is JsonObject jsonObject))
            {
                continue;
            }
            JsonObject jsonObject3;
            if (Project.Project.Document.Root[item.Key] is JsonObject jsonObject2)
            {
                jsonObject3 = jsonObject2;
            }
            else
            {
                jsonObject3 = new JsonObject();
                Project.Project.Document.Root[item.Key] = jsonObject3;
            }
            foreach (KeyValuePair<string, JsonNode> item2 in jsonObject)
            {
                string text = documents.CreateUniqueEntryName(jsonObject3, item2.Key);
                documents.InsertOrReplaceEntry(Project.Project.Document, item.Key, text, item2.Value);
                num++;
            }
        }
        MarkProjectMutated($"Inserted {num} template action(s) into memory. Resolve placeholders before Save.");
        TemplateStatus = $"Inserted '{SelectedLibraryTemplate.DisplayName}' with {templateDocumentResult.PlaceholderWarnings.Count} placeholder warning(s).";
    }

    private async Task SaveUserTemplateAsync()
    {
        if (Project.Project != null)
        {
            TemplateLibraryItem saved = await templateLibrary.SaveUserAsync(Required(TemplateName, "Template name"), Project.Project.Document).ConfigureAwait(continueOnCapturedContext: true);
            await RefreshTemplatesAsync().ConfigureAwait(continueOnCapturedContext: true);
            SelectedLibraryTemplate = LibraryTemplates.First((TemplateLibraryItem item) => item.Id == saved.Id);
            TemplateStatus = "Saved user template '" + saved.DisplayName + "' atomically.";
        }
    }

    private async Task DuplicateTemplateAsync()
    {
        if ((object)SelectedLibraryTemplate != null)
        {
            await templateLibrary.DuplicateUserAsync(SelectedLibraryTemplate, Required(TemplateName, "New template name")).ConfigureAwait(continueOnCapturedContext: true);
            await RefreshTemplatesAsync().ConfigureAwait(continueOnCapturedContext: true);
            TemplateStatus = "User template duplicated.";
        }
    }

    private async Task DeleteTemplateAsync()
    {
        if ((object)SelectedLibraryTemplate != null)
        {
            bool deleted = await templateLibrary.DeleteUserAsync(SelectedLibraryTemplate).ConfigureAwait(continueOnCapturedContext: true);
            await RefreshTemplatesAsync().ConfigureAwait(continueOnCapturedContext: true);
            TemplateStatus = (deleted ? "User template deleted." : "Built-in templates cannot be deleted.");
        }
    }

    private async Task ImportTemplateAsync()
    {
        if (string.IsNullOrWhiteSpace(TemplateExchangePath))
        {
            TemplateExchangePath = dialogs.PickOpenJson(Project.Settings.LastOpenFolder) ?? string.Empty;
            if (string.IsNullOrWhiteSpace(TemplateExchangePath))
            {
                TemplateStatus = "Template import was cancelled.";
                return;
            }
        }
        await templateLibrary.ImportAsync(Required(TemplateExchangePath, "Template import path"), string.IsNullOrWhiteSpace(TemplateName) ? null : TemplateName).ConfigureAwait(continueOnCapturedContext: true);
        await RefreshTemplatesAsync().ConfigureAwait(continueOnCapturedContext: true);
        TemplateStatus = "Template imported and validated into the user library.";
    }

    private async Task ExportTemplateAsync()
    {
        if ((object)SelectedLibraryTemplate == null)
        {
            return;
        }
        if (string.IsNullOrWhiteSpace(TemplateExchangePath))
        {
            TemplateExchangePath = dialogs.PickSaveJson(Project.Settings.LastSaveFolder, SelectedLibraryTemplate.DisplayName + ".json") ?? string.Empty;
            if (string.IsNullOrWhiteSpace(TemplateExchangePath))
            {
                TemplateStatus = "Template export was cancelled.";
                return;
            }
        }
        await templateLibrary.ExportAsync(SelectedLibraryTemplate, Required(TemplateExchangePath, "Template export path")).ConfigureAwait(continueOnCapturedContext: true);
        TemplateStatus = "Exported '" + SelectedLibraryTemplate.DisplayName + "' through the atomic writer.";
    }

    private async Task CaptureSnapshotAsync()
    {
        if (Project.Project != null)
        {
            string directoryName = Path.GetDirectoryName(Project.Project.CurrentSaveDestination);
            ProjectSnapshot snapshot = await snapshotService.CaptureAsync(Required(SnapshotName, "Snapshot name"), directoryName, snapshotRoot).ConfigureAwait(continueOnCapturedContext: true);
            await RefreshSnapshotsAsync().ConfigureAwait(continueOnCapturedContext: true);
            SelectedSnapshot = Snapshots.FirstOrDefault((ProjectSnapshot item) => item.ManifestPath == snapshot.ManifestPath);
            SnapshotStatus = $"Captured and hash-verified {snapshot.Files.Count} file(s).";
        }
    }

    private async Task RefreshSnapshotsAsync()
    {
        ObservableCollection<ProjectSnapshot> snapshots = Snapshots;
        snapshots.ReplaceWith(await snapshotService.ListAsync(snapshotRoot).ConfigureAwait(continueOnCapturedContext: true));
        SnapshotStatus = $"{Snapshots.Count} named snapshot(s) available in {snapshotRoot}.";
    }

    private async Task RestoreSnapshotAsync()
    {
        if ((object)SelectedSnapshot != null)
        {
            string destination = Required(SnapshotRestoreDestination, "Snapshot restore destination");
            int value = await snapshotService.RestoreAsync(SelectedSnapshot, destination, ConfirmLiveWrite).ConfigureAwait(continueOnCapturedContext: true);
            SnapshotStatus = $"Restored and verified {value} file(s) to {Path.GetFullPath(destination)}.";
            ConfirmLiveWrite = false;
        }
    }

    private void PreviewDuplicateRemoval()
    {
        if ((object)SelectedDuplicate != null && Project.Project != null)
        {
            JsonReference jsonReference = SelectedDuplicate.References.FirstOrDefault((JsonReference item) => item.Path.Equals(Project.Project.CurrentSaveDestination, StringComparison.OrdinalIgnoreCase));
            if ((object)jsonReference == null)
            {
                MaintenanceStatus = "Exact removal is limited to a selected duplicate inside the active JSON.";
                return;
            }
            maintenancePreview = maintenanceService.PreviewRemoveExactDuplicate(Project.Project.Document, new JsonEntryAddress(jsonReference.GroupName, jsonReference.EntryName));
            UpdateMaintenancePreviewStatus();
        }
    }

    private void PreviewRetarget()
    {
        if (Project.Project != null)
        {
            maintenancePreview = maintenanceService.PreviewRetarget(Project.Project.Document, Required(RetargetOldId, "Old character ID"), Required(RetargetNewId, "New character ID"));
            UpdateMaintenancePreviewStatus();
        }
    }

    private void PreviewAssetClean()
    {
        if (Project.Project != null)
        {
            maintenancePreview = maintenanceService.PreviewCleanAssetPaths(Project.Project.Document);
            UpdateMaintenancePreviewStatus();
        }
    }

    private void UpdateMaintenancePreviewStatus()
    {
        MaintenanceStatus = (((object)maintenancePreview == null) ? "No maintenance preview." : $"{maintenancePreview.Operation}: {maintenancePreview.AffectedEntries.Count} affected entry/entries. {string.Join(" ", maintenancePreview.Warnings)}");
        ((RelayCommand)ApplyMaintenanceCommand).NotifyCanExecuteChanged();
    }

    private void ApplyMaintenance()
    {
        if ((object)maintenancePreview != null && Project.Project != null)
        {
            maintenanceService.Apply(Project.Project.Document, maintenancePreview);
            MarkProjectMutated("Applied '" + maintenancePreview.Operation + "' to memory. Save creates and verifies the disk backup.");
            MaintenanceStatus = $"Applied {maintenancePreview.AffectedEntries.Count} change(s) to memory; Save is required.";
            maintenancePreview = null;
            ((RelayCommand)ApplyMaintenanceCommand).NotifyCanExecuteChanged();
        }
    }

    private void MarkProjectMutated(string message)
    {
        if (Project.Project != null)
        {
            ProjectDocumentSummary summary = inspector.BuildSummary(Project.Project.Document, Project.Project.CurrentSaveDestination, Project.Project.Classification.SourceMode);
            Project.RefreshAfterDocumentMutation(summary, message);
            RefreshReadiness();
        }
    }

    private void NotifyTemplateCommandStates()
    {
        ((RelayCommand)OpenTemplateInQuickBuildCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)InsertTemplateCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)DuplicateTemplateCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)DeleteTemplateCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)ExportTemplateCommand).NotifyCanExecuteChanged();
    }

    private void ProjectPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        string propertyName = e.PropertyName;
        if ((propertyName == "Project" || propertyName == "HasProject") ? true : false)
        {
            ((RelayCommand)EditLoadedJsonCommand).NotifyCanExecuteChanged();
            ((RelayCommand)ApplyBuilderCommand).NotifyCanExecuteChanged();
            ((AsyncRelayCommand)InsertTemplateCommand).NotifyCanExecuteChanged();
            ((AsyncRelayCommand)SaveUserTemplateCommand).NotifyCanExecuteChanged();
            OnPropertyChanged("TemplateInsertAvailability");
            ((AsyncRelayCommand)CaptureSnapshotCommand).NotifyCanExecuteChanged();
            ((RelayCommand)PreviewRetargetCommand).NotifyCanExecuteChanged();
            ((RelayCommand)PreviewAssetCleanCommand).NotifyCanExecuteChanged();
            RefreshReadiness();
        }
        else if (propertyName == "Settings")
        {
            OnPropertyChanged("ShowHiddenCharacters");
            FilterCharacters();
        }
    }

    private void UseSelectedCharacter(object? parameter)
    {
        if ((object)SelectedCharacter != null)
        {
            PrimaryCharacterId = SelectedCharacter.Id;
            if (parameter is string text && WorkflowNames.Contains<string>(text, StringComparer.Ordinal))
            {
                SelectedWorkflow = text;
                QuickBuild?.Preselect(text switch
                {
                    "Create / Clone" => QuickBuildTask.CompleteClone,
                    "Rename / Identity" => QuickBuildTask.RenameIdentity,
                    "Customize" => QuickBuildTask.CustomizeCharacter,
                    "Aura / Visuals" => QuickBuildTask.AuraVisuals,
                    "Transformation" => QuickBuildTask.Transformation,
                    "Transformation Chain" => QuickBuildTask.TransformationChain,
                    "Reciprocal Fusion" => QuickBuildTask.Fusion,
                    "Additional Blast" => QuickBuildTask.AdditionalBlast,
                    "Personalize Attack" => QuickBuildTask.PersonalizeAttack,
                    "Costume / UI" => QuickBuildTask.CostumeUi,
                    "Audio" => QuickBuildTask.Audio,
                    _ => QuickBuildTask.AdvancedAction,
                }, SelectedCharacter);
            }
            SelectedDestinationIndex = 2;
        }
    }

    private void UseSelectedDonor()
    {
        if ((object)SelectedDonor != null)
        {
            SelectedWorkflow = "Transformation";
            SetFieldValue("CopyPart1TransformationAnimationFrom", SelectedDonor.Part1CharacterId);
            SetFieldValue("CopyPart2TransformationAnimationFrom", SelectedDonor.Part2CharacterId);
            int? animationSelection = SelectedDonor.AnimationSelection;
            if (animationSelection.HasValue)
            {
                SetFieldValue("SelectAnimationToCopy", animationSelection.GetValueOrDefault().ToString(CultureInfo.InvariantCulture));
            }
            animationSelection = SelectedDonor.OverwriteSlot;
            if (animationSelection.HasValue)
            {
                SetFieldValue("AnimationSlotToOverwrite", animationSelection.GetValueOrDefault().ToString(CultureInfo.InvariantCulture));
            }
            SelectedDestinationIndex = 2;
            BuilderStatus = (SelectedDonor.Experimental ? ("Loaded experimental donor '" + SelectedDonor.Name + "'. Review prerequisites and preview before applying.") : ("Loaded donor '" + SelectedDonor.Name + "'."));
        }
    }

    private IReadOnlyList<ActionSchema> SchemasForWorkflow()
    {
        switch (SelectedWorkflow)
        {
            case "Create / Clone":
                return new global::_003C_003Ez__ReadOnlyArray<ActionSchema>(new ActionSchema[5]
                {
                Schema("CreateCharacter"),
                Schema("CustomizeCharacter"),
                Schema("SetCostume"),
                Schema("SetUIData"),
                Schema("SetAudioFiles")
                });
            case "Rename / Identity":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("CreateCharacter"));
            case "Aura / Visuals":
            case "Customize":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("CustomizeCharacter"));
            case "Transformation":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("SetTransformation"));
            case "Reciprocal Fusion":
            case "Transformation Chain":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("SetTransformation"));
            case "Additional Blast":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("SetAdditionalBlast"));
            case "Personalize Attack":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("PersonalizeAttack"));
            case "Costume / UI":
                return new global::_003C_003Ez__ReadOnlyArray<ActionSchema>(new ActionSchema[2]
                {
                Schema("SetCostume"),
                Schema("SetUIData")
                });
            case "Audio":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("SetAudioFiles"));
            case "Advanced Action Builder":
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(SelectedAdvancedAction);
            default:
                return new global::_003C_003Ez__ReadOnlySingleElementList<ActionSchema>(Schema("SetTransformation"));
        }
    }

    private void RebuildBuilderFields()
    {
        string key = BuilderKey();
        retainedBuilderValues.TryGetValue(key, out Dictionary<string, string> value);
        BuilderFields.Clear();
        IEnumerable<ActionFieldSchema> enumerable = SchemasForWorkflow().SelectMany((ActionSchema schema) => schema.Fields).DistinctBy((ActionFieldSchema field) => field.JsonName);
        if (SelectedWorkflow == "Aura / Visuals")
        {
            enumerable = enumerable.Where(delegate (ActionFieldSchema field)
            {
                switch (field.JsonName)
                {
                    case "TargetCharacterID":
                    case "AuraFX":
                    case "KaiokenAura":
                    case "GetBaseAuraForKaiokenAura":
                    case "BattleAlwaysAuraKey":
                    case "AlwaysAuraKey":
                        return true;
                    default:
                        return false;
                }
            });
        }
        foreach (ActionFieldSchema item in enumerable)
        {
            if (IsAdvanced || item.Requirement == FieldRequirement.Required || item.VisibleInSimpleMode || !(SelectedWorkflow != "Costume / UI"))
            {
                string value2 = value?.GetValueOrDefault(item.JsonName) ?? DefaultValue(item);
                BuilderFieldViewModel builderFieldViewModel = new BuilderFieldViewModel(item, value2);
                builderFieldViewModel.PropertyChanged += BuilderFieldChanged;
                BuilderFields.Add(builderFieldViewModel);
            }
        }
        OnPropertyChanged("BuilderFields");
    }

    private void SaveBuilderValues()
    {
        if (BuilderFields.Count != 0)
        {
            retainedBuilderValues[BuilderKey()] = BuilderFields.ToDictionary<BuilderFieldViewModel, string, string>((BuilderFieldViewModel item) => item.Schema.JsonName, (BuilderFieldViewModel item) => item.Value, StringComparer.Ordinal);
        }
    }

    private void BuilderFieldChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Value")
        {
            ScheduleBuilderPreview();
        }
    }

    private void ScheduleBuilderPreview()
    {
        builderDebounce?.Cancel();
        builderDebounce?.Dispose();
        builderDebounce = new CancellationTokenSource();
        _ = DebouncedPreviewAsync(builderDebounce.Token);
    }

    private async Task DebouncedPreviewAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(350, cancellationToken).ConfigureAwait(continueOnCapturedContext: true);
            PreviewBuilder();
        }
        catch (OperationCanceledException)
        {
        }
    }

    private string BuilderKey()
    {
        if (!(SelectedWorkflow == "Advanced Action Builder"))
        {
            return SelectedWorkflow;
        }
        return "Advanced:" + SelectedAdvancedAction.CanonicalName;
    }

    private string? Field(string name)
    {
        return BuilderFields.FirstOrDefault((BuilderFieldViewModel item) => item.Schema.JsonName == name)?.Value;
    }

    private void SetFieldValue(string name, string? value)
    {
        BuilderFieldViewModel builderFieldViewModel = BuilderFields.FirstOrDefault((BuilderFieldViewModel item) => item.Schema.JsonName == name);
        if (builderFieldViewModel != null)
        {
            builderFieldViewModel.Value = value ?? string.Empty;
            return;
        }
        if (!retainedBuilderValues.TryGetValue(BuilderKey(), out Dictionary<string, string> value2))
        {
            value2 = new Dictionary<string, string>(StringComparer.Ordinal);
            retainedBuilderValues[BuilderKey()] = value2;
        }
        value2[name] = value ?? string.Empty;
    }

    private int ReadIntegerField(string name, int fallback)
    {
        if (!int.TryParse(Field(name), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
        {
            return fallback;
        }
        return result;
    }

    private decimal ReadDecimalField(string name, decimal fallback)
    {
        if (!decimal.TryParse(Field(name), NumberStyles.Number, CultureInfo.InvariantCulture, out var result))
        {
            return fallback;
        }
        return result;
    }

    private static JsonArray ParseArray(string text)
    {
        if (text.TrimStart().StartsWith('['))
        {
            return (JsonNode.Parse(text) as JsonArray) ?? throw new FormatException("Array fields require a JSON array or comma-separated values.");
        }
        JsonNode[] array = (from value in text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                            select JsonValue.Create(value)).ToArray();
        return new JsonArray((ReadOnlySpan<JsonNode?>)array);
    }

    private static string DefaultValue(ActionFieldSchema field)
    {
        if (field.Requirement != FieldRequirement.Required)
        {
            return string.Empty;
        }
        switch (field.Type)
        {
            case JsonFieldType.Boolean:
                return "true";
            case JsonFieldType.WholeNumber:
                return (field.JsonName == "Panel") ? "1" : "0";
            case JsonFieldType.DecimalNumber:
                return "0";
            case JsonFieldType.Enum:
                if (field.EnumChoices.Count > 0)
                {
                    return field.EnumChoices[0];
                }
                break;
            case JsonFieldType.CharacterIdArray:
            case JsonFieldType.StringArray:
            case JsonFieldType.AssetPathArray:
                return "[]";
        }
        return string.Empty;
    }

    private static string Required(string? value, string label)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }
        throw new ArgumentException(label + " is required.");
    }

    private static ActionSchema Schema(string name)
    {
        return ZeroSparkActionSchemas.FindByJsonName(name) ?? throw new InvalidOperationException("Schema '" + name + "' is unavailable.");
    }

    private static string? EmptyToNull(string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }
        return null;
    }

    private static string[] SplitPaths(string value)
    {
        return value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static bool IsInside(string? root, string path)
    {
        if (string.IsNullOrWhiteSpace(root))
        {
            return false;
        }
        string normalizedRoot = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase);
    }

    private void UpdateSettings(SparkForgeSettings settings)
    {
        Project.UpdateSettings(settings);
        OnPropertyChanged(string.Empty);
        RefreshDependencies();
    }

    private async Task RunGuardedAsync(Func<Task> operation, string eventName)
    {
        try
        {
            await operation().ConfigureAwait(continueOnCapturedContext: true);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = eventName + " cancelled.";
        }
        catch (Exception ex2)
        {
            StatusMessage = eventName + " failed: " + ex2.Message;
            await logs.WriteAsync("Error", eventName, ex2.Message, ex2).ConfigureAwait(continueOnCapturedContext: true);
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
