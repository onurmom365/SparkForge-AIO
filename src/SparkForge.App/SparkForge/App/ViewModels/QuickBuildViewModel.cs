using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.App.Services;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Projects;
using SparkForge.Core.ReferenceData;
using SparkForge.Core.Schemas;
using SparkForge.Core.Settings;

namespace SparkForge.App.ViewModels;

public sealed class QuickBuildViewModel : INotifyPropertyChanged, IDisposable
{
    private sealed record ActionEntryLocation(
        string GroupName,
        string EntryName,
        JsonObject Value);

    private readonly ProjectWorkspaceViewModel project;

    private readonly ICharacterCatalogService catalogService;

    private readonly ICharacterPortraitService portraitService;

    private readonly IDonorLibraryService donorService;

    private readonly ISchemaActionBuilderService builders;

    private readonly IQuickBuildExportService exports;

    private readonly ISlotRecommendationService slots;

    private readonly IPathDiscoveryService paths;

    private readonly ICharacterPickerService picker;

    private readonly IProjectDialogService dialogs;

    private readonly IJsonDocumentService documents;

    private readonly QuickBuildSession session = new QuickBuildSession();

    private readonly ObservableCollection<CharacterRecord> recentCharacters = new ObservableCollection<CharacterRecord>();

    private CharacterCatalogSnapshot? catalog;

    private JsonReferenceIndexSnapshot? index;

    private QuickBuildTaskChoice selectedTask;

    private DonorPreset? selectedDonor;

    private DonorPreset? selectedGraphDonor;

    private CharacterRecord? primaryCharacter;

    private CharacterRecord? secondaryCharacter;

    private CharacterRecord? resultCharacter;

    private CharacterRecord? introAnimationDonor;

    private CharacterRecord? characterSelectAnimationDonor;

    private CharacterRecord? skill1Donor;

    private CharacterRecord? skill2Donor;

    private CharacterRecord? blast1Donor;

    private CharacterRecord? blast2Donor;

    private CharacterRecord? ultimateDonor;

    private bool getSkill2ForSkill1;

    private bool getSkill1ForSkill2;

    private bool getBlast2ForBlast1;

    private bool getUltimateForBlast1;

    private bool getBlast1ForBlast2;

    private bool getUltimateForBlast2;

    private CharacterRecord? personalizeSupport1Character;

    private CharacterRecord? personalizeSupport2Character;

    private string groupName = "SparkForgeQuickBuild";

    private string entryName = "QuickBuild";

    private string newCharacterId = "9999_00";

    private string displayName = "Custom Character";

    private string formName = string.Empty;

    private int dp = 5;

    private int panel;

    private int slot;

    private int animationSelection = 1;

    private int? overwriteSlot = 3;

    private int blastCost = 2;

    private decimal hpRecovery = 10000m;

    private bool confirmExperimentalSlot;

    private bool addInsteadOfReplace = true;

    private bool keepCostume;

    private bool reciprocalFusion = true;

    private string fusionType = "Fusion";

    private string auraFx = string.Empty;

    private string kaiokenAura = string.Empty;

    private bool getBaseAuraForKaiokenAura;

    private string battleAuraKey = string.Empty;

    private string alwaysAuraKey = string.Empty;

    private string abilityChoice = "Blast 1";

    private string personalizeAbility = "Blast1";

    private string abilityName = string.Empty;

    private int personalizeAbilityCost = 2;

    private bool includeSecondPersonalizeMove;

    private string secondPersonalizeAbility = "Blast2";

    private string secondAbilityName = string.Empty;

    private int secondPersonalizeAbilityCost = 2;

    private int supportCharacter1CostumeNumber;

    private int supportCharacter2CostumeNumber;

    private string buffTrigger = string.Empty;

    private string costumePath = string.Empty;

    private string iconPath = string.Empty;

    private string cloneFaceChip1P = string.Empty;

    private string cloneFaceChipCharacterSelect1P = string.Empty;

    private string cloneFaceChip2P = string.Empty;

    private string cloneFaceChipCharacterSelect2P = string.Empty;

    private string cloneTransformationIcon = string.Empty;

    private string audioEnglish = string.Empty;

    private string audioJapanese = string.Empty;

    private string audioSfx = string.Empty;

    private string rawDonorPart1 = string.Empty;

    private string rawDonorPart2 = string.Empty;

    private bool useModifiedBullet;

    private bool noCapsule;

    private bool cloneCostumes = true;

    private bool cloneItems = true;

    private bool cloneWholeCharacter = true;

    private bool preserveImportedCloneAssetPaths;

    private CompleteCloneSourceEntries? importedCloneSourceEntries;

    private CloneCustomizationFieldViewModel? cloneIntroAnimationField;

    private SparkForgeJsonDocument? loadedJsonDocument;

    private string? loadedJsonPath;

    private ExistingJsonRecipeDetection? loadedJsonDetection;

    private bool includeRevert;

    private BuilderPreview? preview;

    private string previewText = "Choose characters and task options, then preview the generated sparse JSON.";

    private string status = "Quick Build is projectless. No package or open JSON is required.";

    private SlotRecommendationResult? recommendation;

    private QuickBuildExportKind exportKind;

    private string exportDestination = string.Empty;

    private string exportPackageName = "SparkForgeQuickBuild";

    private string exportJsonName = "SparkForgeQuickBuild.json";

    private bool registerDirectJson;

    private bool isExporting;

    private CancellationTokenSource? recommendationDebounce;

    private Guid graphCanvasRefreshHint;

    private string graphCardSignature = string.Empty;

    private bool disposed;

    private bool isTaskLauncherVisible = true;

    private int guidedStep = 1;

    private bool showFollowOn;

    private bool currentSectionCommitted;

    private CharacterRecord? followOnTarget;

    private ChainJsonMatch? selectedChainJsonMatch;

    public IReadOnlyList<QuickBuildTaskChoice> TaskChoices { get; }

    public IReadOnlyList<QuickBuildTaskGroup> TaskGroups { get; }

    public ObservableCollection<string> CompletedSectionLabels { get; } = new ObservableCollection<string>();

    public IReadOnlyList<KnownNumberChoice> PanelChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[3]
    {
        new KnownNumberChoice(0, "Panel 0 · vanilla/default transformation panel"),
        new KnownNumberChoice(1, "Panel 1 · additional transformation panel"),
        new KnownNumberChoice(2, "Panel 2 · common fusion/Potara panel")
    });

    public IReadOnlyList<SlotChoice> SlotChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<SlotChoice>(new SlotChoice[4]
    {
        new SlotChoice(0, "Slot 0 · Square (PlayStation) / X (Xbox)", IsAdvanced: false),
        new SlotChoice(1, "Slot 1 · Triangle (PlayStation) / Y (Xbox)", IsAdvanced: false),
        new SlotChoice(2, "Slot 2 · Circle (PlayStation) / B (Xbox)", IsAdvanced: false),
        new SlotChoice(3, "Slot 3 · Cross (PlayStation) / A (Xbox)", IsAdvanced: false)
    });

    public IReadOnlyList<KnownNumberChoice> AnimationChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[8]
    {
        new KnownNumberChoice(0, "0 · Powering Up 1"),
        new KnownNumberChoice(1, "1 · Powering Up 2"),
        new KnownNumberChoice(2, "2 · Powering Up 3"),
        new KnownNumberChoice(3, "3 · Powering Down"),
        new KnownNumberChoice(4, "4 · Fusion"),
        new KnownNumberChoice(5, "5 · Potara"),
        new KnownNumberChoice(6, "6 · Powering Up 2 (Alt)"),
        new KnownNumberChoice(7, "7 · Powering Up 3 (Alt)")
    });

    public IReadOnlyList<KnownNullableNumberChoice> OverwriteSlotChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNullableNumberChoice>(new KnownNullableNumberChoice[7]
    {
        new KnownNullableNumberChoice(null, "Omit · valid optional field; preserve loader default"),
        new KnownNullableNumberChoice(0, "0 · Powering Up 1"),
        new KnownNullableNumberChoice(1, "1 · Powering Up 2"),
        new KnownNullableNumberChoice(2, "2 · Powering Up 3"),
        new KnownNullableNumberChoice(3, "3 · Powering Down"),
        new KnownNullableNumberChoice(4, "4 · Powering Down (Alt; use when placing Powering Up)"),
        new KnownNullableNumberChoice(7, "7 · observed import value; outside the field guide's 0–4 list")
    });

    public IReadOnlyList<KnownNumberChoice> BlastCostChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[7]
    {
        new KnownNumberChoice(0, "0 · no blast stock"),
        new KnownNumberChoice(1, "1 · one blast stock"),
        new KnownNumberChoice(2, "2 · two blast stocks"),
        new KnownNumberChoice(3, "3 · three blast stocks"),
        new KnownNumberChoice(4, "4 · four blast stocks"),
        new KnownNumberChoice(5, "5 · five blast stocks"),
        new KnownNumberChoice(6, "6 · six blast stocks")
    });

    public IReadOnlyList<KnownDecimalChoice> HpPresets { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownDecimalChoice>(new KnownDecimalChoice[19]
    {
        new KnownDecimalChoice(0m, "0 · no HP recovery"),
        new KnownDecimalChoice(2000m, "2,000 · observed working transform"),
        new KnownDecimalChoice(3000m, "3,000 · observed chain/revert value"),
        new KnownDecimalChoice(3500m, "3,500 · observed chain/revert value"),
        new KnownDecimalChoice(10000m, "10,000 · observed working fusion"),
        new KnownDecimalChoice(20000m, "20,000 · observed working transform"),
        new KnownDecimalChoice(15000m, "15,000 · observed transform value"),
        new KnownDecimalChoice(25000m, "25,000 · observed working transform"),
        new KnownDecimalChoice(29000m, "29,000 · observed working transform"),
        new KnownDecimalChoice(30000m, "30,000"),
        new KnownDecimalChoice(31000m, "31,000 · observed working transform"),
        new KnownDecimalChoice(32000m, "32,000 · observed working transform"),
        new KnownDecimalChoice(37000m, "37,000 · observed working fusion"),
        new KnownDecimalChoice(33000m, "33,000 · observed transform value"),
        new KnownDecimalChoice(36000m, "36,000 · observed transform value"),
        new KnownDecimalChoice(39000m, "39,000 · observed fusion value"),
        new KnownDecimalChoice(40000m, "40,000"),
        new KnownDecimalChoice(42000m, "42,000 · observed Potara value"),
        new KnownDecimalChoice(46000m, "46,000 · observed Potara value")
    });

    public IReadOnlyList<string> FusionTypes { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "Fusion", "Potara" });

    public IReadOnlyList<string> AdditionalBlastAbilities { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[5] { "Skill 1", "Skill 2", "Blast 1", "Blast 2", "Ultimate" });

    public IReadOnlyList<string> PersonalizeAbilities { get; } = new global::_003C_003Ez__ReadOnlyArray<string>(new string[5] { "Blast1", "Blast2", "Skill1", "Skill2", "Ultimate" });

    public IReadOnlyList<KnownTextChoice> BuffTriggers { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownTextChoice>(new KnownTextChoice[7]
    {
        new KnownTextChoice(string.Empty, "None · always use this blast"),
        new KnownTextChoice("SNK", "SNK · Super Saiyan Blue Evolution form"),
        new KnownTextChoice("KOK", "KOK · Kaioken form"),
        new KnownTextChoice("KO2", "KO2 · Super Saiyan Blue Kaioken form"),
        new KnownTextChoice("ZS1", "ZS1 · documented key; exact style is not specified"),
        new KnownTextChoice("ZS2", "ZS2 · documented key; exact style is not specified"),
        new KnownTextChoice("ZS3", "ZS3 · documented key; exact style is not specified")
    });

    public IReadOnlyList<QuickBuildExportKind> ExportKinds { get; } = Enum.GetValues<QuickBuildExportKind>();

    public ObservableCollection<DonorPreset> FusionDonors { get; } = new ObservableCollection<DonorPreset>();

    public ObservableCollection<DonorPreset> TransformationDonors { get; } = new ObservableCollection<DonorPreset>();

    public ObservableCollection<KnownTextChoice> CharacterIdChoices { get; } = new ObservableCollection<KnownTextChoice>();

    public ObservableCollection<CharacterSelectionCardViewModel> GraphCharacterCards { get; } = new ObservableCollection<CharacterSelectionCardViewModel>();

    public ObservableCollection<ChainJsonMatch> ChainJsonMatches { get; } = new ObservableCollection<ChainJsonMatch>();

    public ObservableCollection<KnownTextChoice> AuraKeyChoices { get; } = new(
        new[]
        {
            new KnownTextChoice(
                string.Empty,
                "Omit · no persistent aura key",
                "Leave the corresponding JSON field out.")
        }.Concat(
            KnownAuraKeys.All.Select(
                item => new KnownTextChoice(item.Value, item.Label, item.Description))));

    public ObservableCollection<CloneCustomizationFieldViewModel> CloneAnimationFields { get; } = new();

    public ObservableCollection<CloneCustomizationFieldViewModel> CloneMoveFields { get; } = new();

    public ObservableCollection<CloneCustomizationFieldViewModel> CloneAuraDataFields { get; } = new();

    public ObservableCollection<PathSettingRowViewModel> PathSettings { get; }

    public CharacterSelectionCardViewModel PrimaryCard { get; }

    public CharacterSelectionCardViewModel SecondaryCard { get; }

    public CharacterSelectionCardViewModel ResultCard { get; }

    public CharacterSelectionCardViewModel IntroAnimationCard { get; }

    public CharacterSelectionCardViewModel CharacterSelectAnimationCard { get; }

    public CharacterSelectionCardViewModel PersonalizeSupport1Card { get; }

    public CharacterSelectionCardViewModel PersonalizeSupport2Card { get; }

    public TransformationGraphWorkspaceViewModel Graph { get; }

    public ChainJsonMatch? SelectedChainJsonMatch
    {
        get
        {
            return selectedChainJsonMatch;
        }
        set
        {
            if (SetField(ref selectedChainJsonMatch, value, "SelectedChainJsonMatch"))
            {
                ((RelayCommand)ImportSelectedChainJsonCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public bool HasChainJsonMatches => ChainJsonMatches.Count > 0;

    public bool HasLoadedJsonSource => loadedJsonDocument != null && loadedJsonDetection != null;

    public bool CanImportLoadedClone => loadedJsonDetection?.HasCloneRecipe == true;

    public bool CanImportLoadedConnections => loadedJsonDetection?.HasConnectionRecipe == true;

    public string LoadedJsonSummary => loadedJsonDetection?.Summary ?? string.Empty;

    public string LoadedJsonSourceLabel => string.IsNullOrWhiteSpace(loadedJsonPath)
        ? string.Empty
        : Path.GetFileName(loadedJsonPath) + " · read-only working source; disk is unchanged";

    public string ChainJsonMatchSummary => HasChainJsonMatches
        ? $"{ChainJsonMatches.Count} indexed JSON file{(ChainJsonMatches.Count == 1 ? string.Empty : "s")} already reference this character."
        : "No matching transformation JSON is currently indexed for this character.";

    public Func<BuilderPreview>? AdvancedPreviewProvider { get; set; }

    public QuickBuildTaskChoice SelectedTask
    {
        get
        {
            return selectedTask;
        }
        set
        {
            if ((object)value == null || !SetField(ref selectedTask, value, "SelectedTask"))
            {
                return;
            }
            session.SelectTask(value.Task);
            guidedStep = 1;
            currentSectionCommitted = false;
            showFollowOn = false;
            if (value.Task == QuickBuildTask.Fusion)
            {
                ApplyFusionTypeDefaults();
            }
            else if (value.Task == QuickBuildTask.AdditionalBlast)
            {
                EnsureSecondaryDefault();
            }
            else if (value.Task == QuickBuildTask.Transformation)
            {
                SecondaryCharacter = null;
                SelectedDonor = TransformationDonors.FirstOrDefault((DonorPreset item) => item.Type.Equals("transformation", StringComparison.OrdinalIgnoreCase)) ?? TransformationDonors.FirstOrDefault();
            }
            else if (value.Task == QuickBuildTask.TransformationChain)
            {
                SelectedDonor = TransformationDonors.FirstOrDefault((DonorPreset item) => item.Type.Equals("transformation", StringComparison.OrdinalIgnoreCase)) ?? TransformationDonors.FirstOrDefault();
            }
            UpdateCardRoles(value.Task);
            preview = null;
            PreviewText = value.Description;
            Status = value.Name + " is ready without a project.";
            NotifyTaskVisibility();
            NotifyGuidedState();
        }
    }

    public bool IsTaskLauncherVisible
    {
        get
        {
            return isTaskLauncherVisible;
        }
        private set
        {
            if (SetField(ref isTaskLauncherVisible, value, "IsTaskLauncherVisible"))
            {
                OnPropertyChanged("IsWorkflowVisible");
            }
        }
    }

    public bool IsWorkflowVisible => !IsTaskLauncherVisible;

    public bool IsGuidedWorkflow => IsClone || IsFusion;

    public int GuidedStep => guidedStep;

    public bool IsGuidedStep1 => IsGuidedWorkflow && guidedStep == 1;

    public bool IsGuidedStep2 => IsGuidedWorkflow && guidedStep == 2;

    public bool IsGuidedStep3 => IsGuidedWorkflow && guidedStep == 3;

    public bool IsGuidedStep4 => IsGuidedWorkflow && guidedStep == 4;

    public bool ShowBuildFinishArea => IsGraph ? Graph.IsWizardStep5 : !IsGuidedWorkflow || IsGuidedStep4;

    public bool ShowAddSectionButton => !IsGraph && !IsGuidedWorkflow && !currentSectionCommitted;

    public bool ShowFollowOn
    {
        get
        {
            return showFollowOn;
        }
        private set
        {
            SetField(ref showFollowOn, value, "ShowFollowOn");
        }
    }

    public string GuidedProgressLabel => IsGuidedWorkflow
        ? $"Step {guidedStep} of 4 · {GuidedStepName()}"
        : "Choose, configure, add to build, then export once.";

    public string GuidedNextLabel => guidedStep == 3
        ? "Add this section"
        : "Next";

    public string FollowOnTargetName => followOnTarget?.Name ?? "the result character";

    public string BuildSessionSummary => CompletedSectionLabels.Count == 0
        ? "No sections added yet. Previewing does not write a file."
        : $"{CompletedSectionLabels.Count} section{(CompletedSectionLabels.Count == 1 ? string.Empty : "s")} · {session.GeneratedPreview?.Entries.Count ?? 0} JSON entries ready in one document.";

    public bool IsClone => selectedTask.Task == QuickBuildTask.CompleteClone;

    public bool IsRename => selectedTask.Task == QuickBuildTask.RenameIdentity;

    public bool IsCustomize => selectedTask.Task == QuickBuildTask.CustomizeCharacter;

    public bool IsAura => selectedTask.Task == QuickBuildTask.AuraVisuals;

    public bool IsTransformation => selectedTask.Task == QuickBuildTask.Transformation;

    public bool IsGraph => selectedTask.Task == QuickBuildTask.TransformationChain;

    public bool IsFusion => selectedTask.Task == QuickBuildTask.Fusion;

    public bool IsAdditionalBlast => selectedTask.Task == QuickBuildTask.AdditionalBlast;

    public bool IsPersonalize => selectedTask.Task == QuickBuildTask.PersonalizeAttack;

    public bool IsCostumeUi => selectedTask.Task == QuickBuildTask.CostumeUi;

    public bool IsAudio => selectedTask.Task == QuickBuildTask.Audio;

    public bool IsAdvancedAction => selectedTask.Task == QuickBuildTask.AdvancedAction;

    public bool IsAdvanced => project.Settings.Mode == SparkForgeMode.Advanced;

    public bool CloneWholeCharacter
    {
        get => cloneWholeCharacter;
        set
        {
            if (SetField(ref cloneWholeCharacter, value, nameof(CloneWholeCharacter)))
            {
                OnPropertyChanged(nameof(CloneSelectiveCharacter));
                OnPropertyChanged(nameof(CloneModeSummary));
                MarkDraftChanged();
            }
        }
    }

    public bool CloneSelectiveCharacter
    {
        get => !CloneWholeCharacter;
        set
        {
            if (value)
            {
                CloneWholeCharacter = false;
            }
        }
    }

    public int CloneSelectedFieldCount =>
        AllCloneCustomizationFields().Count(item => item.IsIncluded)
        + (CharacterSelectAnimationDonor != null
           && !CharacterSelectAnimationDonor.Id.Equals(
               PrimaryCharacter?.Id,
               StringComparison.OrdinalIgnoreCase)
            ? 1
            : 0);

    public string CloneModeSummary => CloneWholeCharacter
        ? "Base copy: every required clone field keeps the base character as its donor."
        : $"Customized copy: the complete base recipe remains present, with {CloneSelectedFieldCount} selected override{(CloneSelectedFieldCount == 1 ? string.Empty : "s")}.";

    public string CloneAssetDefaultsSummary => preserveImportedCloneAssetPaths
        ? "The original clone's model, portrait, UI, and audio paths are preserved. Change only the fields you intend to replace."
        : UsesOfficialCloneAssetDefaults(PrimaryCharacter)
            ? "Official roster paths will be filled automatically for the costume model, item icon, both face chips, both character-select portraits, transformation icon, and English/Japanese/SFX audio."
            : "Mod-character warning: SparkForge cannot safely guess custom model, image, or audio object paths. Supply every path below before adding this clone.";

    public bool RequiresManualCloneAssetPaths =>
        PrimaryCharacter != null
        && !preserveImportedCloneAssetPaths
        && !UsesOfficialCloneAssetDefaults(PrimaryCharacter);

    public static bool RequiresProject => false;

    public CharacterRecord? PrimaryCharacter
    {
        get
        {
            return primaryCharacter;
        }
        private set
        {
            if (SetField(ref primaryCharacter, value, "PrimaryCharacter"))
            {
                PrimaryCard.Character = value;
                foreach (CloneCustomizationFieldViewModel customizationField in AllCloneCustomizationFields())
                {
                    customizationField.SetBaseDefault(value?.Id);
                }
                OnPropertyChanged(nameof(CloneAssetDefaultsSummary));
                OnPropertyChanged(nameof(RequiresManualCloneAssetPaths));
                SyncSession();
                _ = ResolveCardAsync(PrimaryCard, value);
                RefreshChainJsonMatches();
            }
        }
    }

    public CharacterRecord? SecondaryCharacter
    {
        get
        {
            return secondaryCharacter;
        }
        private set
        {
            if (SetField(ref secondaryCharacter, value, "SecondaryCharacter"))
            {
                SecondaryCard.Character = value;
                SyncSession();
                _ = ResolveCardAsync(SecondaryCard, value);
                ((RelayCommand)ClearSupportCharacterCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public CharacterRecord? ResultCharacter
    {
        get
        {
            return resultCharacter;
        }
        private set
        {
            if (SetField(ref resultCharacter, value, "ResultCharacter"))
            {
                ResultCard.Character = value;
                SyncSession();
                _ = ResolveCardAsync(ResultCard, value);
            }
        }
    }

    public CharacterRecord? IntroAnimationDonor
    {
        get
        {
            return introAnimationDonor;
        }
        private set
        {
            if (SetField(ref introAnimationDonor, value, "IntroAnimationDonor"))
            {
                IntroAnimationCard.Character = value;
                _ = ResolveCardAsync(IntroAnimationCard, value);
                if (IsClone && cloneIntroAnimationField != null)
                {
                    if (value == null)
                    {
                        cloneIntroAnimationField.Clear();
                        cloneIntroAnimationField.SetBaseDefault(PrimaryCharacter?.Id);
                    }
                    else
                    {
                        cloneIntroAnimationField.UseCharacter(value.Id);
                    }
                }
                OnPropertyChanged("CustomizeSelectionSummary");
                MarkDraftChanged();
            }
        }
    }

    public CharacterRecord? CharacterSelectAnimationDonor
    {
        get
        {
            return characterSelectAnimationDonor;
        }
        private set
        {
            if (SetField(ref characterSelectAnimationDonor, value, "CharacterSelectAnimationDonor"))
            {
                CharacterSelectAnimationCard.Character = value;
                _ = ResolveCardAsync(CharacterSelectAnimationCard, value);
                OnPropertyChanged("CustomizeSelectionSummary");
                OnPropertyChanged(nameof(CloneSelectedFieldCount));
                OnPropertyChanged(nameof(CloneModeSummary));
                MarkDraftChanged();
            }
        }
    }

    public CharacterRecord? Skill1Donor
    {
        get => skill1Donor;
        private set => SetCustomizeDonor(ref skill1Donor, value, "Skill1Donor");
    }

    public CharacterRecord? Skill2Donor
    {
        get => skill2Donor;
        private set => SetCustomizeDonor(ref skill2Donor, value, "Skill2Donor");
    }

    public CharacterRecord? Blast1Donor
    {
        get => blast1Donor;
        private set => SetCustomizeDonor(ref blast1Donor, value, "Blast1Donor");
    }

    public CharacterRecord? Blast2Donor
    {
        get => blast2Donor;
        private set => SetCustomizeDonor(ref blast2Donor, value, "Blast2Donor");
    }

    public CharacterRecord? UltimateDonor
    {
        get => ultimateDonor;
        private set => SetCustomizeDonor(ref ultimateDonor, value, "UltimateDonor");
    }

    public bool GetSkill2ForSkill1
    {
        get => getSkill2ForSkill1;
        set => SetCustomizeFlag(ref getSkill2ForSkill1, value, "GetSkill2ForSkill1");
    }

    public bool GetSkill1ForSkill2
    {
        get => getSkill1ForSkill2;
        set => SetCustomizeFlag(ref getSkill1ForSkill2, value, "GetSkill1ForSkill2");
    }

    public bool GetBlast2ForBlast1
    {
        get => getBlast2ForBlast1;
        set => SetCustomizeFlag(ref getBlast2ForBlast1, value, "GetBlast2ForBlast1");
    }

    public bool GetUltimateForBlast1
    {
        get => getUltimateForBlast1;
        set => SetCustomizeFlag(ref getUltimateForBlast1, value, "GetUltimateForBlast1");
    }

    public bool GetBlast1ForBlast2
    {
        get => getBlast1ForBlast2;
        set => SetCustomizeFlag(ref getBlast1ForBlast2, value, "GetBlast1ForBlast2");
    }

    public bool GetUltimateForBlast2
    {
        get => getUltimateForBlast2;
        set => SetCustomizeFlag(ref getUltimateForBlast2, value, "GetUltimateForBlast2");
    }

    public string CustomizeSelectionSummary
    {
        get
        {
            List<string> selected = new List<string>();
            AddSelection(selected, "intro animation", IntroAnimationDonor);
            AddSelection(selected, "character-select animation", CharacterSelectAnimationDonor);
            AddSelection(selected, "Skill 1", Skill1Donor);
            AddSelection(selected, "Skill 2", Skill2Donor);
            AddSelection(selected, "Blast 1", Blast1Donor);
            AddSelection(selected, "Blast 2", Blast2Donor);
            AddSelection(selected, "Ultimate", UltimateDonor);
            int swapCount = new[] { GetSkill2ForSkill1, GetSkill1ForSkill2, GetBlast2ForBlast1, GetUltimateForBlast1, GetBlast1ForBlast2, GetUltimateForBlast2 }.Count(value => value);
            if (swapCount > 0)
            {
                selected.Add($"{swapCount} move-slot substitution{(swapCount == 1 ? string.Empty : "s")}");
            }
            return selected.Count == 0
                ? "No customization fields selected yet."
                : "Included in the next preview: " + string.Join(", ", selected) + ".";
        }
    }

    public CharacterRecord? PersonalizeSupport1Character
    {
        get
        {
            return personalizeSupport1Character;
        }
        private set
        {
            if (SetField(ref personalizeSupport1Character, value, "PersonalizeSupport1Character"))
            {
                PersonalizeSupport1Card.Character = value;
                _ = ResolveCardAsync(PersonalizeSupport1Card, value);
                MarkDraftChanged();
            }
        }
    }

    public CharacterRecord? PersonalizeSupport2Character
    {
        get
        {
            return personalizeSupport2Character;
        }
        private set
        {
            if (SetField(ref personalizeSupport2Character, value, "PersonalizeSupport2Character"))
            {
                PersonalizeSupport2Card.Character = value;
                _ = ResolveCardAsync(PersonalizeSupport2Card, value);
                MarkDraftChanged();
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
                    AnimationSelection = value.AnimationSelection ?? AnimationSelection;
                    OverwriteSlot = value.OverwriteSlot ?? OverwriteSlot;
                }
                OnPropertyChanged("SelectedDonorRequiresSupport");
                OnPropertyChanged("SelectedDonorCompatibilityMessage");
                MarkDraftChanged();
            }
        }
    }

    public bool SelectedDonorRequiresSupport => SelectedDonor?.Type.Equals("absorption", StringComparison.OrdinalIgnoreCase) ?? false;

    public string SelectedDonorCompatibilityMessage
    {
        get
        {
            if (!SelectedDonorRequiresSupport)
            {
                DonorPreset? donorPreset = SelectedDonor;
                if ((object)donorPreset == null || !donorPreset.Experimental)
                {
                    return string.Empty;
                }
                return "Experimental donor preset: prerequisites and runtime compatibility are not guaranteed.";
            }
            return "Experimental absorption route: choose the required victim/support character. Runtime behavior is not guaranteed and must be tested in game.";
        }
    }

    public DonorPreset? SelectedGraphDonor
    {
        get
        {
            return selectedGraphDonor;
        }
        set
        {
            if (SetField(ref selectedGraphDonor, value, "SelectedGraphDonor"))
            {
                ((RelayCommand)ApplyGraphDonorCommand).NotifyCanExecuteChanged();
                OnPropertyChanged("SelectedGraphDonorCompatibilityMessage");
            }
        }
    }

    public string SelectedGraphDonorCompatibilityMessage
    {
        get
        {
            DonorPreset? donorPreset = SelectedGraphDonor;
            if ((object)donorPreset == null || !donorPreset.Type.Equals("absorption", StringComparison.OrdinalIgnoreCase))
            {
                DonorPreset? donorPreset2 = SelectedGraphDonor;
                if ((object)donorPreset2 == null || !donorPreset2.Experimental)
                {
                    return string.Empty;
                }
                return "Experimental donor preset: review every prerequisite before export.";
            }
            return "Experimental absorption donor: this route requires a victim/support character and is not guaranteed to work.";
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
            if (SetField(ref groupName, value ?? string.Empty, "GroupName"))
            {
                MarkDraftChanged();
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
            if (SetField(ref entryName, value ?? string.Empty, "EntryName"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string NewCharacterId
    {
        get
        {
            return newCharacterId;
        }
        set
        {
            if (SetField(ref newCharacterId, value ?? string.Empty, "NewCharacterId"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string DisplayName
    {
        get
        {
            return displayName;
        }
        set
        {
            if (SetField(ref displayName, value ?? string.Empty, "DisplayName"))
            {
                MarkDraftChanged();
            }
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
            if (SetField(ref formName, value ?? string.Empty, "FormName"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int Dp
    {
        get
        {
            return dp;
        }
        set
        {
            if (SetField(ref dp, value, "Dp"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int Panel
    {
        get
        {
            return panel;
        }
        set
        {
            if (SetField(ref panel, value, "Panel"))
            {
                ScheduleRecommendation();
            }
        }
    }

    public int Slot
    {
        get
        {
            return slot;
        }
        set
        {
            if (SetField(ref slot, value, "Slot"))
            {
                ConfirmExperimentalSlot = false;
                OnPropertyChanged("AdvancedSlotText");
                OnPropertyChanged("HasUnsupportedSlot");
                OnPropertyChanged("SlotValidationMessage");
                ScheduleRecommendation();
            }
        }
    }

    public string AdvancedSlotText
    {
        get
        {
            return Slot.ToString(CultureInfo.InvariantCulture);
        }
        set
        {
            if (int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
            {
                Slot = result;
            }
            else
            {
                Status = "SlotNumber must be a whole number. Supported values are 0–3.";
            }
        }
    }

    public bool HasUnsupportedSlot
    {
        get
        {
            int num = Slot;
            if (num < 0 || num > 3)
            {
                return true;
            }
            return false;
        }
    }

    public string SlotValidationMessage
    {
        get
        {
            if (!HasUnsupportedSlot)
            {
                return "Supported SlotNumber range: 0–3.";
            }
            return $"Slot {Slot} is invalid or unsupported. It is excluded from occupancy and recommendations; use only with Advanced experimental confirmation.";
        }
    }

    public bool ConfirmExperimentalSlot
    {
        get
        {
            return confirmExperimentalSlot;
        }
        set
        {
            if (SetField(ref confirmExperimentalSlot, value, "ConfirmExperimentalSlot"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int AnimationSelection
    {
        get
        {
            return animationSelection;
        }
        set
        {
            if (SetField(ref animationSelection, value, "AnimationSelection"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int? OverwriteSlot
    {
        get
        {
            return overwriteSlot;
        }
        set
        {
            if (SetField(ref overwriteSlot, value, "OverwriteSlot"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int BlastCost
    {
        get
        {
            return blastCost;
        }
        set
        {
            if (SetField(ref blastCost, value, "BlastCost"))
            {
                MarkDraftChanged();
            }
        }
    }

    public decimal HpRecovery
    {
        get
        {
            return hpRecovery;
        }
        set
        {
            if (SetField(ref hpRecovery, value, "HpRecovery"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool AddInsteadOfReplace
    {
        get
        {
            return addInsteadOfReplace;
        }
        set
        {
            if (SetField(ref addInsteadOfReplace, value, "AddInsteadOfReplace"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool KeepCostume
    {
        get
        {
            return keepCostume;
        }
        set
        {
            if (SetField(ref keepCostume, value, "KeepCostume"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool ReciprocalFusion
    {
        get
        {
            return reciprocalFusion;
        }
        set
        {
            if (SetField(ref reciprocalFusion, value, "ReciprocalFusion"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string FusionType
    {
        get
        {
            return fusionType;
        }
        set
        {
            if (SetField(ref fusionType, value ?? "Fusion", "FusionType"))
            {
                ApplyFusionTypeDefaults();
                MarkDraftChanged();
            }
        }
    }

    public string AuraFx
    {
        get
        {
            return auraFx;
        }
        set
        {
            if (SetField(ref auraFx, value ?? string.Empty, "AuraFx"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string KaiokenAura
    {
        get
        {
            return kaiokenAura;
        }
        set
        {
            if (SetField(ref kaiokenAura, value ?? string.Empty, "KaiokenAura"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool GetBaseAuraForKaiokenAura
    {
        get
        {
            return getBaseAuraForKaiokenAura;
        }
        set
        {
            if (SetField(ref getBaseAuraForKaiokenAura, value, "GetBaseAuraForKaiokenAura"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string BattleAuraKey
    {
        get
        {
            return battleAuraKey;
        }
        set
        {
            if (SetField(ref battleAuraKey, value ?? string.Empty, "BattleAuraKey"))
            {
                RememberAuraKey(value);
                OnPropertyChanged(nameof(BattleAuraDescription));
                MarkDraftChanged();
            }
        }
    }

    public string BattleAuraDescription => DescribeAuraKey(BattleAuraKey);

    public string AlwaysAuraKey
    {
        get
        {
            return alwaysAuraKey;
        }
        set
        {
            if (SetField(ref alwaysAuraKey, value ?? string.Empty, "AlwaysAuraKey"))
            {
                RememberAuraKey(value);
                OnPropertyChanged(nameof(AlwaysAuraDescription));
                MarkDraftChanged();
            }
        }
    }

    public string AlwaysAuraDescription => DescribeAuraKey(AlwaysAuraKey);

    public string AbilityChoice
    {
        get
        {
            return abilityChoice;
        }
        set
        {
            if (SetField(ref abilityChoice, value ?? "Blast 1", "AbilityChoice"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string PersonalizeAbility
    {
        get
        {
            return personalizeAbility;
        }
        set
        {
            if (SetField(ref personalizeAbility, value ?? "Blast1", "PersonalizeAbility"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string AbilityName
    {
        get
        {
            return abilityName;
        }
        set
        {
            if (SetField(ref abilityName, value ?? string.Empty, "AbilityName"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int PersonalizeAbilityCost
    {
        get
        {
            return personalizeAbilityCost;
        }
        set
        {
            if (SetField(ref personalizeAbilityCost, value, "PersonalizeAbilityCost"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool IncludeSecondPersonalizeMove
    {
        get
        {
            return includeSecondPersonalizeMove;
        }
        set
        {
            if (SetField(ref includeSecondPersonalizeMove, value, "IncludeSecondPersonalizeMove"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string SecondPersonalizeAbility
    {
        get
        {
            return secondPersonalizeAbility;
        }
        set
        {
            if (SetField(ref secondPersonalizeAbility, value ?? "Blast2", "SecondPersonalizeAbility"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string SecondAbilityName
    {
        get
        {
            return secondAbilityName;
        }
        set
        {
            if (SetField(ref secondAbilityName, value ?? string.Empty, "SecondAbilityName"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int SecondPersonalizeAbilityCost
    {
        get
        {
            return secondPersonalizeAbilityCost;
        }
        set
        {
            if (SetField(ref secondPersonalizeAbilityCost, value, "SecondPersonalizeAbilityCost"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int SupportCharacter1CostumeNumber
    {
        get
        {
            return supportCharacter1CostumeNumber;
        }
        set
        {
            if (SetField(ref supportCharacter1CostumeNumber, value, "SupportCharacter1CostumeNumber"))
            {
                MarkDraftChanged();
            }
        }
    }

    public int SupportCharacter2CostumeNumber
    {
        get
        {
            return supportCharacter2CostumeNumber;
        }
        set
        {
            if (SetField(ref supportCharacter2CostumeNumber, value, "SupportCharacter2CostumeNumber"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string BuffTrigger
    {
        get
        {
            return buffTrigger;
        }
        set
        {
            if (SetField(ref buffTrigger, value ?? string.Empty, "BuffTrigger"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string CostumePath
    {
        get
        {
            return costumePath;
        }
        set
        {
            if (SetField(ref costumePath, value ?? string.Empty, "CostumePath"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string IconPath
    {
        get
        {
            return iconPath;
        }
        set
        {
            if (SetField(ref iconPath, value ?? string.Empty, "IconPath"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string AudioEnglish
    {
        get
        {
            return audioEnglish;
        }
        set
        {
            if (SetField(ref audioEnglish, value ?? string.Empty, "AudioEnglish"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string AudioJapanese
    {
        get
        {
            return audioJapanese;
        }
        set
        {
            if (SetField(ref audioJapanese, value ?? string.Empty, "AudioJapanese"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string AudioSfx
    {
        get
        {
            return audioSfx;
        }
        set
        {
            if (SetField(ref audioSfx, value ?? string.Empty, "AudioSfx"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string RawDonorPart1
    {
        get
        {
            return rawDonorPart1;
        }
        set
        {
            if (SetField(ref rawDonorPart1, value ?? string.Empty, "RawDonorPart1"))
            {
                MarkDraftChanged();
            }
        }
    }

    public string RawDonorPart2
    {
        get
        {
            return rawDonorPart2;
        }
        set
        {
            if (SetField(ref rawDonorPart2, value ?? string.Empty, "RawDonorPart2"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool UseModifiedBullet
    {
        get
        {
            return useModifiedBullet;
        }
        set
        {
            if (SetField(ref useModifiedBullet, value, "UseModifiedBullet"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool NoCapsule
    {
        get
        {
            return noCapsule;
        }
        set
        {
            if (SetField(ref noCapsule, value, "NoCapsule"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool CloneCostumes
    {
        get
        {
            return cloneCostumes;
        }
        set
        {
            if (SetField(ref cloneCostumes, value, "CloneCostumes"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool CloneItems
    {
        get
        {
            return cloneItems;
        }
        set
        {
            if (SetField(ref cloneItems, value, "CloneItems"))
            {
                MarkDraftChanged();
            }
        }
    }

    public bool IncludeRevert
    {
        get
        {
            return includeRevert;
        }
        private set
        {
            if (SetField(ref includeRevert, value, "IncludeRevert"))
            {
                OnPropertyChanged("RevertSummary");
            }
        }
    }

    public string RevertSummary
    {
        get
        {
            if (!IncludeRevert)
            {
                return "Reverts are optional and are never added automatically.";
            }
            return "Revert enabled: the reverse route always consumes 0 blast stocks.";
        }
    }

    public string PreviewText
    {
        get
        {
            return previewText;
        }
        private set
        {
            SetField(ref previewText, value, "PreviewText");
        }
    }

    public string Status
    {
        get
        {
            return status;
        }
        private set
        {
            SetField(ref status, value, "Status");
        }
    }

    public SlotRecommendationResult? Recommendation
    {
        get
        {
            return recommendation;
        }
        private set
        {
            if (SetField(ref recommendation, value, "Recommendation"))
            {
                ((RelayCommand)UseRecommendationCommand).NotifyCanExecuteChanged();
                OnPropertyChanged("RecommendationMessage");
            }
        }
    }

    public string RecommendationMessage => Recommendation?.Message ?? "Choose a target/source to scan panel and slot availability.";

    public bool IsExporting
    {
        get
        {
            return isExporting;
        }
        private set
        {
            SetField(ref isExporting, value, "IsExporting");
        }
    }

    public QuickBuildExportKind ExportKind
    {
        get
        {
            return exportKind;
        }
        set
        {
            if (SetField(ref exportKind, value, "ExportKind"))
            {
                UpdateExportDestination();
                OnPropertyChanged("IsDirectExport");
                OnPropertyChanged("IsPackageExport");
                OnPropertyChanged("ExportExplanation");
            }
        }
    }

    public bool IsDirectExport => ExportKind == QuickBuildExportKind.DirectZeroSpark;

    public bool IsPackageExport => ExportKind == QuickBuildExportKind.UnverumPackage;

    public string ExportExplanation => ExportKind switch
    {
        QuickBuildExportKind.UnverumPackage => "Creates a complete Unverum package folder containing both mod.json and the generated ZeroSpark JSON.",
        QuickBuildExportKind.ExistingJson => "Merges into the selected JSON file. It does not create or modify mod.json.",
        QuickBuildExportKind.StandaloneJson => "Writes one verified JSON file. It does not create mod.json.",
        QuickBuildExportKind.DirectZeroSpark => "Writes verified JSON to the Direct ZeroSpark folder; optional registration updates JsonFiles.json, never mod.json.",
        _ => "Writes verified JSON into the chosen folder. It does not create mod.json.",
    };

    public string ExportDestination
    {
        get
        {
            return exportDestination;
        }
        set
        {
            SetField(ref exportDestination, value ?? string.Empty, "ExportDestination");
        }
    }

    public string ExportPackageName
    {
        get
        {
            return exportPackageName;
        }
        set
        {
            SetField(ref exportPackageName, value ?? string.Empty, "ExportPackageName");
        }
    }

    public string ExportJsonName
    {
        get
        {
            return exportJsonName;
        }
        set
        {
            SetField(ref exportJsonName, value ?? string.Empty, "ExportJsonName");
        }
    }

    public bool RegisterDirectJson
    {
        get
        {
            return registerDirectJson;
        }
        set
        {
            SetField(ref registerDirectJson, value, "RegisterDirectJson");
        }
    }

    public ICommand PickCharacterCommand { get; }

    public ICommand PreviewCommand { get; }

    public ICommand UseRecommendationCommand { get; }

    public ICommand BrowseExportCommand { get; }

    public ICommand PreviewExportCommand { get; }

    public ICommand ExportCommand { get; }

    public ICommand DetectPathCommand { get; }

    public ICommand DetectAllPathsCommand { get; }

    public ICommand BrowsePathCommand { get; }

    public ICommand ApplyManualPathCommand { get; }

    public ICommand OpenPathCommand { get; }

    public ICommand AddRevertCommand { get; }

    public ICommand ClearSupportCharacterCommand { get; }

    public ICommand ClearPersonalizeSupportCommand { get; }

    public ICommand ClearCustomizeDonorCommand { get; }

    public ICommand RecommendGraphSlotCommand { get; }

    public ICommand UseGraphRecommendationCommand { get; }

    public ICommand ApplyGraphDonorCommand { get; }

    public ICommand ImportChainJsonCommand { get; }

    public ICommand ImportSelectedChainJsonCommand { get; }

    public ICommand ImportLoadedCloneCommand { get; }

    public ICommand ImportLoadedConnectionsCommand { get; }

    public ICommand ChooseChainFollowOnCommand { get; }

    public ICommand FinishChainBuildCommand { get; }

    public ICommand ChooseTaskCommand { get; }

    public ICommand ShowTaskLauncherCommand { get; }

    public ICommand GuidedNextCommand { get; }

    public ICommand GuidedBackCommand { get; }

    public ICommand CompleteSectionCommand { get; }

    public ICommand ChooseFollowOnCommand { get; }

    public ICommand FinishBuildCommand { get; }

    public ICommand UndoLastSectionCommand { get; }

    public ICommand StartNewBuildCommand { get; }

    public Guid GraphCanvasRefreshHint
    {
        get
        {
            return graphCanvasRefreshHint;
        }
        private set
        {
            SetField(ref graphCanvasRefreshHint, value, "GraphCanvasRefreshHint");
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public QuickBuildViewModel(ProjectWorkspaceViewModel project, ICharacterCatalogService catalogService, ICharacterPortraitService portraitService, IDonorLibraryService donorService, ISchemaActionBuilderService builders, IQuickBuildExportService exports, ISlotRecommendationService slots, ITransformationGraphService graphService, IPathDiscoveryService paths, IJsonDocumentService documents, ICharacterPickerService picker, IProjectDialogService dialogs)
    {
        this.project = project ?? throw new ArgumentNullException("project");
        this.catalogService = catalogService ?? throw new ArgumentNullException("catalogService");
        this.portraitService = portraitService ?? throw new ArgumentNullException("portraitService");
        this.donorService = donorService ?? throw new ArgumentNullException("donorService");
        this.builders = builders ?? throw new ArgumentNullException("builders");
        this.exports = exports ?? throw new ArgumentNullException("exports");
        this.slots = slots ?? throw new ArgumentNullException("slots");
        this.paths = paths ?? throw new ArgumentNullException("paths");
        this.picker = picker ?? throw new ArgumentNullException("picker");
        this.dialogs = dialogs ?? throw new ArgumentNullException("dialogs");
        InitializeCloneCustomizationFields();
        ArgumentNullException.ThrowIfNull(graphService, "graphService");
        this.documents = documents ?? throw new ArgumentNullException("documents");
        TaskChoices = CreateTaskChoices();
        TaskGroups = TaskChoices
            .GroupBy(choice => choice.Category, StringComparer.Ordinal)
            .Select(group => new QuickBuildTaskGroup(group.Key, group.ToArray()))
            .ToArray();
        selectedTask = TaskChoices.Single((QuickBuildTaskChoice item) => item.Task == QuickBuildTask.Transformation);
        session.SelectTask(selectedTask.Task);
        PrimaryCard = new CharacterSelectionCardViewModel("Source / Target");
        SecondaryCard = new CharacterSelectionCardViewModel("Support / Participant 2");
        ResultCard = new CharacterSelectionCardViewModel("Result / New Character");
        IntroAnimationCard = new CharacterSelectionCardViewModel("Intro animation donor");
        CharacterSelectAnimationCard = new CharacterSelectionCardViewModel("Character-select animation donor");
        PersonalizeSupport1Card = new CharacterSelectionCardViewModel("Optional support character 1");
        PersonalizeSupport2Card = new CharacterSelectionCardViewModel("Optional support character 2");
        UpdateCardRoles(selectedTask.Task);
        Graph = new TransformationGraphWorkspaceViewModel(graphService, documents, dialogs, () => PickGraphCharacter(), () => catalog?.Characters ?? Array.Empty<CharacterRecord>());
        Graph.PropertyChanged += GraphPropertyChanged;
        PathSettings = new ObservableCollection<PathSettingRowViewModel>(from kind in Enum.GetValues<PathSettingKind>()
                                                                         select new PathSettingRowViewModel(kind, PathDisplayName(kind), IsFilePath(kind)));
        PickCharacterCommand = new RelayCommand(PickCharacter);
        PreviewCommand = new RelayCommand(delegate
        {
            Preview();
        });
        UseRecommendationCommand = new RelayCommand(delegate
        {
            UseRecommendation();
        }, (object? _) => (object)Recommendation?.Recommended != null);
        BrowseExportCommand = new RelayCommand(delegate
        {
            BrowseExport();
        });
        PreviewExportCommand = new AsyncRelayCommand((object? _) => PreviewExportAsync(), (object? _) => !IsExporting);
        ExportCommand = new AsyncRelayCommand((object? _) => ExportAsync(), (object? _) => !IsExporting);
        DetectPathCommand = new RelayCommand(DetectPath);
        DetectAllPathsCommand = new RelayCommand(delegate
        {
            DetectAllPaths();
        });
        BrowsePathCommand = new RelayCommand(BrowsePath);
        ApplyManualPathCommand = new RelayCommand(ApplyManualPath);
        OpenPathCommand = new RelayCommand(OpenPath);
        AddRevertCommand = new RelayCommand(delegate
        {
            AddTransformationRevert();
        });
        ClearSupportCharacterCommand = new RelayCommand(delegate
        {
            SecondaryCharacter = null;
        }, (object? _) => IsTransformation && (object)SecondaryCharacter != null);
        ClearPersonalizeSupportCommand = new RelayCommand(ClearPersonalizeSupport);
        ClearCustomizeDonorCommand = new RelayCommand(ClearCustomizeDonor);
        ChooseCloneFieldDonorCommand = new RelayCommand(ChooseCloneFieldDonor, parameter => parameter is CloneCustomizationFieldViewModel { IsCharacterId: true });
        UseBaseForCloneFieldCommand = new RelayCommand(
            parameter =>
            {
                if (parameter is CloneCustomizationFieldViewModel field && PrimaryCharacter != null)
                {
                    field.UseCharacter(PrimaryCharacter.Id);
                }
            },
            parameter => parameter is CloneCustomizationFieldViewModel { IsCharacterId: true } && PrimaryCharacter != null);
        ClearCloneFieldCommand = new RelayCommand(parameter =>
        {
            if (parameter is CloneCustomizationFieldViewModel field)
            {
                field.Clear();
                field.SetBaseDefault(PrimaryCharacter?.Id);
            }
        });
        ChooseTaskCommand = new RelayCommand(ChooseTask);
        ShowTaskLauncherCommand = new RelayCommand(delegate
        {
            IsTaskLauncherVisible = true;
        });
        GuidedNextCommand = new RelayCommand(delegate
        {
            MoveGuidedStep(1);
        });
        GuidedBackCommand = new RelayCommand(delegate
        {
            MoveGuidedStep(-1);
        }, (object? _) => guidedStep > 1 && guidedStep < 4);
        CompleteSectionCommand = new RelayCommand(delegate
        {
            TryCompleteCurrentSection();
        }, (object? _) => !currentSectionCommitted);
        ChooseFollowOnCommand = new RelayCommand(ChooseFollowOn);
        FinishBuildCommand = new RelayCommand(delegate
        {
            FinishBuild();
        });
        UndoLastSectionCommand = new RelayCommand(delegate
        {
            UndoLastSection();
        }, (object? _) => CompletedSectionLabels.Count > 0);
        StartNewBuildCommand = new RelayCommand(delegate
        {
            StartNewBuild();
        });
        RecommendGraphSlotCommand = new RelayCommand(RecommendGraphSlot, (object? parameter) => parameter is TransformationGraphEdge);
        UseGraphRecommendationCommand = new RelayCommand(UseGraphRecommendation, delegate (object? parameter)
        {
            if (parameter is TransformationGraphEdge transformationGraphEdge)
            {
                SlotRecommendationResult slotRecommendation = transformationGraphEdge.SlotRecommendation;
                if ((object)slotRecommendation != null)
                {
                    return (object)slotRecommendation.Recommended != null;
                }
            }
            return false;
        });
        ApplyGraphDonorCommand = new RelayCommand(ApplyGraphDonor, (object? parameter) => parameter is TransformationGraphEdge && (object)SelectedGraphDonor != null);
        ImportChainJsonCommand = new RelayCommand(delegate
        {
            string path = dialogs.PickOpenJson(project.Settings.LastOpenFolder);
            if (!string.IsNullOrWhiteSpace(path))
            {
                ImportChainJson(path);
            }
        });
        ImportSelectedChainJsonCommand = new RelayCommand(delegate
        {
            if (SelectedChainJsonMatch != null)
            {
                ImportChainJson(SelectedChainJsonMatch.Path, PrimaryCharacter);
            }
        }, (object? _) => SelectedChainJsonMatch != null);
        ImportLoadedCloneCommand = new RelayCommand(
            delegate { ImportLoadedCloneRecipe(); },
            (object? _) => CanImportLoadedClone);
        ImportLoadedConnectionsCommand = new RelayCommand(
            delegate { ImportLoadedConnections(); },
            (object? _) => CanImportLoadedConnections);
        ChooseChainFollowOnCommand = new RelayCommand(ChooseChainFollowOn, (object? _) => Graph.SelectedTerminalNode != null);
        FinishChainBuildCommand = new RelayCommand(delegate
        {
            if (!currentSectionCommitted && !TryCompleteCurrentSection())
            {
                return;
            }
            FinishBuild();
        }, (object? _) => Graph.Edges.Count > 0);
        project.PropertyChanged += ProjectPropertyChanged;
        UpdateExportDestination();
        RefreshPathRowsFromSettings();
    }

    public async Task InitializeAsync()
    {
        catalog = await catalogService.LoadAsync(project.Settings).ConfigureAwait(continueOnCapturedContext: true);
        IReadOnlyList<CharacterRecord> characters = catalog.Characters;
        Replace(CharacterIdChoices, from item in characters.OrderBy<CharacterRecord, string>((CharacterRecord item) => item.Name, StringComparer.OrdinalIgnoreCase).ThenBy<CharacterRecord, string>((CharacterRecord item) => item.Id, StringComparer.OrdinalIgnoreCase)
                                    select new KnownTextChoice(item.Id, item.Name + " · " + item.Id));
        PrimaryCharacter = characters.FirstOrDefault((CharacterRecord item) => item.Id == "0000_00") ?? ((characters.Count > 0) ? characters[0] : null);
        SecondaryCharacter = (IsTransformation ? null : (characters.FirstOrDefault((CharacterRecord item) => item.Id == "0020_00") ?? ((characters.Count > 1) ? characters[1] : null)));
        ResultCharacter = characters.FirstOrDefault((CharacterRecord item) => item.Id == "0120_00") ?? ((characters.Count > 2) ? characters[2] : null);
        IReadOnlyList<DonorPreset> source = await donorService.LoadAsync().ConfigureAwait(continueOnCapturedContext: true);
        Replace(FusionDonors, source.Where((DonorPreset item) => item.Type.Equals("fusion", StringComparison.OrdinalIgnoreCase)));
        Replace(TransformationDonors, source.Where((DonorPreset item) => !item.Type.Equals("fusion", StringComparison.OrdinalIgnoreCase)));
        SelectedDonor = TransformationDonors.FirstOrDefault();
        SelectedGraphDonor = TransformationDonors.FirstOrDefault();
        if (SelectedTask.Task == QuickBuildTask.Fusion)
        {
            ApplyFusionTypeDefaults();
        }
        CorrectRendererIconPaths();
        Status = $"Quick Build loaded {characters.Count} characters, {FusionDonors.Count} fusion donors, and {TransformationDonors.Count} transformation donors.";
        ScheduleRecommendation();
    }

    public void SetReferenceIndex(JsonReferenceIndexSnapshot? snapshot)
    {
        index = snapshot;
        RefreshChainJsonMatches();
        ScheduleRecommendation();
    }

    public ICommand ChooseCloneFieldDonorCommand { get; }

    public ICommand UseBaseForCloneFieldCommand { get; }

    public ICommand ClearCloneFieldCommand { get; }

    public void Preselect(QuickBuildTask task, CharacterRecord character)
    {
        SelectedTask = TaskChoices.Single((QuickBuildTaskChoice item) => item.Task == task);
        PrimaryCharacter = character;
        if (task == QuickBuildTask.TransformationChain && Graph.Nodes.Count == 0)
        {
            Graph.BeginWithCharacter(character);
        }
        IsTaskLauncherVisible = false;
    }

    public bool ImportChainJson(string path, CharacterRecord? focusCharacter = null)
    {
        if (!Graph.ImportFromPath(path))
        {
            return false;
        }
        SelectedTask = TaskChoices.Single(item => item.Task == QuickBuildTask.TransformationChain);
        if (focusCharacter != null)
        {
            PrimaryCharacter = focusCharacter;
        }
        ExportKind = QuickBuildExportKind.ExistingJson;
        ExportDestination = Path.GetFullPath(path);
        ExportJsonName = Path.GetFileName(path);
        ExportPackageName = Path.GetFileNameWithoutExtension(path);
        IsTaskLauncherVisible = false;
        currentSectionCommitted = false;
        preview = null;
        string editor = Graph.IsFusionStyle ? "Fusion Connection Wizard" : "Transformation Chain Wizard";
        Status = $"Loaded {Path.GetFileName(path)} into the {editor} as an in-memory working copy. No file was changed. Exporting back to this path requires overwrite approval";
        if (IsInside(project.Settings.GameRoot, path))
        {
            Status += " and a separate live-game confirmation.";
        }
        else
        {
            Status += ".";
        }
        foreach (TransformationGraphEdge edge in Graph.Edges)
        {
            RecommendGraphSlot(edge);
        }
        RefreshChainJsonMatches();
        return true;
    }

    public bool ImportExistingJson(SparkForgeJsonDocument document, string path)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        string fullPath = Path.GetFullPath(path);
        SparkForgeJsonDocument snapshot = documents.Load(documents.Serialize(document));
        ExistingJsonRecipeDetection detection = ExistingJsonRecipeDetector.Detect(snapshot);
        session.ClearCompletedSections();
        CompletedSectionLabels.Clear();
        session.AttachSource(snapshot, fullPath, snapshot.Root.ToJsonString());
        loadedJsonDocument = snapshot;
        loadedJsonPath = fullPath;
        loadedJsonDetection = detection;
        importedCloneSourceEntries = null;
        preview = null;
        currentSectionCommitted = false;
        ShowFollowOn = false;
        ExportKind = QuickBuildExportKind.ExistingJson;
        ExportDestination = fullPath;
        ExportJsonName = Path.GetFileName(fullPath);
        ExportPackageName = Path.GetFileNameWithoutExtension(fullPath);
        NotifyLoadedJsonChanged();

        bool routed = detection.Kind switch
        {
            ExistingJsonRecipeKind.Clone => ImportLoadedCloneRecipe(),
            ExistingJsonRecipeKind.Transformation or ExistingJsonRecipeKind.Fusion =>
                ImportLoadedConnections(),
            _ => false
        };
        if (!routed)
        {
            IsTaskLauncherVisible = true;
            Status = detection.Summary + " Nothing has been written.";
        }
        NotifyBuildSessionChanged();
        return routed || detection.RecognizedActionCount > 0;
    }

    private bool ImportLoadedConnections()
    {
        if (loadedJsonDocument == null || string.IsNullOrWhiteSpace(loadedJsonPath))
        {
            Status = "Open a JSON before choosing a connection editor.";
            return false;
        }
        if (!Graph.ImportFromDocument(loadedJsonDocument, loadedJsonPath))
        {
            return false;
        }
        SelectedTask = TaskChoices.Single(item => item.Task == QuickBuildTask.TransformationChain);
        ExportKind = QuickBuildExportKind.ExistingJson;
        ExportDestination = loadedJsonPath;
        ExportJsonName = Path.GetFileName(loadedJsonPath);
        ExportPackageName = Path.GetFileNameWithoutExtension(loadedJsonPath);
        IsTaskLauncherVisible = false;
        currentSectionCommitted = false;
        preview = null;
        string editor = Graph.IsFusionStyle
            ? "Fusion Connection Wizard"
            : "Transformation Chain Wizard";
        Status = $"Detected and loaded {Path.GetFileName(loadedJsonPath)} into the {editor}. The source remains an in-memory working copy until export; unrelated and unknown entries stay preserved.";
        foreach (TransformationGraphEdge edge in Graph.Edges)
        {
            RecommendGraphSlot(edge);
        }
        return true;
    }

    private bool ImportLoadedCloneRecipe()
    {
        if (loadedJsonDocument == null || string.IsNullOrWhiteSpace(loadedJsonPath))
        {
            Status = "Open a JSON before choosing the Clone Wizard.";
            return false;
        }
        ActionEntryLocation[] createEntries = FindEntries(
            loadedJsonDocument,
            "CreateCharacter").ToArray();
        if (createEntries.Length != 1)
        {
            Status = createEntries.Length == 0
                ? "This JSON does not contain a CreateCharacter recipe."
                : "This JSON contains multiple clone recipes. Choose a specific recipe in Advanced mode; no automatic selection was made.";
            IsTaskLauncherVisible = true;
            return false;
        }

        ActionEntryLocation create = createEntries[0];
        string newCharacterId = Text(create.Value["NewCharacterID"]);
        string baseCharacterId = Text(create.Value["BaseCharacterID"]);
        if (string.IsNullOrWhiteSpace(newCharacterId)
            || string.IsNullOrWhiteSpace(baseCharacterId))
        {
            Status = "The CreateCharacter recipe is missing NewCharacterID or BaseCharacterID. It was not rewritten.";
            return false;
        }

        ActionEntryLocation? customize = FindCompanion(
            loadedJsonDocument,
            create.GroupName,
            "CustomizeCharacter",
            newCharacterId);
        ActionEntryLocation? costume = FindCompanion(
            loadedJsonDocument,
            create.GroupName,
            "SetCostume",
            newCharacterId);
        ActionEntryLocation? ui = FindCompanion(
            loadedJsonDocument,
            create.GroupName,
            "SetUIData",
            newCharacterId);
        ActionEntryLocation? audio = FindCompanion(
            loadedJsonDocument,
            create.GroupName,
            "SetAudioFiles",
            newCharacterId);
        importedCloneSourceEntries = new CompleteCloneSourceEntries(
            SourceEntry(create),
            SourceEntryOrNull(customize),
            SourceEntryOrNull(costume),
            SourceEntryOrNull(ui),
            SourceEntryOrNull(audio));

        foreach (CloneCustomizationFieldViewModel field in AllCloneCustomizationFields())
        {
            field.Clear();
        }
        CharacterRecord baseCharacter = FindCharacter(baseCharacterId)
            ?? catalogService.CreateManual(baseCharacterId, baseCharacterId);
        SelectedTask = TaskChoices.Single(item => item.Task == QuickBuildTask.CompleteClone);
        PrimaryCharacter = baseCharacter;
        GroupName = create.GroupName;
        NewCharacterId = newCharacterId;
        DisplayName = Text(create.Value["Name"]);
        FormName = Text(create.Value["FormName"]);
        Dp = Integer(create.Value["DP"], 5);
        CloneCostumes = Boolean(create.Value["CloneCostumes"], true);
        CloneItems = Boolean(create.Value["CloneItems"], true);

        LoadCloneCustomizeFields(customize?.Value, baseCharacterId);
        preserveImportedCloneAssetPaths = HasCompleteCloneAssetPaths(costume, ui, audio);
        IconPath = Text(costume?.Value["IconPath"]);
        CostumePath = Text(costume?.Value["BPCHRPath"]);
        CloneFaceChip1P = Text(ui?.Value["FaceChip1P"]);
        CloneFaceChip2P = Text(ui?.Value["FaceChip2P"]);
        CloneFaceChipCharacterSelect1P = Text(ui?.Value["FaceChipCharacterSelect1P"]);
        CloneFaceChipCharacterSelect2P = Text(ui?.Value["FaceChipCharacterSelect2P"]);
        CloneTransformationIcon = Text(ui?.Value["FaceChipTransformation"]);
        string characterSelectAnimation = Text(ui?.Value["CharacterSelectAnimation"]);
        CharacterSelectAnimationDonor =
            string.IsNullOrWhiteSpace(characterSelectAnimation)
            || characterSelectAnimation.Equals(
                baseCharacterId,
                StringComparison.OrdinalIgnoreCase)
                ? null
                : FindCharacter(characterSelectAnimation)
                  ?? catalogService.CreateManual(
                      characterSelectAnimation,
                      characterSelectAnimation);
        string introAnimation = cloneIntroAnimationField?.Value ?? string.Empty;
        IntroAnimationDonor =
            string.IsNullOrWhiteSpace(introAnimation)
            || introAnimation.Equals(baseCharacterId, StringComparison.OrdinalIgnoreCase)
                ? null
                : FindCharacter(introAnimation)
                  ?? catalogService.CreateManual(introAnimation, introAnimation);
        CloneWholeCharacter = CloneSelectedFieldCount == 0;
        AudioEnglish = Text(audio?.Value["English"]);
        AudioJapanese = Text(audio?.Value["Japanese"]);
        AudioSfx = Text(audio?.Value["SFX"]);
        OnPropertyChanged(nameof(CloneAssetDefaultsSummary));
        OnPropertyChanged(nameof(RequiresManualCloneAssetPaths));
        SetGuidedStep(1);
        IsTaskLauncherVisible = false;
        Status = $"Detected one clone recipe in {Path.GetFileName(loadedJsonPath)} and prefilled the Clone Wizard. The original JSON is unchanged; saving over it still requires approval and creates a recoverable backup.";
        return true;
    }

    private void LoadCloneCustomizeFields(JsonObject? value, string baseCharacterId)
    {
        if (value == null)
        {
            return;
        }
        foreach (CloneCustomizationFieldViewModel field in AllCloneCustomizationFields())
        {
            JsonNode? node = value[field.JsonName];
            if (node == null)
            {
                continue;
            }
            if (field.IsBoolean)
            {
                if (node is JsonValue booleanNode
                    && booleanNode.TryGetValue(out bool booleanValue)
                    && booleanValue)
                {
                    field.BooleanValue = true;
                }
                continue;
            }
            string fieldValue = Text(node);
            bool differsFromBase = field.IsCharacterId
                ? !fieldValue.Equals(baseCharacterId, StringComparison.OrdinalIgnoreCase)
                : !string.IsNullOrWhiteSpace(fieldValue);
            if (differsFromBase)
            {
                field.Value = fieldValue;
            }
        }
    }

    private static IEnumerable<ActionEntryLocation> FindEntries(
        SparkForgeJsonDocument document,
        string actionName)
    {
        foreach ((string groupName, JsonNode? groupNode) in document.Root)
        {
            if (groupNode is not JsonObject group)
            {
                continue;
            }
            foreach ((string entryName, JsonNode? entryNode) in group)
            {
                if (entryNode is JsonObject value
                    && ExistingJsonRecipeDetector.ActionName(entryName)
                        .Equals(actionName, StringComparison.Ordinal))
                {
                    yield return new ActionEntryLocation(groupName, entryName, value);
                }
            }
        }
    }

    private static ActionEntryLocation? FindCompanion(
        SparkForgeJsonDocument document,
        string groupName,
        string actionName,
        string targetCharacterId)
    {
        return FindEntries(document, actionName)
            .FirstOrDefault(entry =>
                entry.GroupName.Equals(groupName, StringComparison.Ordinal)
                && Text(entry.Value["TargetCharacterID"])
                    .Equals(targetCharacterId, StringComparison.OrdinalIgnoreCase));
    }

    private static CompleteCloneSourceEntry SourceEntry(ActionEntryLocation entry)
    {
        return new CompleteCloneSourceEntry(
            entry.EntryName,
            (JsonObject)entry.Value.DeepClone());
    }

    private static CompleteCloneSourceEntry? SourceEntryOrNull(ActionEntryLocation? entry)
    {
        return entry == null ? null : SourceEntry(entry);
    }

    private static string Text(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue(out string? text)
            ? text ?? string.Empty
            : string.Empty;
    }

    private static int Integer(JsonNode? node, int fallback)
    {
        return node is JsonValue value && value.TryGetValue(out int number)
            ? number
            : fallback;
    }

    private static bool Boolean(JsonNode? node, bool fallback)
    {
        return node is JsonValue value && value.TryGetValue(out bool flag)
            ? flag
            : fallback;
    }

    private static bool HasCompleteCloneAssetPaths(
        ActionEntryLocation? costume,
        ActionEntryLocation? ui,
        ActionEntryLocation? audio)
    {
        if (costume == null || ui == null || audio == null)
        {
            return false;
        }
        JsonNode?[] required =
        {
            costume.Value["IconPath"],
            costume.Value["BPCHRPath"],
            ui.Value["FaceChip1P"],
            ui.Value["FaceChip2P"],
            ui.Value["FaceChipCharacterSelect1P"],
            ui.Value["FaceChipCharacterSelect2P"],
            ui.Value["FaceChipTransformation"],
            audio.Value["English"],
            audio.Value["Japanese"],
            audio.Value["SFX"]
        };
        return required.All(node => !string.IsNullOrWhiteSpace(Text(node)));
    }

    private void NotifyLoadedJsonChanged()
    {
        OnPropertyChanged(nameof(HasLoadedJsonSource));
        OnPropertyChanged(nameof(CanImportLoadedClone));
        OnPropertyChanged(nameof(CanImportLoadedConnections));
        OnPropertyChanged(nameof(LoadedJsonSummary));
        OnPropertyChanged(nameof(LoadedJsonSourceLabel));
        ((RelayCommand)ImportLoadedCloneCommand).NotifyCanExecuteChanged();
        ((RelayCommand)ImportLoadedConnectionsCommand).NotifyCanExecuteChanged();
    }

    private void RefreshChainJsonMatches()
    {
        string? characterId = PrimaryCharacter?.Id;
        string? selectedPath = SelectedChainJsonMatch?.Path;
        ChainJsonMatches.Clear();
        if (index != null && !string.IsNullOrWhiteSpace(characterId))
        {
            foreach (IGrouping<string, TransformationReference> group in index.Transformations
                         .Where(item =>
                             item.TargetCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase)
                             || item.ResultingCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase))
                         .GroupBy(item => item.Path, StringComparer.OrdinalIgnoreCase)
                         .OrderBy(group => Path.GetFileName(group.Key), StringComparer.OrdinalIgnoreCase))
            {
                TransformationReference[] routes = group.ToArray();
                ChainJsonMatches.Add(new ChainJsonMatch(
                    group.Key,
                    routes[0].SourceBucket,
                    routes.Count(item => item.TargetCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase)),
                    routes.Count(item => item.ResultingCharacterId.Equals(characterId, StringComparison.OrdinalIgnoreCase)),
                    routes.Count(item => item.IsRevertLike),
                    routes.Count(item => !string.IsNullOrWhiteSpace(item.SupportCharacterId))));
            }
        }
        SelectedChainJsonMatch = ChainJsonMatches.FirstOrDefault(item => item.Path.Equals(selectedPath, StringComparison.OrdinalIgnoreCase))
            ?? ChainJsonMatches.FirstOrDefault();
        OnPropertyChanged("HasChainJsonMatches");
        OnPropertyChanged("ChainJsonMatchSummary");
    }

    private void ChooseTask(object? parameter)
    {
        if (parameter is not QuickBuildTaskChoice choice)
        {
            return;
        }

        SelectedTask = choice;
        IsTaskLauncherVisible = false;
        Status = choice.Name + " is ready. Nothing is written until the final export.";
    }

    private void MoveGuidedStep(int direction)
    {
        if (!IsGuidedWorkflow)
        {
            return;
        }
        if (direction < 0)
        {
            SetGuidedStep(Math.Max(1, guidedStep - 1));
            return;
        }

        try
        {
            if (guidedStep == 1)
            {
                RequiredCharacter(PrimaryCharacter, IsFusion ? "first fusion participant" : "base character");
                if (IsFusion)
                {
                    RequiredCharacter(SecondaryCharacter, "second fusion participant");
                }
                SetGuidedStep(2);
            }
            else if (guidedStep == 2)
            {
                if (IsFusion)
                {
                    RequiredCharacter(ResultCharacter, "fusion result");
                }
                else
                {
                    Required(NewCharacterId, "New character ID");
                    Required(DisplayName, "Display name");
                }
                SetGuidedStep(3);
            }
            else if (guidedStep == 3 && TryCompleteCurrentSection())
            {
                SetGuidedStep(4);
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException)
        {
            Status = ex.Message;
        }
    }

    public string CloneFaceChip1P
    {
        get => cloneFaceChip1P;
        set
        {
            if (SetField(ref cloneFaceChip1P, value ?? string.Empty, nameof(CloneFaceChip1P)))
            {
                MarkDraftChanged();
            }
        }
    }

    public string CloneFaceChipCharacterSelect1P
    {
        get => cloneFaceChipCharacterSelect1P;
        set
        {
            if (SetField(
                    ref cloneFaceChipCharacterSelect1P,
                    value ?? string.Empty,
                    nameof(CloneFaceChipCharacterSelect1P)))
            {
                MarkDraftChanged();
            }
        }
    }

    public string CloneFaceChip2P
    {
        get => cloneFaceChip2P;
        set
        {
            if (SetField(ref cloneFaceChip2P, value ?? string.Empty, nameof(CloneFaceChip2P)))
            {
                MarkDraftChanged();
            }
        }
    }

    public string CloneFaceChipCharacterSelect2P
    {
        get => cloneFaceChipCharacterSelect2P;
        set
        {
            if (SetField(
                    ref cloneFaceChipCharacterSelect2P,
                    value ?? string.Empty,
                    nameof(CloneFaceChipCharacterSelect2P)))
            {
                MarkDraftChanged();
            }
        }
    }

    public string CloneTransformationIcon
    {
        get => cloneTransformationIcon;
        set
        {
            if (SetField(ref cloneTransformationIcon, value ?? string.Empty, nameof(CloneTransformationIcon)))
            {
                MarkDraftChanged();
            }
        }
    }

    private bool TryCompleteCurrentSection()
    {
        try
        {
            BuilderPreview current = BuildPreview();
            session.SetGeneratedPreview(current);
            if (!current.IsValid)
            {
                preview = current;
                PreviewText = current.FormattedJson;
                Status = string.Join(Environment.NewLine, current.Errors);
                return false;
            }

            followOnTarget = ResolveFollowOnTarget();
            string targetLabel = followOnTarget?.Name ?? SelectedTask.Name;
            session.CommitGeneratedPreview(SelectedTask.Name, SelectedTask.Task, followOnTarget?.Id);
            CompletedSectionLabels.Add($"{SelectedTask.Name} · {targetLabel} · {current.Entries.Count} entr{(current.Entries.Count == 1 ? "y" : "ies")}");
            currentSectionCommitted = true;
            ShowFollowOn = true;
            preview = session.GeneratedPreview;
            PreviewText = preview?.FormattedJson ?? current.FormattedJson;
            Status = $"{SelectedTask.Name} was added. Choose another section for {targetLabel}, or finish with one combined JSON.";
            NotifyBuildSessionChanged();
            return true;
        }
        catch (Exception ex) when (ex is InvalidOperationException or ArgumentException or FormatException)
        {
            Status = ex.Message;
            return false;
        }
    }

    private CharacterRecord? ResolveFollowOnTarget()
    {
        if (IsClone)
        {
            return catalogService.CreateManual(Required(NewCharacterId, "New character ID"), DisplayName);
        }
        if (IsGraph)
        {
            return Graph.SelectedTerminalNode?.Character;
        }
        if (IsFusion || IsTransformation)
        {
            return ResultCharacter;
        }
        return PrimaryCharacter;
    }

    private void ChooseChainFollowOn(object? parameter)
    {
        CharacterRecord? terminal = Graph.SelectedTerminalNode?.Character;
        if (terminal == null)
        {
            Status = "Choose an ending character before adding follow-up customization.";
            return;
        }
        if (!currentSectionCommitted && !TryCompleteCurrentSection())
        {
            return;
        }
        followOnTarget = terminal;
        ChooseFollowOn(parameter);
    }

    private void ChooseFollowOn(object? parameter)
    {
        QuickBuildTask? task = parameter switch
        {
            QuickBuildTaskChoice choice => choice.Task,
            QuickBuildTask value => value,
            string text when Enum.TryParse(text, ignoreCase: true, out QuickBuildTask parsed) => parsed,
            _ => null
        };
        if (!task.HasValue)
        {
            return;
        }

        CharacterRecord? target = followOnTarget;
        SelectedTask = TaskChoices.Single(item => item.Task == task.Value);
        if (target != null)
        {
            PrimaryCharacter = target;
        }
        IsTaskLauncherVisible = false;
        ShowFollowOn = false;
        Status = $"Continuing the same JSON with {SelectedTask.Name} for {target?.Name ?? "the selected character"}.";
    }

    private void FinishBuild()
    {
        ShowFollowOn = false;
        preview = session.GeneratedPreview;
        PreviewText = preview?.FormattedJson ?? PreviewText;
        Status = preview == null
            ? "Add at least one valid section before export."
            : $"Combined build ready: {CompletedSectionLabels.Count} section{(CompletedSectionLabels.Count == 1 ? string.Empty : "s")} and {preview.Entries.Count} JSON entries.";
        NotifyBuildSessionChanged();
    }

    private void UndoLastSection()
    {
        if (!session.RemoveLastCompletedSection())
        {
            return;
        }

        if (CompletedSectionLabels.Count > 0)
        {
            CompletedSectionLabels.RemoveAt(CompletedSectionLabels.Count - 1);
        }
        preview = session.GeneratedPreview;
        PreviewText = preview?.FormattedJson ?? "No completed sections remain.";
        currentSectionCommitted = false;
        ShowFollowOn = false;
        Status = "Removed the last completed section. No file was changed.";
        NotifyBuildSessionChanged();
    }

    private void StartNewBuild()
    {
        Graph.NewGraphCommand.Execute(null);
        session.ClearCompletedSections();
        session.DetachSource();
        CompletedSectionLabels.Clear();
        loadedJsonDocument = null;
        loadedJsonPath = null;
        loadedJsonDetection = null;
        importedCloneSourceEntries = null;
        preserveImportedCloneAssetPaths = false;
        preview = null;
        PreviewText = "Choose a workflow to begin a new combined JSON.";
        currentSectionCommitted = false;
        followOnTarget = null;
        ShowFollowOn = false;
        ExportKind = QuickBuildExportKind.UnverumPackage;
        ExportPackageName = "SparkForgeQuickBuild";
        ExportJsonName = "SparkForgeQuickBuild.json";
        UpdateExportDestination();
        SetGuidedStep(1);
        IsTaskLauncherVisible = true;
        Status = "New Quick Build session ready.";
        NotifyLoadedJsonChanged();
        OnPropertyChanged(nameof(CloneAssetDefaultsSummary));
        OnPropertyChanged(nameof(RequiresManualCloneAssetPaths));
        NotifyBuildSessionChanged();
    }

    private void SetGuidedStep(int value)
    {
        guidedStep = Math.Clamp(value, 1, 4);
        NotifyGuidedState();
    }

    private string GuidedStepName()
    {
        if (IsFusion)
        {
            return guidedStep switch
            {
                1 => "Choose participants",
                2 => "Choose fusion result",
                3 => "Set fusion options",
                _ => "Continue or export"
            };
        }
        if (IsClone)
        {
            return guidedStep switch
            {
                1 => "Choose base character",
                2 => "Name the clone",
                3 => "Set clone options",
                _ => "Continue or export"
            };
        }
        return "Configure section";
    }

    private void NotifyGuidedState()
    {
        foreach (string property in new[]
                 {
                     "IsGuidedWorkflow", "GuidedStep", "IsGuidedStep1", "IsGuidedStep2", "IsGuidedStep3", "IsGuidedStep4",
                     "ShowBuildFinishArea", "ShowAddSectionButton", "GuidedProgressLabel", "GuidedNextLabel"
                 })
        {
            OnPropertyChanged(property);
        }
        ((RelayCommand)GuidedBackCommand).NotifyCanExecuteChanged();
        ((RelayCommand)CompleteSectionCommand).NotifyCanExecuteChanged();
    }

    private void NotifyBuildSessionChanged()
    {
        OnPropertyChanged("BuildSessionSummary");
        OnPropertyChanged("FollowOnTargetName");
        OnPropertyChanged("ShowAddSectionButton");
        ((RelayCommand)CompleteSectionCommand).NotifyCanExecuteChanged();
        ((RelayCommand)UndoLastSectionCommand).NotifyCanExecuteChanged();
        NotifyExportCommands();
    }

    private void PickCharacter(object? parameter)
    {
        if ((object)catalog == null)
        {
            Status = "The character catalog is still loading.";
            return;
        }
        string text = parameter?.ToString() ?? "Primary";
        CharacterRecord? current = text switch
        {
            "Secondary" => SecondaryCharacter,
            "Result" => ResultCharacter,
            "AuraFx" => FindCharacter(AuraFx),
            "KaiokenAura" => FindCharacter(KaiokenAura),
            "IntroAnimation" => IntroAnimationDonor,
            "CharacterSelectAnimation" => CharacterSelectAnimationDonor,
            "Skill1Donor" => Skill1Donor,
            "Skill2Donor" => Skill2Donor,
            "Blast1Donor" => Blast1Donor,
            "Blast2Donor" => Blast2Donor,
            "UltimateDonor" => UltimateDonor,
            "PersonalizeSupport1" => PersonalizeSupport1Character,
            "PersonalizeSupport2" => PersonalizeSupport2Character,
            _ => PrimaryCharacter
        };
        CharacterRecord characterRecord2 = picker.Pick(
            catalog,
            project.Settings,
            recentCharacters,
            current,
            UpdateHiddenCharacterPreference);
        if ((object)characterRecord2 != null)
        {
            AddRecent(characterRecord2);
            switch (text)
            {
                case "Secondary":
                    SecondaryCharacter = characterRecord2;
                    break;
                case "Result":
                    ResultCharacter = characterRecord2;
                    break;
                case "IntroAnimation":
                    IntroAnimationDonor = characterRecord2;
                    break;
                case "CharacterSelectAnimation":
                    CharacterSelectAnimationDonor = characterRecord2;
                    break;
                case "Skill1Donor":
                    Skill1Donor = characterRecord2;
                    break;
                case "Skill2Donor":
                    Skill2Donor = characterRecord2;
                    break;
                case "Blast1Donor":
                    Blast1Donor = characterRecord2;
                    break;
                case "Blast2Donor":
                    Blast2Donor = characterRecord2;
                    break;
                case "UltimateDonor":
                    UltimateDonor = characterRecord2;
                    break;
                case "PersonalizeSupport1":
                    PersonalizeSupport1Character = characterRecord2;
                    break;
                case "PersonalizeSupport2":
                    PersonalizeSupport2Character = characterRecord2;
                    break;
                case "AuraFx":
                    AuraFx = characterRecord2.Id;
                    break;
                case "KaiokenAura":
                    KaiokenAura = characterRecord2.Id;
                    break;
                default:
                    if (IsClone
                        && !characterRecord2.Id.Equals(
                            PrimaryCharacter?.Id,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        preserveImportedCloneAssetPaths = false;
                        OnPropertyChanged(nameof(CloneAssetDefaultsSummary));
                        OnPropertyChanged(nameof(RequiresManualCloneAssetPaths));
                    }
                    PrimaryCharacter = characterRecord2;
                    break;
            }
        }
    }

    private void ChooseCloneFieldDonor(object? parameter)
    {
        if (parameter is not CloneCustomizationFieldViewModel field || !field.IsCharacterId)
        {
            return;
        }
        if (catalog == null)
        {
            Status = "The character catalog is still loading.";
            return;
        }
        CharacterRecord? current = FindCharacter(field.Value);
        CharacterRecord? selected = picker.Pick(
            catalog,
            project.Settings,
            recentCharacters,
            current,
            UpdateHiddenCharacterPreference);
        if (selected == null)
        {
            return;
        }
        AddRecent(selected);
        field.UseCharacter(selected.Id);
        Status = $"{field.Label} will use {selected.Name} ({selected.Id}).";
    }

    private void InitializeCloneCustomizationFields()
    {
        ActionSchema schema = ZeroSparkActionSchemas.FindByJsonName("CustomizeCharacter")
            ?? throw new InvalidOperationException("The CustomizeCharacter schema is unavailable.");
        HashSet<string> moveFields = new(StringComparer.Ordinal)
        {
            "Blast1", "GetBlast2ForBlast1", "GetUltimateForBlast1",
            "Blast2", "GetBlast1ForBlast2", "GetUltimateForBlast2",
            "Skill1", "GetSkill2ForSkill1", "Skill2", "GetSkill1ForSkill2", "Ultimate"
        };
        HashSet<string> animationFields = new(StringComparer.Ordinal)
        {
            "IntroAnimation", "IdleMovement", "ChargeAnimation", "Throw", "WinAnimation",
            "SquareCombo", "KiBlastAnimation", "HoldSquareAttack", "FollowUpAttack", "CameraData"
        };
        foreach (ActionFieldSchema fieldSchema in schema.Fields.Where(field => field.JsonName != "TargetCharacterID"))
        {
            string category = moveFields.Contains(fieldSchema.JsonName)
                ? "Moves"
                : animationFields.Contains(fieldSchema.JsonName) ? "Animations and behavior" : "Aura, stats, and flags";
            CloneCustomizationFieldViewModel field = new(fieldSchema, category);
            field.PropertyChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(CloneSelectedFieldCount));
                OnPropertyChanged(nameof(CloneModeSummary));
                MarkDraftChanged();
            };
            if (fieldSchema.JsonName == "IntroAnimation")
            {
                cloneIntroAnimationField = field;
            }
            else if (category == "Moves")
            {
                CloneMoveFields.Add(field);
            }
            else if (category == "Animations and behavior")
            {
                CloneAnimationFields.Add(field);
            }
            else
            {
                CloneAuraDataFields.Add(field);
            }
        }
        LinkCloneInlineOption(CloneMoveFields, "Blast1", "GetBlast2ForBlast1");
        LinkCloneInlineOption(CloneMoveFields, "Blast1", "GetUltimateForBlast1");
        LinkCloneInlineOption(CloneMoveFields, "Blast2", "GetBlast1ForBlast2");
        LinkCloneInlineOption(CloneMoveFields, "Blast2", "GetUltimateForBlast2");
        LinkCloneInlineOption(CloneMoveFields, "Skill1", "GetSkill2ForSkill1");
        LinkCloneInlineOption(CloneMoveFields, "Skill2", "GetSkill1ForSkill2");
        LinkCloneInlineOption(CloneAuraDataFields, "KaiokenAura", "GetBaseAuraForKaiokenAura");
    }

    private IEnumerable<CloneCustomizationFieldViewModel> AllCloneCustomizationFields()
    {
        IEnumerable<CloneCustomizationFieldViewModel> visibleFields = CloneAnimationFields
            .Concat(CloneMoveFields)
            .Concat(CloneAuraDataFields);
        if (cloneIntroAnimationField != null)
        {
            visibleFields = new[] { cloneIntroAnimationField }.Concat(visibleFields);
        }
        return visibleFields.SelectMany(field => new[] { field }.Concat(field.InlineOptions));
    }

    private static void LinkCloneInlineOption(
        ObservableCollection<CloneCustomizationFieldViewModel> fields,
        string parentJsonName,
        string optionJsonName)
    {
        CloneCustomizationFieldViewModel? parent = fields.FirstOrDefault(field => field.JsonName == parentJsonName);
        CloneCustomizationFieldViewModel? option = fields.FirstOrDefault(field => field.JsonName == optionJsonName);
        if (parent == null || option == null)
        {
            return;
        }
        fields.Remove(option);
        parent.AddInlineOption(option);
    }

    private void UpdateCardRoles(QuickBuildTask task)
    {
        CharacterSelectionCardViewModel primaryCard = PrimaryCard;
        primaryCard.Role = task switch
        {
            QuickBuildTask.CompleteClone => "Base character",
            QuickBuildTask.RenameIdentity => "Character to rename",
            QuickBuildTask.CustomizeCharacter => "Character to customize",
            QuickBuildTask.AuraVisuals => "Character receiving the aura",
            QuickBuildTask.Transformation => "Source character",
            QuickBuildTask.Fusion => "Participant 1",
            QuickBuildTask.AdditionalBlast => "Receiving character",
            QuickBuildTask.PersonalizeAttack => "Character to personalize",
            QuickBuildTask.CostumeUi => "Character receiving costume / UI data",
            QuickBuildTask.Audio => "Character receiving audio data",
            _ => "Target character",
        };
        primaryCard = SecondaryCard;
        primaryCard.Role = task switch
        {
            QuickBuildTask.Transformation => "Optional support / absorption victim",
            QuickBuildTask.Fusion => "Participant 2",
            QuickBuildTask.AdditionalBlast => "Attack donor",
            _ => "Optional secondary character",
        };
        primaryCard = ResultCard;
        primaryCard.Role = task switch
        {
            QuickBuildTask.Transformation => "Result character",
            QuickBuildTask.Fusion => "Fusion result",
            _ => "Optional result character",
        };
    }

    private CharacterRecord? PickGraphCharacter()
    {
        if ((object)catalog == null)
        {
            return null;
        }
        CharacterRecord characterRecord = picker.Pick(
            catalog,
            project.Settings,
            recentCharacters,
            hiddenPreferenceChanged: UpdateHiddenCharacterPreference);
        if ((object)characterRecord != null)
        {
            AddRecent(characterRecord);
        }
        return characterRecord;
    }

    private void AddRecent(CharacterRecord character)
    {
        CharacterRecord characterRecord = recentCharacters.FirstOrDefault((CharacterRecord item) => item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase));
        if ((object)characterRecord != null)
        {
            recentCharacters.Remove(characterRecord);
        }
        recentCharacters.Insert(0, character);
        while (recentCharacters.Count > 12)
        {
            recentCharacters.RemoveAt(recentCharacters.Count - 1);
        }
    }

    private void Preview()
    {
        try
        {
            BuilderPreview current = BuildPreview();
            session.SetGeneratedPreview(current);
            preview = session.GeneratedPreview ?? current;
            PreviewText = preview.FormattedJson;
            Status = (preview.IsValid ? $"Preview generated {preview.Entries.Count} sparse entr{((preview.Entries.Count == 1) ? "y" : "ies")}. Export is ready." : string.Join(Environment.NewLine, preview.Errors));
            NotifyExportCommands();
        }
        catch (Exception ex) when (((ex is InvalidOperationException || ex is ArgumentException || ex is FormatException) ? 1 : 0) != 0)
        {
            preview = null;
            Status = ex.Message;
            NotifyExportCommands();
        }
    }

    private BuilderPreview BuildPreview()
    {
        if ((IsTransformation || IsFusion) && HasUnsupportedSlot && (!IsAdvanced || !ConfirmExperimentalSlot))
        {
            throw new InvalidOperationException($"SlotNumber {Slot} is invalid or unsupported. Choose 0–3, or use Advanced mode and explicitly confirm the experimental value.");
        }
        CharacterRecord characterRecord = RequiredCharacter(PrimaryCharacter, "target/source character");
        if (selectedTask.Task == QuickBuildTask.CompleteClone
            && RequiresManualCloneAssetPaths)
        {
            ValidateManualCloneAssetPaths();
        }
        bool useOfficialCloneAssetDefaults =
            !preserveImportedCloneAssetPaths
            && UsesOfficialCloneAssetDefaults(characterRecord);
        string text = Required(GroupName, "Group name");
        string text2 = (string.IsNullOrWhiteSpace(EntryName) ? selectedTask.Name : EntryName);
        return selectedTask.Task switch
        {
            QuickBuildTask.CompleteClone => builders.BuildCompleteClone(new CompleteCloneRequest(
                text,
                Required(NewCharacterId, "New character ID"),
                characterRecord.Id,
                DisplayName,
                FormName,
                Dp,
                CloneCostumes,
                CloneItems,
                useOfficialCloneAssetDefaults ? null : IconPath,
                useOfficialCloneAssetDefaults ? null : CostumePath,
                useOfficialCloneAssetDefaults ? null : CloneFaceChip1P,
                useOfficialCloneAssetDefaults ? null : CloneFaceChip2P,
                useOfficialCloneAssetDefaults ? null : CloneTransformationIcon,
                useOfficialCloneAssetDefaults ? null : AudioEnglish,
                useOfficialCloneAssetDefaults ? null : AudioJapanese,
                useOfficialCloneAssetDefaults ? null : AudioSfx,
                CloneWholeCharacter,
                AllCloneCustomizationFields()
                    .Where(field => field.IsIncluded)
                    .ToDictionary(field => field.JsonName, field => field.ToJsonNode(), StringComparer.Ordinal),
                UseOfficialAssetDefaults: useOfficialCloneAssetDefaults,
                FaceChipCharacterSelect1P: useOfficialCloneAssetDefaults
                    ? null
                    : CloneFaceChipCharacterSelect1P,
                FaceChipCharacterSelect2P: useOfficialCloneAssetDefaults
                    ? null
                    : CloneFaceChipCharacterSelect2P,
                CharacterSelectAnimation: CharacterSelectAnimationDonor?.Id,
                SourceEntries: importedCloneSourceEntries)),
            QuickBuildTask.RenameIdentity => Build("CreateCharacter", text, "CreateCharacter(" + text2 + ")", new Dictionary<string, JsonNode>
            {
                ["NewCharacterID"] = characterRecord.Id,
                ["BaseCharacterID"] = characterRecord.Id,
                ["Name"] = Required(DisplayName, "New display name"),
                ["FormName"] = FormName
            }),
            QuickBuildTask.CustomizeCharacter => BuildCharacterAnimationCustomization(characterRecord, text2),
            QuickBuildTask.AuraVisuals => Build("CustomizeCharacter", text, "CustomizeCharacter(" + text2 + ")", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = characterRecord.Id,
                ["AuraFX"] = AuraFx,
                ["KaiokenAura"] = KaiokenAura,
                ["GetBaseAuraForKaiokenAura"] = GetBaseAuraForKaiokenAura,
                ["BattleAlwaysAuraKey"] = BattleAuraKey,
                ["AlwaysAuraKey"] = AlwaysAuraKey
            }),
            QuickBuildTask.Transformation => BuildTransformation(characterRecord, RequiredCharacter(ResultCharacter, "result character"), text2),
            QuickBuildTask.TransformationChain => BuildGraphPreview(),
            QuickBuildTask.Fusion => BuildFusion(characterRecord, RequiredCharacter(SecondaryCharacter, "second participant"), RequiredCharacter(ResultCharacter, "fusion result")),
            QuickBuildTask.AdditionalBlast => Build("SetAdditionalBlast", text, "SetAdditionalBlast(" + text2 + ")", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = characterRecord.Id,
                ["AbilityToSwap"] = AbilityChoice,
                ["SourceCharacterID"] = RequiredCharacter(SecondaryCharacter, "source character").Id,
                ["UseModifiedBulletVisual"] = UseModifiedBullet,
                ["NotToBeAddedAsCapsule"] = NoCapsule,
                ["BuffFormTriggerKey"] = BuffTrigger
            }),
            QuickBuildTask.PersonalizeAttack => BuildPersonalizeAttacks(characterRecord, text2),
            QuickBuildTask.CostumeUi => builders.BuildMany(new global::_003C_003Ez__ReadOnlyArray<ActionBuildRequest>(new ActionBuildRequest[2]
            {
                Request("SetCostume", text, "SetCostume(" + text2 + ")", new Dictionary<string, JsonNode>
                {
                    ["TargetCharacterID"] = characterRecord.Id,
                    ["AddAsNewItem"] = true,
                    ["AddInEmptySlot"] = true,
                    ["IconPath"] = IconPath,
                    ["BPCHRPath"] = CostumePath,
                    ["UnlockType"] = "Default"
                }),
                Request("SetUIData", text, "SetUIData(" + text2 + ")", new Dictionary<string, JsonNode>
                {
                    ["TargetCharacterID"] = characterRecord.Id,
                    ["FaceChip1P"] = IconPath,
                    ["FaceChipCharacterSelect1P"] = IconPath
                })
            })),
            QuickBuildTask.Audio => Build("SetAudioFiles", text, "SetAudioFiles(" + text2 + ")", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = characterRecord.Id,
                ["English"] = AudioEnglish,
                ["Japanese"] = AudioJapanese,
                ["SFX"] = AudioSfx
            }),
            QuickBuildTask.AdvancedAction => AdvancedPreviewProvider?.Invoke() ?? Build("CustomizeCharacter", text, "CustomizeCharacter(" + text2 + ")", new Dictionary<string, JsonNode> { ["TargetCharacterID"] = characterRecord.Id }),
            _ => throw new ArgumentOutOfRangeException(),
        };
    }

    private BuilderPreview BuildCharacterAnimationCustomization(CharacterRecord target, string entry)
    {
        string text = Required(GroupName, "Group name");
        List<ActionBuildRequest> list = new List<ActionBuildRequest>();
        Dictionary<string, JsonNode?> customizeFields = new Dictionary<string, JsonNode?>
        {
            ["TargetCharacterID"] = target.Id
        };
        AddDonorField(customizeFields, "IntroAnimation", IntroAnimationDonor);
        AddDonorField(customizeFields, "Skill1", Skill1Donor);
        AddDonorField(customizeFields, "Skill2", Skill2Donor);
        AddDonorField(customizeFields, "Blast1", Blast1Donor);
        AddDonorField(customizeFields, "Blast2", Blast2Donor);
        AddDonorField(customizeFields, "Ultimate", UltimateDonor);
        AddMoveSubstitution(customizeFields, "GetSkill2ForSkill1", GetSkill2ForSkill1, Skill1Donor, "Choose a Skill 1 donor before selecting “use donor Skill 2 in Skill 1”.");
        AddMoveSubstitution(customizeFields, "GetSkill1ForSkill2", GetSkill1ForSkill2, Skill2Donor, "Choose a Skill 2 donor before selecting “use donor Skill 1 in Skill 2”.");
        AddMoveSubstitution(customizeFields, "GetBlast2ForBlast1", GetBlast2ForBlast1, Blast1Donor, "Choose a Blast 1 donor before selecting “use donor Blast 2 in Blast 1”.");
        AddMoveSubstitution(customizeFields, "GetUltimateForBlast1", GetUltimateForBlast1, Blast1Donor, "Choose a Blast 1 donor before selecting “use donor Ultimate in Blast 1”.");
        AddMoveSubstitution(customizeFields, "GetBlast1ForBlast2", GetBlast1ForBlast2, Blast2Donor, "Choose a Blast 2 donor before selecting “use donor Blast 1 in Blast 2”.");
        AddMoveSubstitution(customizeFields, "GetUltimateForBlast2", GetUltimateForBlast2, Blast2Donor, "Choose a Blast 2 donor before selecting “use donor Ultimate in Blast 2”.");
        if (customizeFields.Count > 1)
        {
            list.Add(Request("CustomizeCharacter", text, "CustomizeCharacter(" + entry + ")", customizeFields));
        }
        if ((object)CharacterSelectAnimationDonor != null)
        {
            list.Add(Request("SetUIData", text, "SetUIData(" + entry + "_CharacterSelectAnimation)", new Dictionary<string, JsonNode>
            {
                ["TargetCharacterID"] = target.Id,
                ["CharacterSelectAnimation"] = CharacterSelectAnimationDonor.Id
            }));
        }
        if (list.Count == 0)
        {
            throw new InvalidOperationException("Choose at least one animation or move donor before previewing.");
        }
        return builders.BuildMany(list);
    }

    private static void AddDonorField(Dictionary<string, JsonNode?> fields, string name, CharacterRecord? donor)
    {
        if (donor != null)
        {
            fields[name] = donor.Id;
        }
    }

    private void UpdateHiddenCharacterPreference(bool showHidden)
    {
        if (project.Settings.ShowHiddenCharacters == showHidden)
        {
            return;
        }
        project.UpdateSettings(project.Settings with
        {
            ShowHiddenCharacters = showHidden
        });
        Status = showHidden
            ? "CSS hidden characters are visible. This preference will be remembered."
            : "CSS hidden characters are filtered out; normal CSS mod characters remain visible. This preference will be remembered.";
    }

    private static void AddMoveSubstitution(Dictionary<string, JsonNode?> fields, string name, bool enabled, CharacterRecord? donor, string missingDonorMessage)
    {
        if (!enabled)
        {
            return;
        }
        if (donor == null)
        {
            throw new InvalidOperationException(missingDonorMessage);
        }
        fields[name] = true;
    }

    private BuilderPreview BuildPersonalizeAttacks(CharacterRecord target, string entry)
    {
        string text = Required(GroupName, "Group name");
        List<ActionBuildRequest> list = new List<ActionBuildRequest> { Request("PersonalizeAttack", text, "PersonalizeAttack(" + entry + "_Move1)", PersonalizeFields(target.Id, PersonalizeAbility, Required(AbilityName, "Move 1 display name"), PersonalizeAbilityCost)) };
        if (IncludeSecondPersonalizeMove)
        {
            list.Add(Request("PersonalizeAttack", text, "PersonalizeAttack(" + entry + "_Move2)", PersonalizeFields(target.Id, SecondPersonalizeAbility, Required(SecondAbilityName, "Move 2 display name"), SecondPersonalizeAbilityCost)));
        }
        return builders.BuildMany(list);
    }

    private Dictionary<string, JsonNode?> PersonalizeFields(string targetId, string ability, string name, int cost)
    {
        Dictionary<string, JsonNode> dictionary = new Dictionary<string, JsonNode>
        {
            ["TargetCharacterID"] = targetId,
            ["AbilityToPersonalize"] = ability,
            ["AbilityName"] = name,
            ["AbilityCost"] = cost
        };
        if ((object)PersonalizeSupport1Character != null)
        {
            dictionary["SupportCharacter1"] = PersonalizeSupport1Character.Id;
            dictionary["SupportCharacter1CostumeNumb"] = SupportCharacter1CostumeNumber;
        }
        if ((object)PersonalizeSupport2Character != null)
        {
            dictionary["SupportCharacter2"] = PersonalizeSupport2Character.Id;
            dictionary["SupportCharacter2CostumeNumb"] = SupportCharacter2CostumeNumber;
        }
        return dictionary;
    }

    private BuilderPreview BuildTransformation(CharacterRecord source, CharacterRecord result, string entry)
    {
        if (SelectedDonorRequiresSupport && (object)SecondaryCharacter == null)
        {
            throw new InvalidOperationException("This experimental absorption donor requires an explicit victim/support character before preview or export.");
        }
        string text = Required(GroupName, "Group name");
        ActionBuildRequest actionBuildRequest = Request("SetTransformation", text, "SetTransformation(" + entry + ")", TransformationFields(source.Id, result.Id, SecondaryCharacter?.Id, SelectedDonor, AnimationSelection, EffectiveSlot()));
        if (!IncludeRevert)
        {
            return builders.Build(actionBuildRequest);
        }
        DonorPreset donorPreset = TransformationDonors.FirstOrDefault((DonorPreset item) => item.Type.Equals("revert", StringComparison.OrdinalIgnoreCase));
        ActionBuildRequest actionBuildRequest2 = Request("SetTransformation", text, "SetTransformation(" + entry + "_RevertToBase)", TransformationFields(result.Id, source.Id, null, donorPreset, donorPreset?.AnimationSelection ?? 3, EffectiveSlot(), 0));
        return builders.BuildMany(new global::_003C_003Ez__ReadOnlyArray<ActionBuildRequest>(new ActionBuildRequest[2] { actionBuildRequest, actionBuildRequest2 }));
    }

    private Dictionary<string, JsonNode?> TransformationFields(string sourceId, string resultId, string? supportId, DonorPreset? donor, int animation, int effectiveSlot, int? blastStockCost = null)
    {
        return new Dictionary<string, JsonNode>
        {
            ["TargetCharacterID"] = sourceId,
            ["AddTransformationInsteadOfReplace"] = AddInsteadOfReplace,
            ["SlotNumber"] = effectiveSlot,
            ["Panel"] = Panel,
            ["SelectAnimationToCopy"] = animation,
            ["CopyPart1TransformationAnimationFrom"] = ((IsAdvanced && !string.IsNullOrWhiteSpace(RawDonorPart1)) ? RawDonorPart1 : donor?.Part1CharacterId),
            ["CopyPart2TransformationAnimationFrom"] = ((IsAdvanced && !string.IsNullOrWhiteSpace(RawDonorPart2)) ? RawDonorPart2 : donor?.Part2CharacterId),
            ["AnimationSlotToOverwrite"] = OverwriteSlot,
            ["SupportCharacter"] = supportId,
            ["ResultingCharacter"] = resultId,
            ["ConsumeBlastStock"] = blastStockCost ?? BlastCost,
            ["HPRecovery"] = HpRecovery,
            ["KeepCostumeFlg"] = KeepCostume
        };
    }

    private BuilderPreview BuildFusion(CharacterRecord first, CharacterRecord second, CharacterRecord result)
    {
        FusionBuildRequest fusionBuildRequest = new FusionBuildRequest(Required(GroupName, "Group name"), first.Id, second.Id, result.Id, (IsAdvanced && !string.IsNullOrWhiteSpace(RawDonorPart1)) ? RawDonorPart1 : SelectedDonor?.Part1CharacterId, (IsAdvanced && !string.IsNullOrWhiteSpace(RawDonorPart2)) ? RawDonorPart2 : SelectedDonor?.Part2CharacterId, EffectiveSlot(), Panel, AnimationSelection, OverwriteSlot, BlastCost, HpRecovery);
        if (ReciprocalFusion)
        {
            return builders.BuildFusion(fusionBuildRequest);
        }
        return Build("SetTransformation", fusionBuildRequest.GroupName, "SetTransformation(Character1ToFusion)", new Dictionary<string, JsonNode>
        {
            ["TargetCharacterID"] = first.Id,
            ["SupportCharacter"] = second.Id,
            ["ResultingCharacter"] = result.Id,
            ["SlotNumber"] = fusionBuildRequest.SlotNumber,
            ["Panel"] = fusionBuildRequest.Panel,
            ["SelectAnimationToCopy"] = fusionBuildRequest.AnimationSelection,
            ["CopyPart1TransformationAnimationFrom"] = fusionBuildRequest.Donor1Id,
            ["CopyPart2TransformationAnimationFrom"] = fusionBuildRequest.Donor2Id,
            ["AnimationSlotToOverwrite"] = fusionBuildRequest.AnimationSlotToOverwrite,
            ["ConsumeBlastStock"] = fusionBuildRequest.ConsumeBlastStock,
            ["HPRecovery"] = fusionBuildRequest.HpRecovery,
            ["KeepCostumeFlg"] = KeepCostume
        });
    }

    private BuilderPreview BuildGraphPreview()
    {
        TransformationGraphEdge transformationGraphEdge = Graph.Edges.FirstOrDefault((TransformationGraphEdge edge) => !edge.IsRemoved && string.IsNullOrWhiteSpace(edge.SupportCharacterId) && TransformationDonors.Any((DonorPreset donor) => donor.Type.Equals("absorption", StringComparison.OrdinalIgnoreCase) && string.Equals(donor.Part1CharacterId, edge.DonorPart1, StringComparison.OrdinalIgnoreCase) && string.Equals(donor.Part2CharacterId, edge.DonorPart2, StringComparison.OrdinalIgnoreCase)));
        if (transformationGraphEdge != null)
        {
            throw new InvalidOperationException(transformationGraphEdge.EntryName + " uses an experimental absorption donor and requires an explicit victim/support character.");
        }
        TransformationGraphPreview transformationGraphPreview = Graph.Generate();
        session.AttachSource(transformationGraphPreview.Document, Graph.Graph.SourcePath, Graph.Graph.OriginalSourceJson);
        return transformationGraphPreview.BuilderPreview;
    }

    private BuilderPreview Build(string action, string group, string entry, Dictionary<string, JsonNode?> fields)
    {
        return builders.Build(Request(action, group, entry, fields));
    }

    private static ActionBuildRequest Request(string action, string group, string entry, Dictionary<string, JsonNode?> fields)
    {
        return new ActionBuildRequest(action, group, entry, fields);
    }

    private static bool UsesOfficialCloneAssetDefaults(CharacterRecord? character)
    {
        return character?.RosterKind is CharacterRosterKind.Vanilla or CharacterRosterKind.Dlc;
    }

    private void ValidateManualCloneAssetPaths()
    {
        (string Label, string Value)[] requiredPaths =
        {
            ("costume item icon", IconPath),
            ("BPCHR model", CostumePath),
            ("1P face chip", CloneFaceChip1P),
            ("1P character-select portrait", CloneFaceChipCharacterSelect1P),
            ("2P face chip", CloneFaceChip2P),
            ("2P character-select portrait", CloneFaceChipCharacterSelect2P),
            ("transformation icon", CloneTransformationIcon),
            ("English audio", AudioEnglish),
            ("Japanese audio", AudioJapanese),
            ("sound-effects audio", AudioSfx)
        };
        string[] missing = requiredPaths
            .Where(item => string.IsNullOrWhiteSpace(item.Value))
            .Select(item => item.Label)
            .ToArray();
        if (missing.Length > 0)
        {
            throw new InvalidOperationException(
                "A mod-character clone needs manual asset paths. Missing: "
                + string.Join(", ", missing)
                + ".");
        }
    }

    private int EffectiveSlot()
    {
        return Slot;
    }

    private void AddTransformationRevert()
    {
        if (!IsTransformation || (object)PrimaryCharacter == null || (object)ResultCharacter == null)
        {
            Status = "Choose a transformation source and result before adding an optional revert.";
            return;
        }
        IncludeRevert = true;
        MarkDraftChanged();
        Status = "A revert-to-base entry will be included in the next preview with ConsumeBlastStock fixed at 0.";
    }

    private void ClearPersonalizeSupport(object? parameter)
    {
        if (string.Equals(parameter?.ToString(), "2", StringComparison.Ordinal))
        {
            PersonalizeSupport2Character = null;
        }
        else
        {
            PersonalizeSupport1Character = null;
        }
    }

    private async Task PreviewExportAsync()
    {
        try
        {
            IsExporting = true;
            if (EnsureCurrentPreview())
            {
                QuickBuildExportPreview quickBuildExportPreview = await exports.PreviewAsync(session, ExportRequest(confirmLive: false)).ConfigureAwait(continueOnCapturedContext: true);
                PreviewText = quickBuildExportPreview.FormattedJson;
                Status = (quickBuildExportPreview.IsValid ? string.Join(Environment.NewLine, quickBuildExportPreview.Operations) : string.Join(Environment.NewLine, quickBuildExportPreview.Errors));
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException) ? 1 : 0) != 0)
        {
            Status = ex.Message;
        }
        finally
        {
            IsExporting = false;
            NotifyExportCommands();
        }
    }

    private async Task ExportAsync()
    {
        _ = 2;
        try
        {
            IsExporting = true;
            if (!EnsureCurrentPreview())
            {
                return;
            }
            QuickBuildExportRequest request = ExportRequest(confirmLive: false);
            QuickBuildExportPreview quickBuildExportPreview = await exports.PreviewAsync(session, request).ConfigureAwait(continueOnCapturedContext: true);
            bool overwriteApproved = false;
            if (File.Exists(quickBuildExportPreview.JsonDestinationPath))
            {
                overwriteApproved = dialogs.ConfirmOverwrite(quickBuildExportPreview.JsonDestinationPath);
                if (!overwriteApproved)
                {
                    Status = "Export was cancelled. No files were changed.";
                    return;
                }
                request = request with
                {
                    ConfirmOverwriteExisting = true
                };
                quickBuildExportPreview = await exports.PreviewAsync(session, request).ConfigureAwait(continueOnCapturedContext: true);
            }
            if (!quickBuildExportPreview.IsValid)
            {
                Status = string.Join(Environment.NewLine, quickBuildExportPreview.Errors);
                return;
            }
            bool flag = IsInside(project.Settings.GameRoot, quickBuildExportPreview.JsonDestinationPath) && dialogs.ConfirmLiveGameWrite(quickBuildExportPreview.JsonDestinationPath);
            if (IsInside(project.Settings.GameRoot, quickBuildExportPreview.JsonDestinationPath) && !flag)
            {
                Status = "Live destination export was cancelled. No files were changed.";
                return;
            }
            if (flag)
            {
                request = request with
                {
                    ConfirmLiveWrite = true
                };
                quickBuildExportPreview = await exports.PreviewAsync(session, request).ConfigureAwait(continueOnCapturedContext: true);
            }
            QuickBuildExportResult quickBuildExportResult = await exports.ExportAsync(session, quickBuildExportPreview).ConfigureAwait(continueOnCapturedContext: true);
            string text = ((quickBuildExportResult.BackupPath == null) ? string.Empty : (" Safety backup: " + quickBuildExportResult.BackupPath + ". Its filename does not end in .json and it is not registered as a playable pack."));
            Status = quickBuildExportResult.Message + text;
            if (quickBuildExportResult.Success && quickBuildExportResult.JsonPath != null)
            {
                string text2 = "Verified JSON:\n" + quickBuildExportResult.JsonPath;
                if (quickBuildExportResult.BackupPath != null)
                {
                    text2 = text2 + "\n\nSafety backup (not an active .json file):\n" + quickBuildExportResult.BackupPath;
                }
                dialogs.ShowInformation("Quick Build exported", text2);
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException || ex is InvalidOperationException) ? 1 : 0) != 0)
        {
            Status = ex.Message;
        }
        finally
        {
            IsExporting = false;
            NotifyExportCommands();
        }
    }

    private QuickBuildExportRequest ExportRequest(bool confirmLive)
    {
        string jsonName = Required(ExportJsonName, "JSON filename");
        string packageName = ExportKind == QuickBuildExportKind.UnverumPackage
            ? Required(ExportPackageName, "Package name")
            : (string.IsNullOrWhiteSpace(ExportPackageName)
                ? Path.GetFileNameWithoutExtension(jsonName)
                : ExportPackageName);
        return new QuickBuildExportRequest(ExportKind, Required(ExportDestination, "Export destination"), packageName, jsonName, project.Settings, RegisterDirectJson, confirmLive);
    }

    private bool EnsureCurrentPreview()
    {
        BuilderPreview? builderPreview = preview;
        if ((object)builderPreview != null && builderPreview.IsValid)
        {
            return true;
        }
        Preview();
        return preview?.IsValid ?? false;
    }

    private void BrowseExport()
    {
        QuickBuildExportKind quickBuildExportKind = ExportKind;
        bool flag = (uint)(quickBuildExportKind - 1) <= 1u;
        string text = ((!flag) ? dialogs.PickFolder(ExportDestination, "Choose Quick Build export folder") : ((ExportKind == QuickBuildExportKind.ExistingJson) ? dialogs.PickOpenJson(project.Settings.LastOpenFolder) : dialogs.PickSaveJson(project.Settings.LastSaveFolder, ExportJsonName)));
        if (text != null)
        {
            ExportDestination = text;
            if (ExportKind == QuickBuildExportKind.ExistingJson)
            {
                ExportJsonName = Path.GetFileName(text);
                ExportPackageName = Path.GetFileNameWithoutExtension(text);
            }
        }
    }

    private void UpdateExportDestination()
    {
        ExportDestination = ExportKind switch
        {
            QuickBuildExportKind.UnverumPackage => project.Settings.UnverumModsRoot ?? project.Settings.LastSaveFolder ?? string.Empty,
            QuickBuildExportKind.ExistingJson => project.Project?.CurrentSaveDestination ?? string.Empty,
            QuickBuildExportKind.StandaloneJson => Path.Combine(project.Settings.LastSaveFolder ?? string.Empty, ExportJsonName),
            QuickBuildExportKind.DirectZeroSpark => project.Settings.ZeroSparkJsonFolder ?? string.Empty,
            QuickBuildExportKind.CustomFolder => project.Settings.LastSaveFolder ?? string.Empty,
            _ => string.Empty,
        };
    }

    private void ScheduleRecommendation()
    {
        MarkDraftChanged();
        recommendationDebounce?.Cancel();
        recommendationDebounce?.Dispose();
        recommendationDebounce = new CancellationTokenSource();
        _ = UpdateRecommendationAsync(recommendationDebounce.Token);
    }

    private async Task UpdateRecommendationAsync(CancellationToken cancellationToken)
    {
        try
        {
            await Task.Delay(250, cancellationToken).ConfigureAwait(continueOnCapturedContext: true);
            string text = PrimaryCharacter?.Id;
            if (string.IsNullOrWhiteSpace(text) || (!IsTransformation && !IsFusion))
            {
                Recommendation = null;
                return;
            }
            Recommendation = slots.Recommend(index, new SlotRecommendationRequest(text, (!IsFusion) ? null : SecondaryCharacter?.Id, ResultCharacter?.Id, Panel, Slot));
            session.SetLiveStatus(Array.Empty<ConflictRecord>(), Recommendation);
        }
        catch (OperationCanceledException)
        {
        }
    }

    private void UseRecommendation()
    {
        SlotCoordinate slotCoordinate = Recommendation?.Recommended;
        if ((object)slotCoordinate != null)
        {
            Panel = slotCoordinate.Panel;
            Slot = slotCoordinate.Slot;
            Status = $"Applied recommendation: Panel {Panel} / Slot {Slot}.";
        }
    }

    private void RecommendGraphSlot(object? parameter)
    {
        if (parameter is TransformationGraphEdge transformationGraphEdge)
        {
            SlotRecommendationResult slotRecommendationResult = IncludeDraftGraphOccupancy(
                transformationGraphEdge,
                slots.Recommend(RecommendationIndexForEdge(transformationGraphEdge), new SlotRecommendationRequest(transformationGraphEdge.SourceNodeId, transformationGraphEdge.SupportCharacterId, transformationGraphEdge.ResultNodeId, transformationGraphEdge.Panel, transformationGraphEdge.Slot)));
            Graph.SetSlotRecommendation(transformationGraphEdge, slotRecommendationResult);
            Status = slotRecommendationResult.Message;
            ((RelayCommand)UseGraphRecommendationCommand).NotifyCanExecuteChanged();
        }
    }

    private void ClearCustomizeDonor(object? parameter)
    {
        switch (parameter?.ToString())
        {
            case "IntroAnimation":
                IntroAnimationDonor = null;
                break;
            case "CharacterSelectAnimation":
                CharacterSelectAnimationDonor = null;
                break;
            case "Skill1Donor":
                Skill1Donor = null;
                GetSkill2ForSkill1 = false;
                break;
            case "Skill2Donor":
                Skill2Donor = null;
                GetSkill1ForSkill2 = false;
                break;
            case "Blast1Donor":
                Blast1Donor = null;
                GetBlast2ForBlast1 = false;
                GetUltimateForBlast1 = false;
                break;
            case "Blast2Donor":
                Blast2Donor = null;
                GetBlast1ForBlast2 = false;
                GetUltimateForBlast2 = false;
                break;
            case "UltimateDonor":
                UltimateDonor = null;
                break;
        }
        Status = "Removed the selected customization field. Existing files were not changed.";
    }

    public void RefreshSelectedGraphRouteGuidance()
    {
        if (Graph.SelectedEdge != null)
        {
            RecommendGraphSlot(Graph.SelectedEdge);
        }
    }

    private SlotRecommendationResult IncludeDraftGraphOccupancy(TransformationGraphEdge edge, SlotRecommendationResult baseline)
    {
        HashSet<(int Panel, int Slot)> draftOccupancy = Graph.Edges
            .Where(item =>
                !item.IsRemoved &&
                item.Id != edge.Id &&
                item.SourceNodeId.Equals(edge.SourceNodeId, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(item.SupportCharacterId, edge.SupportCharacterId, StringComparison.OrdinalIgnoreCase) &&
                item.Slot is >= 0 and <= 3)
            .Select(item => (item.Panel, item.Slot))
            .ToHashSet();
        bool draftConflict = edge.Slot is >= 0 and <= 3 && draftOccupancy.Contains((edge.Panel, edge.Slot));
        if (!draftConflict)
        {
            return baseline;
        }
        HashSet<(int Panel, int Slot)> indexedOccupancy = baseline.Matrix
            .Where(item => item.State != SlotOccupancyState.Free)
            .Select(item => (item.Panel, item.Slot))
            .ToHashSet();
        SlotCoordinate[] alternatives = (from panel in Enumerable.Range(0, 3)
                                         from slot in Enumerable.Range(0, 4)
                                         where !draftOccupancy.Contains((panel, slot)) && !indexedOccupancy.Contains((panel, slot))
                                         orderby panel == edge.Panel ? 0 : 1,
                                             (slot - (edge.Slot is >= 0 and <= 3 ? edge.Slot : 0) + 4) % 4,
                                             Math.Abs(panel - edge.Panel),
                                             panel
                                         select new SlotCoordinate(panel, slot)).ToArray();
        SlotCoordinate? recommendation = alternatives.FirstOrDefault(item => item.Panel == edge.Panel) ?? alternatives.FirstOrDefault();
        string message = $"Conflict: another draft route from {edge.SourceNodeId} already uses Panel {edge.Panel} / Slot {edge.Slot}. " +
                         (recommendation == null
                             ? "No free supported slot was found; change the panel or remove a conflicting route."
                             : $"Use Panel {recommendation.Panel} / Slot {recommendation.Slot}. Export is blocked until the conflict is resolved.");
        return new SlotRecommendationResult(
            new SlotCoordinate(edge.Panel, edge.Slot),
            recommendation,
            alternatives,
            baseline.Matrix,
            RequestedIsOccupied: true,
            baseline.RequestedIsUnsupported,
            baseline.IsIndexPartial,
            message);
    }

    private JsonReferenceIndexSnapshot? RecommendationIndexForEdge(TransformationGraphEdge edge)
    {
        if (index == null || string.IsNullOrWhiteSpace(edge.OriginalPath))
        {
            return index;
        }
        return JsonReferenceIndexFilters.ExcludingImportedRouteAndExactMirrors(index, edge);
    }

    private void UseGraphRecommendation(object? parameter)
    {
        if (!(parameter is TransformationGraphEdge transformationGraphEdge))
        {
            return;
        }
        SlotRecommendationResult slotRecommendation = transformationGraphEdge.SlotRecommendation;
        if ((object)slotRecommendation != null)
        {
            SlotCoordinate recommended = slotRecommendation.Recommended;
            if ((object)recommended != null)
            {
                Graph.CaptureUndoState("slot recommendation");
                transformationGraphEdge.Panel = recommended.Panel;
                transformationGraphEdge.Slot = recommended.Slot;
                transformationGraphEdge.IsDirty = true;
                transformationGraphEdge.ConflictOverrideApproved = false;
                Status = $"Applied edge recommendation: Panel {transformationGraphEdge.Panel} / Slot {transformationGraphEdge.Slot}.";
                Graph.NotifySelectedEdgeChanged();
                RefreshSelectedGraphRouteGuidance();
                GraphCanvasRefreshHint = Guid.NewGuid();
            }
        }
    }

    private void ApplyGraphDonor(object? parameter)
    {
        if (parameter is TransformationGraphEdge transformationGraphEdge && (object)SelectedGraphDonor != null)
        {
            Graph.CaptureUndoState("animation donor");
            transformationGraphEdge.DonorPart1 = SelectedGraphDonor.Part1CharacterId;
            transformationGraphEdge.DonorPart2 = SelectedGraphDonor.Part2CharacterId;
            transformationGraphEdge.AnimationSelection = SelectedGraphDonor.AnimationSelection ?? transformationGraphEdge.AnimationSelection;
            transformationGraphEdge.OverwriteSlot = SelectedGraphDonor.OverwriteSlot ?? transformationGraphEdge.OverwriteSlot;
            transformationGraphEdge.IsDirty = true;
            Status = $"Applied {SelectedGraphDonor.Name} to {transformationGraphEdge.EntryName}.";
            Graph.NotifySelectedEdgeChanged();
            GraphCanvasRefreshHint = Guid.NewGuid();
        }
    }

    private void DetectPath(object? parameter)
    {
        if (parameter is PathSettingRowViewModel pathSettingRowViewModel)
        {
            PathDetectionResult pathDetectionResult = paths.Detect(pathSettingRowViewModel.Kind, new PathDetectionRequest(project.Settings));
            if (pathDetectionResult.Path != null && !pathDetectionResult.PreservedManualPath)
            {
                project.UpdateSettings(WithPath(project.Settings, pathSettingRowViewModel.Kind, pathDetectionResult.Path));
            }
            pathSettingRowViewModel.Apply(pathDetectionResult);
            Status = pathDetectionResult.Detail;
        }
    }

    private void CorrectRendererIconPaths()
    {
        SparkForgeSettings sparkForgeSettings = project.Settings;
        PathSettingKind[] array = new PathSettingKind[2]
        {
            PathSettingKind.DirectCharacterRendererIcons,
            PathSettingKind.UnverumCharacterRendererIcons
        };
        foreach (PathSettingKind kind in array)
        {
            if (!string.IsNullOrWhiteSpace((kind == PathSettingKind.DirectCharacterRendererIcons) ? sparkForgeSettings.DirectCharacterRendererIconsFolder : sparkForgeSettings.UnverumCharacterRendererIconsFolder))
            {
                PathDetectionResult pathDetectionResult = paths.Detect(kind, new PathDetectionRequest(sparkForgeSettings));
                if (pathDetectionResult.Path != null && !pathDetectionResult.PreservedManualPath)
                {
                    sparkForgeSettings = WithPath(sparkForgeSettings, kind, pathDetectionResult.Path);
                }
                PathSettings.Single((PathSettingRowViewModel item) => item.Kind == kind).Apply(pathDetectionResult);
            }
        }
        if (sparkForgeSettings != project.Settings)
        {
            project.UpdateSettings(sparkForgeSettings);
        }
    }

    private void DetectAllPaths()
    {
        IReadOnlyList<PathDetectionResult> readOnlyList = paths.DetectAll(new PathDetectionRequest(project.Settings));
        SparkForgeSettings sparkForgeSettings = project.Settings;
        foreach (PathDetectionResult item in readOnlyList)
        {
            if (item.Path != null && !item.PreservedManualPath)
            {
                sparkForgeSettings = WithPath(sparkForgeSettings, item.Kind, item.Path);
            }
        }
        project.UpdateSettings(sparkForgeSettings);
        foreach (PathDetectionResult result in readOnlyList)
        {
            PathSettings.Single((PathSettingRowViewModel item) => item.Kind == result.Kind).Apply(result);
        }
        Status = $"Detect All completed: {readOnlyList.Count((PathDetectionResult item) => item.Exists)} found, {readOnlyList.Count((PathDetectionResult item) => !item.Exists)} missing/invalid. Valid manual paths were preserved.";
    }

    private void BrowsePath(object? parameter)
    {
        if (parameter is PathSettingRowViewModel pathSettingRowViewModel)
        {
            string text = (pathSettingRowViewModel.IsFile ? dialogs.PickOpenJson(Path.GetDirectoryName(pathSettingRowViewModel.ManualPath)) : dialogs.PickFolder(pathSettingRowViewModel.ManualPath, "Choose " + pathSettingRowViewModel.DisplayName));
            if (text != null)
            {
                pathSettingRowViewModel.ManualPath = text;
                ApplyManualPath(pathSettingRowViewModel);
            }
        }
    }

    private void ApplyManualPath(object? parameter)
    {
        if (parameter is PathSettingRowViewModel pathSettingRowViewModel)
        {
            project.UpdateSettings(WithPath(project.Settings, pathSettingRowViewModel.Kind, pathSettingRowViewModel.ManualPath));
            PathDetectionResult pathDetectionResult = paths.Detect(pathSettingRowViewModel.Kind, new PathDetectionRequest(project.Settings));
            pathSettingRowViewModel.Apply(pathDetectionResult);
            Status = (pathDetectionResult.Exists ? ("Validated manual " + pathSettingRowViewModel.DisplayName + ".") : (pathSettingRowViewModel.DisplayName + " is not currently valid."));
        }
    }

    private void OpenPath(object? parameter)
    {
        if (parameter is PathSettingRowViewModel pathSettingRowViewModel)
        {
            string manualPath = pathSettingRowViewModel.ManualPath;
            if (manualPath != null && manualPath.Length > 0)
            {
                dialogs.OpenContainingFolder(pathSettingRowViewModel.ManualPath);
            }
        }
    }

    private void RefreshPathRowsFromSettings()
    {
        foreach (PathSettingRowViewModel pathSetting in PathSettings)
        {
            string text = ConfiguredPath(project.Settings, pathSetting.Kind);
            bool flag = !string.IsNullOrWhiteSpace(text) && (pathSetting.IsFile ? File.Exists(text) : Directory.Exists(text));
            bool flag2 = IsLiveConfiguredPath(text);
            bool flag3 = flag && IsReadOnlyConfiguredPath(text, pathSetting.IsFile);
            PathDetectionState pathDetectionState = (string.IsNullOrWhiteSpace(text) ? PathDetectionState.Missing : (flag ? (flag3 ? PathDetectionState.ReadOnly : ((!flag2) ? PathDetectionState.Found : PathDetectionState.LivePath)) : PathDetectionState.Invalid));
            pathSetting.ManualPath = text ?? string.Empty;
            PathSettingRowViewModel pathSettingRowViewModel = pathSetting;
            PathSettingKind kind = pathSetting.Kind;
            string text2 = pathSetting.DisplayName;
            string path = text;
            PathDetectionState state = pathDetectionState;
            bool isFile = pathSetting.IsFile;
            bool isOptional = IsOptionalPath(pathSetting.Kind);
            bool isLivePath = flag2;
            pathSettingRowViewModel.Apply(new PathDetectionResult(kind, text2, path, state, isFile, isOptional, isLivePath, PreservedManualPath: false, pathDetectionState switch
            {
                PathDetectionState.Found => "Configured path found.",
                PathDetectionState.LivePath => "Configured live path found. Writes still require explicit confirmation.",
                PathDetectionState.ReadOnly => "Configured path found but is marked read-only.",
                PathDetectionState.Invalid => "Configured path does not exist.",
                _ => "Not configured. Use Auto-detect or Browse; this dependency is optional for unrelated workflows.",
            }, Array.Empty<string>()));
        }
    }

    private async Task ResolveCardAsync(CharacterSelectionCardViewModel card, CharacterRecord? character)
    {
        if ((object)character == null)
        {
            card.PortraitPath = string.Empty;
            card.PortraitSource = "No icon";
            return;
        }
        PortraitResolution portraitResolution = await portraitService.ResolveAsync(character, project.Settings).ConfigureAwait(continueOnCapturedContext: true);
        if (!(card.Character?.Id != character.Id))
        {
            card.PortraitPath = portraitResolution.Selected?.Path ?? string.Empty;
            card.PortraitSource = PortraitSourceBadge(portraitResolution.Selected?.Source);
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

    private CharacterRecord? FindCharacter(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            return catalog?.Characters.FirstOrDefault((CharacterRecord item) => item.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }

    private void ApplyFusionTypeDefaults()
    {
        EnsureSecondaryDefault();
        bool potara = FusionType.Equals("Potara", StringComparison.OrdinalIgnoreCase);
        SelectedDonor = FusionDonors.FirstOrDefault(delegate (DonorPreset item)
        {
            if (!potara)
            {
                string? id = item.Id;
                if (id == null || !id.Contains("fusion-dance", StringComparison.OrdinalIgnoreCase))
                {
                    return item.Name.Contains("Fusion Dance", StringComparison.OrdinalIgnoreCase);
                }
                return true;
            }
            string? id2 = item.Id;
            return (id2 != null && id2.Contains("potara", StringComparison.OrdinalIgnoreCase)) || item.Name.Contains("Potara", StringComparison.OrdinalIgnoreCase);
        }) ?? FusionDonors.FirstOrDefault((DonorPreset item) => item.AnimationSelection == (potara ? 5 : 4)) ?? FusionDonors.FirstOrDefault();
        AnimationSelection = (potara ? 5 : 4);
        Panel = 2;
    }

    private void EnsureSecondaryDefault()
    {
        if ((object)SecondaryCharacter == null)
        {
            CharacterRecord characterRecord = (SecondaryCharacter = catalog?.Characters.FirstOrDefault((CharacterRecord item) => item.Id == "0020_00") ?? catalog?.Characters.Skip(1).FirstOrDefault());
        }
    }

    private void RememberAuraKey(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value) && !AuraKeyChoices.Any(item => item.Value.Equals(value, StringComparison.Ordinal)))
        {
            AuraKeyChoices.Add(
                new KnownTextChoice(
                    value,
                    $"Previously used · {value}",
                    "Preserved from the current document or session; this key is not in the built-in reference list."));
        }
    }

    private static string DescribeAuraKey(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "The field will be omitted.";
        }

        return KnownAuraKeys.Find(value)?.Description
            ?? "This preserved key is not in the built-in reference list; verify it in game.";
    }

    private void SyncSession()
    {
        session.SelectCharacters(PrimaryCharacter, SecondaryCharacter, ResultCharacter);
        ScheduleRecommendation();
    }

    private void MarkDraftChanged()
    {
        preview = null;
        session.SetValue("last-change", DateTimeOffset.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
        NotifyExportCommands();
    }

    private void NotifyExportCommands()
    {
        ((AsyncRelayCommand)PreviewExportCommand).NotifyCanExecuteChanged();
        ((AsyncRelayCommand)ExportCommand).NotifyCanExecuteChanged();
    }

    private void ProjectPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "Settings")
        {
            OnPropertyChanged("IsAdvanced");
            RefreshPathRowsFromSettings();
            UpdateExportDestination();
        }
    }

    private void GraphPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == "VisualRevision")
        {
            MarkDraftChanged();
            RefreshGraphCharacterCards();
            ((RelayCommand)FinishChainBuildCommand).NotifyCanExecuteChanged();
            foreach (TransformationGraphEdge edge in Graph.Edges.Where(item => item.SlotRecommendation == null).ToArray())
            {
                RecommendGraphSlot(edge);
            }
        }
        else if (e.PropertyName == "SelectedEdge" && Graph.SelectedEdge != null)
        {
            RefreshSelectedGraphRouteGuidance();
        }
        else if (e.PropertyName == "StartingNode")
        {
            graphCardSignature = string.Empty;
            RefreshGraphCharacterCards();
            if (Graph.StartingNode != null)
            {
                PrimaryCharacter = Graph.StartingNode.Character;
            }
        }
        else if (e.PropertyName == "SelectedTerminalNode" || e.PropertyName == "TerminalNodes")
        {
            ((RelayCommand)ChooseChainFollowOnCommand).NotifyCanExecuteChanged();
            ((RelayCommand)FinishChainBuildCommand).NotifyCanExecuteChanged();
        }
        else if (e.PropertyName == "WizardStep")
        {
            OnPropertyChanged("ShowBuildFinishArea");
            OnPropertyChanged("ShowAddSectionButton");
        }
    }

    private void RefreshGraphCharacterCards()
    {
        string signature = string.Join("|", Graph.Nodes.Select(item => item.Id)) + "#" + Graph.StartingNode?.Id;
        if (string.Equals(signature, graphCardSignature, StringComparison.Ordinal))
        {
            return;
        }
        graphCardSignature = signature;
        GraphCharacterCards.Clear();
        foreach (TransformationGraphNode node in Graph.Nodes)
        {
            CharacterSelectionCardViewModel card = new CharacterSelectionCardViewModel(
                node == Graph.StartingNode ? "Chain start" : "Chain character")
            {
                Character = node.Character
            };
            GraphCharacterCards.Add(card);
            _ = ResolveCardAsync(card, node.Character);
        }
    }

    private void NotifyTaskVisibility()
    {
        string[] array = new string[12]
        {
            "IsClone", "IsRename", "IsCustomize", "IsAura", "IsTransformation", "IsGraph", "IsFusion", "IsAdditionalBlast", "IsPersonalize", "IsCostumeUi",
            "IsAudio", "IsAdvancedAction"
        };
        foreach (string name in array)
        {
            OnPropertyChanged(name);
        }
    }

    public void Dispose()
    {
        if (!disposed)
        {
            project.PropertyChanged -= ProjectPropertyChanged;
            Graph.PropertyChanged -= GraphPropertyChanged;
            recommendationDebounce?.Cancel();
            recommendationDebounce?.Dispose();
            disposed = true;
            GC.SuppressFinalize(this);
        }
    }

    private static IReadOnlyList<QuickBuildTaskChoice> CreateTaskChoices()
    {
        return new global::_003C_003Ez__ReadOnlyArray<QuickBuildTaskChoice>(new QuickBuildTaskChoice[12]
        {
            new QuickBuildTaskChoice(QuickBuildTask.Fusion, "Fusion", "Create a complete reciprocal fusion in four short steps.", "Popular"),
            new QuickBuildTaskChoice(QuickBuildTask.Transformation, "Transformation", "Choose source and result, then use a validated donor, panel, slot, and optional support.", "Popular"),
            new QuickBuildTaskChoice(QuickBuildTask.CompleteClone, "Create / Clone Character", "Clone first, then optionally add moves, aura, UI, audio, or transformations to the same JSON.", "Popular"),
            new QuickBuildTaskChoice(QuickBuildTask.CustomizeCharacter, "Customize Character", "Choose intro/select animations and documented Skill, Blast, or Ultimate donors in one focused flow.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.AuraVisuals, "Aura / Visuals", "Only aura and always-aura options are shown in this focused task.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.AdditionalBlast, "Additional Blast", "Configure the documented SourceCharacterID-based additional or conditional attack swap.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.PersonalizeAttack, "Personalize Attack", "Rename or recost one existing move slot, with an optional second entry and support metadata.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.CostumeUi, "Costume / UI", "Edit SetCostume and SetUIData paths in separate focused sections.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.Audio, "Audio", "Only target and relevant ACB/object path fields are shown.", "Character changes"),
            new QuickBuildTaskChoice(QuickBuildTask.TransformationChain, "Transformation Chain Wizard", "Build or import straight and branching chains one clear route at a time. Reverts remain optional.", "Connections"),
            new QuickBuildTaskChoice(QuickBuildTask.RenameIdentity, "Rename / Identity", "Create a focused name/form override. Modded rename behavior remains explicitly experimental.", "More"),
            new QuickBuildTaskChoice(QuickBuildTask.AdvancedAction, "Advanced Action Builder", "Use the complete schema-driven field surface for every documented family and raw fields.", "More")
        });
    }

    private static CharacterRecord RequiredCharacter(CharacterRecord? value, string label)
    {
        return value ?? throw new InvalidOperationException("Choose a " + label + ".");
    }

    private static string Required(string? value, string label)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            return value.Trim();
        }
        throw new InvalidOperationException(label + " is required.");
    }

    private static bool IsInside(string? root, string path)
    {
        if (string.IsNullOrWhiteSpace(root))
        {
            return false;
        }
        string value = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(value, StringComparison.OrdinalIgnoreCase);
    }

    private static void Replace<T>(ObservableCollection<T> destination, IEnumerable<T> source)
    {
        destination.Clear();
        foreach (T item in source)
        {
            destination.Add(item);
        }
    }

    private static string PathDisplayName(PathSettingKind kind)
    {
        return kind switch
        {
            PathSettingKind.GameRoot => "Game root",
            PathSettingKind.ZeroSparkJson => "ZeroSpark Json",
            PathSettingKind.JsonFiles => "JsonFiles.json",
            PathSettingKind.ZeroSparkPngs => "ZeroSpark PNGs",
            PathSettingKind.CssConfig => "CSS config",
            PathSettingKind.CssHiddenConfig => "CSS hidden config",
            PathSettingKind.CssChronoConfig => "CSS chrono config",
            PathSettingKind.CssImages => "CSS images",
            PathSettingKind.DpEditorConfig => "DP Editor config",
            PathSettingKind.DirectCharacterRendererIcons => "Direct Character Renderer icons",
            PathSettingKind.UnverumCharacterRendererIcons => "Unverum Character Renderer icons",
            PathSettingKind.UnverumModsRoot => "Unverum mods root",
            _ => kind.ToString(),
        };
    }

    private static bool IsFilePath(PathSettingKind kind)
    {
        switch (kind)
        {
            case PathSettingKind.JsonFiles:
            case PathSettingKind.CssConfig:
            case PathSettingKind.CssHiddenConfig:
            case PathSettingKind.CssChronoConfig:
            case PathSettingKind.DpEditorConfig:
                return true;
            default:
                return false;
        }
    }

    private static bool IsOptionalPath(PathSettingKind kind)
    {
        return kind != PathSettingKind.GameRoot;
    }

    private static bool IsLiveConfiguredPath(string? path)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            if (!path.Contains("steamapps", StringComparison.OrdinalIgnoreCase) && !path.Contains("SparkingZERO", StringComparison.OrdinalIgnoreCase))
            {
                return path.Contains("DRAGON BALL Sparking! ZERO", StringComparison.OrdinalIgnoreCase);
            }
            return true;
        }
        return false;
    }

    private static bool IsReadOnlyConfiguredPath(string path, bool isFile)
    {
        try
        {
            FileAttributes attributes = File.GetAttributes(path);
            return attributes.HasFlag(FileAttributes.ReadOnly) || (isFile && new FileInfo(path).IsReadOnly);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return false;
        }
    }

    private static string? ConfiguredPath(SparkForgeSettings settings, PathSettingKind kind)
    {
        return kind switch
        {
            PathSettingKind.GameRoot => settings.GameRoot,
            PathSettingKind.ZeroSparkJson => settings.ZeroSparkJsonFolder,
            PathSettingKind.JsonFiles => settings.JsonFilesPath,
            PathSettingKind.ZeroSparkPngs => settings.ZeroSparkPngsFolder,
            PathSettingKind.CssConfig => settings.CssConfigPath,
            PathSettingKind.CssHiddenConfig => settings.CssHiddenPath,
            PathSettingKind.CssChronoConfig => settings.CssChronoPath,
            PathSettingKind.CssImages => settings.CssImagesFolder,
            PathSettingKind.DpEditorConfig => settings.DpEditorConfigPath,
            PathSettingKind.DirectCharacterRendererIcons => settings.DirectCharacterRendererIconsFolder,
            PathSettingKind.UnverumCharacterRendererIcons => settings.UnverumCharacterRendererIconsFolder,
            PathSettingKind.UnverumModsRoot => settings.UnverumModsRoot,
            _ => null,
        };
    }

    private static SparkForgeSettings WithPath(SparkForgeSettings settings, PathSettingKind kind, string? path)
    {
        return kind switch
        {
            PathSettingKind.GameRoot => settings with
            {
                GameRoot = path
            },
            PathSettingKind.ZeroSparkJson => settings with
            {
                ZeroSparkJsonFolder = path
            },
            PathSettingKind.JsonFiles => settings with
            {
                JsonFilesPath = path
            },
            PathSettingKind.ZeroSparkPngs => settings with
            {
                ZeroSparkPngsFolder = path
            },
            PathSettingKind.CssConfig => settings with
            {
                CssConfigPath = path
            },
            PathSettingKind.CssHiddenConfig => settings with
            {
                CssHiddenPath = path
            },
            PathSettingKind.CssChronoConfig => settings with
            {
                CssChronoPath = path
            },
            PathSettingKind.CssImages => settings with
            {
                CssImagesFolder = path
            },
            PathSettingKind.DpEditorConfig => settings with
            {
                DpEditorConfigPath = path
            },
            PathSettingKind.DirectCharacterRendererIcons => settings with
            {
                DirectCharacterRendererIconsFolder = path
            },
            PathSettingKind.UnverumCharacterRendererIcons => settings with
            {
                UnverumCharacterRendererIconsFolder = path
            },
            PathSettingKind.UnverumModsRoot => settings with
            {
                UnverumModsRoot = path
            },
            _ => settings,
        };
    }

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void SetCustomizeDonor(ref CharacterRecord? field, CharacterRecord? value, string propertyName)
    {
        if (SetField(ref field, value, propertyName))
        {
            OnPropertyChanged("CustomizeSelectionSummary");
            MarkDraftChanged();
        }
    }

    private void SetCustomizeFlag(ref bool field, bool value, string propertyName)
    {
        if (SetField(ref field, value, propertyName))
        {
            OnPropertyChanged("CustomizeSelectionSummary");
            MarkDraftChanged();
        }
    }

    private static void AddSelection(List<string> destination, string label, CharacterRecord? donor)
    {
        if (donor != null)
        {
            destination.Add(label + " ← " + donor.Name);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
