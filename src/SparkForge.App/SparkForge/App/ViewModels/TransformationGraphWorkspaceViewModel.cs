using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.App.Services;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;

namespace SparkForge.App.ViewModels;

public sealed class TransformationGraphWorkspaceViewModel : INotifyPropertyChanged
{
    private sealed record GraphUndoState(TransformationGraphDocument Graph, string? SelectedNodeId, string? SelectedEdgeId, string? ConnectionSourceId, string? ConnectionResultId, string? RevertTargetNodeId, string? StartingNodeId, string Description);

    private readonly ITransformationGraphService service;

    private readonly IJsonDocumentService documents;

    private readonly IProjectDialogService dialogs;

    private readonly Func<CharacterRecord?> pickCharacter;

    private readonly Func<IReadOnlyList<CharacterRecord>> catalogProvider;

    private TransformationGraphDocument graph;

    private TransformationGraphNode? selectedNode;

    private TransformationGraphEdge? selectedEdge;

    private TransformationGraphNode? connectionSource;

    private TransformationGraphNode? connectionResult;

    private TransformationGraphNode? revertTargetNode;

    private TransformationGraphNode? startingNode;

    private bool syncingConnectionSelection;

    private readonly List<GraphUndoState> undoStates = new List<GraphUndoState>();

    private GraphUndoState? baselineState;

    private bool addRevertForNewNodes;

    private int wizardStep = 1;

    private bool isBranching;

    private bool showAdvancedGraph;

    private TransformationGraphNode? selectedTerminalNode;

    private Guid visualRevision;

    private string status = "Add character nodes, then connect them into a chain or branch.";

    private string previewText = "No graph preview generated.";

    public ObservableCollection<TransformationGraphNode> Nodes { get; } = new ObservableCollection<TransformationGraphNode>();

    public ObservableCollection<TransformationGraphEdge> Edges { get; } = new ObservableCollection<TransformationGraphEdge>();

    public ObservableCollection<UnmappedGraphEntry> UnmappedEntries { get; } = new ObservableCollection<UnmappedGraphEntry>();

    public ObservableCollection<GraphValidationFinding> Findings { get; } = new ObservableCollection<GraphValidationFinding>();

    public ObservableCollection<ChainRouteSummary> RouteSummaries { get; } = new ObservableCollection<ChainRouteSummary>();

    public ObservableCollection<TransformationGraphNode> TerminalNodes { get; } = new ObservableCollection<TransformationGraphNode>();

    public TransformationGraphDocument Graph => graph;

    public int WizardStep => wizardStep;

    public bool IsWizardStep1 => wizardStep == 1;

    public bool IsWizardStep2 => wizardStep == 2;

    public bool IsWizardStep3 => wizardStep == 3;

    public bool IsWizardStep4 => wizardStep == 4;

    public bool IsWizardStep5 => wizardStep == 5;

    public string WizardProgressLabel => $"Step {wizardStep} of 5 · {WizardStepName()}";

    public bool IsBranching
    {
        get
        {
            return isBranching;
        }
        private set
        {
            if (SetField(ref isBranching, value, "IsBranching"))
            {
                OnPropertyChanged("ChainShapeLabel");
            }
        }
    }

    public string ChainShapeLabel => IsBranching ? "Branching paths" : "Straight line";

    public bool ShowAdvancedGraph
    {
        get
        {
            return showAdvancedGraph;
        }
        private set
        {
            if (SetField(ref showAdvancedGraph, value, "ShowAdvancedGraph"))
            {
                OnPropertyChanged("ShowWizardMap");
                OnPropertyChanged("AdvancedGraphButtonLabel");
            }
        }
    }

    public bool ShowWizardMap => !ShowAdvancedGraph;

    public string AdvancedGraphButtonLabel => ShowAdvancedGraph ? "Return to guided chain" : "Open advanced graph";

    public bool HasImportedSource => !string.IsNullOrWhiteSpace(graph.SourcePath);

    public bool IsFusionStyle => Edges.Any(item => !item.IsRemoved && !string.IsNullOrWhiteSpace(item.SupportCharacterId));

    public string WizardTitle => IsFusionStyle ? "Fusion Connection Wizard" : "Transformation Chain Wizard";

    public string WizardDescription => IsFusionStyle
        ? "Review each participant-to-result fusion route. Reciprocal entries share a result but keep their own source character, panel, and slot occupancy."
        : "Build one clear route at a time. SparkForge keeps the starting character pinned, checks conflicts as options change, and shows every ending character before export.";

    public string ImportedSourceLabel => HasImportedSource
        ? Path.GetFileName(graph.SourcePath) + (IsFusionStyle ? " · fusion-style connections" : " · transformation connections") + " · imported read-only; disk is unchanged"
        : "No existing JSON imported";

    public bool HasRoutes => RouteSummaries.Count > 0;

    public bool HasBlockingRouteConflict => RouteSummaries.Any(item => item.HasConflict);

    public string LiveConflictSummary
    {
        get
        {
            int count = RouteSummaries.Count(item => item.HasConflict);
            if (count > 0)
            {
                return $"{count} route conflict{(count == 1 ? string.Empty : "s")} need attention before export.";
            }
            return RouteSummaries.Count == 0
                ? "No routes yet. Conflicts are checked as soon as a route is created."
                : "No indexed or in-progress route conflicts are currently known.";
        }
    }

    public TransformationGraphNode? SelectedTerminalNode
    {
        get
        {
            return selectedTerminalNode;
        }
        set
        {
            if (SetField(ref selectedTerminalNode, value, "SelectedTerminalNode"))
            {
                OnPropertyChanged("SelectedTerminalLabel");
            }
        }
    }

    public string SelectedTerminalLabel => SelectedTerminalNode == null
        ? "Choose an ending character to customize"
        : SelectedTerminalNode.Character.Name + " · " + SelectedTerminalNode.Id;

    public Guid VisualRevision
    {
        get
        {
            return visualRevision;
        }
        private set
        {
            SetField(ref visualRevision, value, "VisualRevision");
        }
    }

    public TransformationGraphNode? SelectedNode
    {
        get
        {
            return selectedNode;
        }
        set
        {
            if (SetField(ref selectedNode, value, "SelectedNode"))
            {
                SuggestRevertTarget(value);
                OnPropertyChanged("RevertActionLabel");
                OnPropertyChanged("RevertGuidance");
                NotifyCommands();
            }
        }
    }

    public TransformationGraphNode? StartingNode
    {
        get
        {
            return startingNode;
        }
        private set
        {
            if (SetField(ref startingNode, value, "StartingNode"))
            {
                OnPropertyChanged("StartingCharacterLabel");
                NotifyCommands();
            }
        }
    }

    public string StartingCharacterLabel => StartingNode == null
        ? "Add the base/starting character first."
        : StartingNode.Character.Name + " · " + StartingNode.Id;

    public TransformationGraphNode? RevertTargetNode
    {
        get
        {
            return revertTargetNode;
        }
        set
        {
            if (SetField(ref revertTargetNode, value, "RevertTargetNode"))
            {
                OnPropertyChanged("RevertActionLabel");
                OnPropertyChanged("RevertGuidance");
                NotifyCommands();
            }
        }
    }

    public string RevertActionLabel
    {
        get
        {
            if (SelectedNode != null)
            {
                if (RevertTargetNode != null)
                {
                    if (!SelectedNode.Id.Equals(RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        return "Add revert: " + SelectedNode.Character.Name + " → " + RevertTargetNode.Character.Name;
                    }
                    return "Choose a different revert target";
                }
                return "Choose the earlier/base character";
            }
            return "Select the transformed character";
        }
    }

    public string RevertGuidance
    {
        get
        {
            if (SelectedNode != null)
            {
                if (RevertTargetNode != null)
                {
                    if (!SelectedNode.Id.Equals(RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase))
                    {
                        return $"This adds only {SelectedNode.Character.Name} → {RevertTargetNode.Character.Name} as a Powering Down footnote with cost 0. It does not reverse the main chain.";
                    }
                    return SelectedNode.Character.Name + " cannot revert to itself. Select the transformed/result node, then choose its earlier form.";
                }
                return "Choose the earlier or base form that " + SelectedNode.Character.Name + " should return to.";
            }
            return "Select the character that should power down—not the character it should become.";
        }
    }

    public bool AddRevertForNewNodes
    {
        get
        {
            return addRevertForNewNodes;
        }
        set
        {
            SetField(ref addRevertForNewNodes, value, "AddRevertForNewNodes");
        }
    }

    public string UndoLabel
    {
        get
        {
            if (undoStates.Count != 0)
            {
                List<GraphUndoState> list = undoStates;
                return "Undo " + list[list.Count - 1].Description;
            }
            return "Undo last graph change";
        }
    }

    public TransformationGraphEdge? SelectedEdge
    {
        get
        {
            return selectedEdge;
        }
        set
        {
            if (SetField(ref selectedEdge, value, "SelectedEdge"))
            {
                OnPropertyChanged("SelectedSupportCharacter");
                OnPropertyChanged("SelectedEdgeHasUnsupportedSlot");
                OnPropertyChanged("SelectedSlotStatus");
                OnPropertyChanged("HasSelectedEdge");
                OnPropertyChanged("SelectedRouteTitle");
                OnPropertyChanged("RouteSelectionGuidance");
                OnPropertyChanged("ConnectionActionLabel");
                NotifyCommands();
            }
        }
    }

    public bool HasSelectedEdge => SelectedEdge != null;

    public bool SelectedEdgeHasKnownConflict => SelectedEdge?.SlotRecommendation?.RequestedIsOccupied == true;

    public bool SelectedEdgeConflictOverrideApproved
    {
        get
        {
            return SelectedEdge?.ConflictOverrideApproved == true;
        }
        set
        {
            if (SelectedEdge == null || SelectedEdge.ConflictOverrideApproved == value)
            {
                return;
            }
            SelectedEdge.ConflictOverrideApproved = value;
            OnPropertyChanged("SelectedEdgeConflictOverrideApproved");
            RefreshDerivedState();
            Status = value
                ? "The indexed conflict warning is acknowledged for this draft. A collision inside the current chain still blocks export."
                : "Conflict acknowledgement removed.";
        }
    }

    public string SelectedRouteTitle
    {
        get
        {
            if (SelectedEdge == null)
            {
                return "No route selected";
            }
            TransformationGraphNode? source = FindNode(SelectedEdge.SourceNodeId);
            TransformationGraphNode? result = FindNode(SelectedEdge.ResultNodeId);
            return (source?.Character.Name ?? SelectedEdge.SourceNodeId) + " → " + (result?.Character.Name ?? SelectedEdge.ResultNodeId);
        }
    }

    public string RouteSelectionGuidance => SelectedEdge == null
        ? "Choose a source and result to create a new route, or click a line to edit an existing route."
        : "Editing this route now. Panel, slot, donor, cost, and recovery changes apply to this line only.";

    public string ConnectionActionLabel
    {
        get
        {
            if (ConnectionSource == null || ConnectionResult == null)
            {
                return "Choose both characters";
            }
            return FindConnection(ConnectionSource, ConnectionResult) == null
                ? "Create this route"
                : "Open existing route";
        }
    }

    public TransformationGraphNode? ConnectionSource
    {
        get
        {
            return connectionSource;
        }
        set
        {
            if (SetField(ref connectionSource, value, "ConnectionSource"))
            {
                ResolveConnectionSelection();
                OnPropertyChanged("ConnectionActionLabel");
                OnPropertyChanged("SelectedEdgeHasKnownConflict");
                OnPropertyChanged("SelectedEdgeConflictOverrideApproved");
                NotifyCommands();
            }
        }
    }

    public TransformationGraphNode? ConnectionResult
    {
        get
        {
            return connectionResult;
        }
        set
        {
            if (SetField(ref connectionResult, value, "ConnectionResult"))
            {
                ResolveConnectionSelection();
                OnPropertyChanged("ConnectionActionLabel");
                NotifyCommands();
            }
        }
    }

    public string SelectedSupportCharacter
    {
        get
        {
            string id = SelectedEdge?.SupportCharacterId;
            if (string.IsNullOrWhiteSpace(id))
            {
                return "No support character";
            }
            CharacterRecord characterRecord = catalogProvider().FirstOrDefault((CharacterRecord item) => item.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
            if ((object)characterRecord != null)
            {
                return characterRecord.Name + " · " + characterRecord.Id;
            }
            return id;
        }
    }

    public bool SelectedEdgeHasUnsupportedSlot
    {
        get
        {
            switch (SelectedEdge?.Slot)
            {
                default:
                    return true;
                case null:
                case 0:
                case 1:
                case 2:
                case 3:
                    return false;
            }
        }
    }

    public string SelectedSlotStatus
    {
        get
        {
            if (!SelectedEdgeHasUnsupportedSlot)
            {
                return "Supported SlotNumber range: 0–3.";
            }
            return $"Slot {SelectedEdge.Slot} is invalid or unsupported. It is preserved until you explicitly choose a correction and is excluded from occupancy.";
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

    public IReadOnlyList<KnownNumberChoice> Panels { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[3]
    {
        new KnownNumberChoice(0, "Panel 0 · vanilla/default transformation panel"),
        new KnownNumberChoice(1, "Panel 1 · additional transformation panel"),
        new KnownNumberChoice(2, "Panel 2 · common fusion/Potara panel")
    });

    public IReadOnlyList<KnownNumberChoice> Slots { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[4]
    {
        new KnownNumberChoice(0, "Slot 0 · Square (PlayStation) / X (Xbox)"),
        new KnownNumberChoice(1, "Slot 1 · Triangle (PlayStation) / Y (Xbox)"),
        new KnownNumberChoice(2, "Slot 2 · Circle (PlayStation) / B (Xbox)"),
        new KnownNumberChoice(3, "Slot 3 · Cross (PlayStation) / A (Xbox)")
    });

    public IReadOnlyList<KnownNumberChoice> Animations { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[8]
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

    public IReadOnlyList<KnownNullableNumberChoice> OverwriteSlots { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNullableNumberChoice>(new KnownNullableNumberChoice[7]
    {
        new KnownNullableNumberChoice(null, "Omit · valid optional field; preserve loader default"),
        new KnownNullableNumberChoice(0, "0 · Powering Up 1"),
        new KnownNullableNumberChoice(1, "1 · Powering Up 2"),
        new KnownNullableNumberChoice(2, "2 · Powering Up 3"),
        new KnownNullableNumberChoice(3, "3 · Powering Down"),
        new KnownNullableNumberChoice(4, "4 · Powering Down (Alt)"),
        new KnownNullableNumberChoice(7, "7 · observed import value; outside the field guide's 0–4 list")
    });

    public IReadOnlyList<KnownNumberChoice> BlastCosts { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownNumberChoice>(new KnownNumberChoice[7]
    {
        new KnownNumberChoice(0, "0 · no blast stock"),
        new KnownNumberChoice(1, "1 · one blast stock"),
        new KnownNumberChoice(2, "2 · two blast stocks"),
        new KnownNumberChoice(3, "3 · three blast stocks"),
        new KnownNumberChoice(4, "4 · four blast stocks"),
        new KnownNumberChoice(5, "5 · five blast stocks"),
        new KnownNumberChoice(6, "6 · six blast stocks")
    });

    public IReadOnlyList<KnownDecimalChoice> HpRecoveryChoices { get; } = new global::_003C_003Ez__ReadOnlyArray<KnownDecimalChoice>(new KnownDecimalChoice[17]
    {
        new KnownDecimalChoice(0m, "0 · no HP recovery"),
        new KnownDecimalChoice(2000m, "2,000 · observed revert value"),
        new KnownDecimalChoice(3000m, "3,000 · observed chain/revert value"),
        new KnownDecimalChoice(3500m, "3,500 · observed chain/revert value"),
        new KnownDecimalChoice(10000m, "10,000 · common default"),
        new KnownDecimalChoice(15000m, "15,000 · observed transform value"),
        new KnownDecimalChoice(20000m, "20,000 · observed working transform"),
        new KnownDecimalChoice(25000m, "25,000 · observed working transform"),
        new KnownDecimalChoice(29000m, "29,000 · observed working transform"),
        new KnownDecimalChoice(31000m, "31,000 · observed working transform"),
        new KnownDecimalChoice(32000m, "32,000 · observed transform value"),
        new KnownDecimalChoice(33000m, "33,000 · observed transform value"),
        new KnownDecimalChoice(36000m, "36,000 · observed transform value"),
        new KnownDecimalChoice(37000m, "37,000 · observed fusion value"),
        new KnownDecimalChoice(39000m, "39,000 · observed fusion value"),
        new KnownDecimalChoice(42000m, "42,000 · observed Potara value"),
        new KnownDecimalChoice(46000m, "46,000 · observed Potara value")
    });

    public ICommand AddNodeCommand { get; }

    public ICommand ChooseStartingCharacterCommand { get; }

    public ICommand ChooseNextCharacterCommand { get; }

    public ICommand UseStraightChainCommand { get; }

    public ICommand UseBranchingChainCommand { get; }

    public ICommand WizardBackCommand { get; }

    public ICommand FinishRouteCommand { get; }

    public ICommand SelectRouteCommand { get; }

    public ICommand ToggleAdvancedGraphCommand { get; }

    public ICommand EditSelectedNodeCommand { get; }

    public ICommand SetSelectedAsStartCommand { get; }

    public ICommand UseSelectedAsSourceCommand { get; }

    public ICommand UseSelectedAsResultCommand { get; }

    public ICommand ContinueFromResultCommand { get; }

    public ICommand StartBranchCommand { get; }

    public ICommand ConnectCommand { get; }

    public ICommand PickSupportCharacterCommand { get; }

    public ICommand DeleteNodeCommand { get; }

    public ICommand DeleteEdgeCommand { get; }

    public ICommand DuplicateEdgeCommand { get; }

    public ICommand ReverseEdgeCommand { get; }

    public ICommand AddRevertToBaseCommand { get; }

    public ICommand UndoCommand { get; }

    public ICommand RestoreBaselineCommand { get; }

    public ICommand AutoLayoutCommand { get; }

    public ICommand ValidateCommand { get; }

    public ICommand PreviewCommand { get; }

    public ICommand ImportCommand { get; }

    public ICommand NewGraphCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public TransformationGraphWorkspaceViewModel(ITransformationGraphService service, IJsonDocumentService documents, IProjectDialogService dialogs, Func<CharacterRecord?> pickCharacter, Func<IReadOnlyList<CharacterRecord>>? catalogProvider = null)
    {
        TransformationGraphWorkspaceViewModel transformationGraphWorkspaceViewModel = this;
        this.service = service ?? throw new ArgumentNullException("service");
        this.documents = documents ?? throw new ArgumentNullException("documents");
        this.dialogs = dialogs ?? throw new ArgumentNullException("dialogs");
        this.pickCharacter = pickCharacter ?? throw new ArgumentNullException("pickCharacter");
        this.catalogProvider = catalogProvider ?? ((Func<IReadOnlyList<CharacterRecord>>)(() => Array.Empty<CharacterRecord>()));
        graph = service.Create();
        AddNodeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.AddNode();
        });
        ChooseStartingCharacterCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ChooseStartingCharacter();
        });
        ChooseNextCharacterCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ChooseNextCharacter();
        }, (object? _) => transformationGraphWorkspaceViewModel.ConnectionSource != null);
        UseStraightChainCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ChooseChainShape(branching: false);
        });
        UseBranchingChainCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ChooseChainShape(branching: true);
        });
        WizardBackCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.SetWizardStep(Math.Max(1, transformationGraphWorkspaceViewModel.wizardStep - 1));
        }, (object? _) => transformationGraphWorkspaceViewModel.wizardStep > 1);
        FinishRouteCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.FinishRoute();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null);
        SelectRouteCommand = new RelayCommand(delegate (object? parameter)
        {
            TransformationGraphEdge? edge = parameter switch
            {
                ChainRouteSummary summary => summary.Edge,
                TransformationGraphEdge value => value,
                _ => null
            };
            if (edge != null)
            {
                transformationGraphWorkspaceViewModel.SelectRoute(edge);
                transformationGraphWorkspaceViewModel.SetWizardStep(4);
            }
        }, (object? parameter) => parameter is ChainRouteSummary or TransformationGraphEdge);
        ToggleAdvancedGraphCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ShowAdvancedGraph = !transformationGraphWorkspaceViewModel.ShowAdvancedGraph;
        });
        EditSelectedNodeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.EditSelectedNode();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null);
        SetSelectedAsStartCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.SetSelectedAsStart();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null && transformationGraphWorkspaceViewModel.SelectedNode != transformationGraphWorkspaceViewModel.StartingNode);
        UseSelectedAsSourceCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.UseSelectedAsSource();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null);
        UseSelectedAsResultCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.UseSelectedAsResult();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null);
        ContinueFromResultCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ContinueFromResult();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null && !transformationGraphWorkspaceViewModel.SelectedEdge.IsRevert);
        StartBranchCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.StartBranch();
        }, (object? _) => transformationGraphWorkspaceViewModel.StartingNode != null);
        ConnectCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ConnectSelected();
        }, (object? _) => transformationGraphWorkspaceViewModel.ConnectionSource != null && transformationGraphWorkspaceViewModel.ConnectionResult != null && transformationGraphWorkspaceViewModel.ConnectionSource != transformationGraphWorkspaceViewModel.ConnectionResult);
        PickSupportCharacterCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.PickSupportCharacter();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null);
        DeleteNodeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.DeleteNode();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null);
        DeleteEdgeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.DeleteEdge();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null);
        DuplicateEdgeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.DuplicateEdge();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null);
        ReverseEdgeCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.ReverseEdge();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedEdge != null);
        AddRevertToBaseCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.AddRevertToBase();
        }, (object? _) => transformationGraphWorkspaceViewModel.SelectedNode != null && transformationGraphWorkspaceViewModel.RevertTargetNode != null && !transformationGraphWorkspaceViewModel.SelectedNode.Id.Equals(transformationGraphWorkspaceViewModel.RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase));
        UndoCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.Undo();
        }, (object? _) => transformationGraphWorkspaceViewModel.undoStates.Count > 0);
        RestoreBaselineCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.RestoreBaseline();
        }, (object? _) => (object)transformationGraphWorkspaceViewModel.baselineState != null);
        AutoLayoutCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.AutoLayout();
        });
        ValidateCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.Validate();
        });
        PreviewCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.Generate();
        });
        ImportCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.Import();
        });
        NewGraphCommand = new RelayCommand(delegate
        {
            transformationGraphWorkspaceViewModel.SetGraph(service.Create(), "Started a new in-memory transformation graph.");
            transformationGraphWorkspaceViewModel.SetWizardStep(1);
        });
        RefreshCollections();
        baselineState = CreateState("initial graph");
        NotifyCommands();
    }

    public TransformationGraphPreview Generate()
    {
        TransformationGraphPreview transformationGraphPreview = service.Generate(graph);
        PreviewText = transformationGraphPreview.FormattedJson;
        Replace(Findings, transformationGraphPreview.Findings);
        Status = (transformationGraphPreview.IsValid ? $"Generated {transformationGraphPreview.BuilderPreview.Entries.Count} edge entries; {transformationGraphPreview.Changes.Count} changes are listed." : "The graph preview contains blocking errors. Review validation findings.");
        return transformationGraphPreview;
    }

    public void SetSlotRecommendation(TransformationGraphEdge edge, SlotRecommendationResult recommendation)
    {
        edge.SlotRecommendation = recommendation;
        if (!recommendation.RequestedIsOccupied)
        {
            edge.ConflictOverrideApproved = false;
        }
        OnPropertyChanged("SelectedEdgeHasKnownConflict");
        OnPropertyChanged("SelectedEdgeConflictOverrideApproved");
        RefreshDerivedState();
        VisualRevision = Guid.NewGuid();
    }

    public void CaptureUndoState(string description)
    {
        undoStates.Add(CreateState(description));
        if (undoStates.Count > 50)
        {
            undoStates.RemoveAt(0);
        }
        OnPropertyChanged("UndoLabel");
        NotifyCommands();
    }

    public void NotifySelectedEdgeChanged()
    {
        if (SelectedEdge != null)
        {
            SelectedEdge.IsDirty = true;
            SelectedEdge.ConflictOverrideApproved = false;
            if (!SelectedEdgeHasUnsupportedSlot)
            {
                SelectedEdge.ExperimentalSlotConfirmed = false;
            }
            OnPropertyChanged("SelectedEdgeHasUnsupportedSlot");
            OnPropertyChanged("SelectedSlotStatus");
            OnPropertyChanged("SelectedEdgeConflictOverrideApproved");
            RefreshDerivedState();
            VisualRevision = Guid.NewGuid();
            Status = "Updated " + SelectedEdge.EntryName + ". Use Undo if the change was accidental.";
        }
    }

    public TransformationGraphEdge ConnectNodes(TransformationGraphNode source, TransformationGraphNode result)
    {
        ArgumentNullException.ThrowIfNull(source, "source");
        ArgumentNullException.ThrowIfNull(result, "result");
        TransformationGraphEdge? existing = FindConnection(source, result);
        if (existing != null)
        {
            SelectRoute(existing);
            Status = $"Opened the existing route from {source.Character.Name} to {result.Character.Name}.";
            return existing;
        }
        CaptureUndoState("connection");
        TransformationGraphEdge? previousChoice = graph.Edges.LastOrDefault(item =>
            !item.IsRemoved
            && !item.IsRevert
            && item.SourceNodeId.Equals(source.Id, StringComparison.OrdinalIgnoreCase)
            && string.IsNullOrWhiteSpace(item.SupportCharacterId));
        SelectedEdge = service.Connect(graph, source.Id, result.Id);
        if (previousChoice != null)
        {
            SelectedEdge.Panel = previousChoice.Panel;
            SelectedEdge.Slot = previousChoice.Slot is >= 0 and <= 3
                ? (previousChoice.Slot + 1) % 4
                : 0;
        }
        RefreshCollections();
        SelectedNode = result;
        RevertTargetNode = source;
        SetConnectionPair(source, result);
        SetWizardStep(4);
        Status = $"Created {source.Character.Name} → {result.Character.Name}. The starting character remains {StartingNode?.Character.Name}; use Continue from result only when the next route should begin at {result.Character.Name}.";
        return SelectedEdge;
    }

    public void BeginWithCharacter(CharacterRecord character)
    {
        ArgumentNullException.ThrowIfNull(character, "character");
        bool isNew = graph.Nodes.All(item => !item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase));
        if (isNew)
        {
            CaptureUndoState("added starting character");
        }
        TransformationGraphNode node = service.AddNode(graph, character, 60 + Nodes.Count * 40, 60 + Nodes.Count * 30);
        RefreshCollections();
        StartingNode = node;
        SelectedNode = node;
        SelectedEdge = null;
        ConnectionSource = node;
        ConnectionResult = null;
        SetWizardStep(2);
        Status = $"Pinned {character.Name} as the chain start. Choose whether this build is a straight line or has branches.";
    }

    public bool ImportFromPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }
        try
        {
            string fullPath = Path.GetFullPath(path);
            SparkForgeJsonDocument document = documents.Load(File.ReadAllBytes(fullPath));
            return ImportFromDocument(document, fullPath);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonDocumentFormatException) ? 1 : 0) != 0)
        {
            dialogs.ShowError("Import failed", ex.Message);
            return false;
        }
    }

    public bool ImportFromDocument(SparkForgeJsonDocument document, string sourcePath)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath);
        try
        {
            string fullPath = Path.GetFullPath(sourcePath);
            TransformationGraphDocument imported = service.Import(document, fullPath, catalogProvider());
            bool fusionStyle = imported.Edges.Any(item => !item.IsRemoved && !string.IsNullOrWhiteSpace(item.SupportCharacterId));
            SetGraph(
                imported,
                "Imported " + Path.GetFileName(fullPath) + " read-only. " +
                (fusionStyle
                    ? "Fusion participant routes are editable together; every unrelated or unknown entry remains preserved."
                    : "Recognized transformations are editable; every unrelated or unknown entry remains preserved."));
            SetWizardStep(Edges.Count == 0 ? (Nodes.Count == 0 ? 1 : 2) : 5);
            return true;
        }
        catch (Exception ex) when (ex is ArgumentException or JsonDocumentFormatException)
        {
            dialogs.ShowError("Import failed", ex.Message);
            return false;
        }
    }

    private void ChooseStartingCharacter()
    {
        CharacterRecord character = pickCharacter();
        if ((object)character != null)
        {
            BeginWithCharacter(character);
        }
    }

    private void ChooseNextCharacter()
    {
        if (ConnectionSource == null)
        {
            Status = "Choose the chain start or a branch source first.";
            return;
        }
        CharacterRecord character = pickCharacter();
        if ((object)character == null)
        {
            return;
        }
        bool isNew = graph.Nodes.All(item => !item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase));
        if (isNew)
        {
            CaptureUndoState("added next character");
        }
        TransformationGraphNode node = service.AddNode(graph, character, 60 + Nodes.Count * 40, 60 + Nodes.Count * 30);
        RefreshCollections();
        SelectedNode = node;
        ConnectionResult = node;
        Status = $"Ready to connect {ConnectionSource.Character.Name} to {node.Character.Name}. Review the pair, then create this route.";
    }

    private void ChooseChainShape(bool branching)
    {
        IsBranching = branching;
        SetWizardStep(3);
        Status = branching
            ? "Branching enabled. Complete one route at a time; after each route you can continue forward or return to the pinned start for another branch."
            : "Straight-line mode selected. After each route SparkForge will offer to continue from its result.";
    }

    private void FinishRoute()
    {
        if (SelectedEdge == null)
        {
            Status = "Create or select a route before continuing.";
            return;
        }
        Validate();
        if (SelectedEdge.SlotRecommendation?.RequestedIsOccupied == true && !SelectedEdge.ConflictOverrideApproved)
        {
            Status = "This route conflicts with an indexed or in-progress route. Apply the smart fix, choose another panel/slot, or explicitly acknowledge the warning before continuing.";
            return;
        }
        if (SelectedEdge.Slot is < 0 or > 3 && !SelectedEdge.ExperimentalSlotConfirmed)
        {
            Status = "This route has an invalid or unsupported slot. Choose Slot 0–3 before continuing.";
            return;
        }
        SetWizardStep(5);
        Status = $"Saved the in-memory route {SelectedRouteTitle}. Nothing was written to disk.";
    }

    private void SetWizardStep(int value)
    {
        wizardStep = Math.Clamp(value, 1, 5);
        OnPropertyChanged("WizardStep");
        OnPropertyChanged("IsWizardStep1");
        OnPropertyChanged("IsWizardStep2");
        OnPropertyChanged("IsWizardStep3");
        OnPropertyChanged("IsWizardStep4");
        OnPropertyChanged("IsWizardStep5");
        OnPropertyChanged("WizardProgressLabel");
        NotifyCommands();
    }

    private string WizardStepName()
    {
        return wizardStep switch
        {
            1 => "Start new or import",
            2 => "Choose chain shape",
            3 => "Connect characters",
            4 => "Review route options",
            _ => "Review chain and continue"
        };
    }

    private void AddNode()
    {
        CharacterRecord character = pickCharacter();
        if ((object)character == null)
        {
            return;
        }
        bool flag = graph.Nodes.Any((TransformationGraphNode item) => item.Id.Equals(character.Id, StringComparison.OrdinalIgnoreCase));
        TransformationGraphNode transformationGraphNode = RevertTargetNode;
        CaptureUndoState("added character");
        SelectedNode = service.AddNode(graph, character, 60 + Nodes.Count * 40, 60 + Nodes.Count * 30);
        if (StartingNode == null)
        {
            StartingNode = SelectedNode;
        }
        if (!flag && AddRevertForNewNodes && transformationGraphNode != null && !transformationGraphNode.Id.Equals(SelectedNode.Id, StringComparison.OrdinalIgnoreCase))
        {
            service.AddRevertToBase(graph, SelectedNode.Id, transformationGraphNode.Id);
        }
        RefreshCollections();
        if (ConnectionSource == null)
        {
            TransformationGraphNode transformationGraphNode2 = (ConnectionSource = SelectedNode);
        }
        if (ConnectionResult == null)
        {
            TransformationGraphNode transformationGraphNode2 = (ConnectionResult = Nodes.FirstOrDefault((TransformationGraphNode item) => item != ConnectionSource));
        }
        Status = ((AddRevertForNewNodes && !flag && transformationGraphNode != null) ? $"Added {character.Name} ({character.Id}) with an individual revert footnote to {transformationGraphNode.Character.Name}." : $"Added {character.Name} ({character.Id}).");
    }

    private void EditSelectedNode()
    {
        if (SelectedNode == null)
        {
            return;
        }
        CharacterRecord characterRecord = pickCharacter();
        if ((object)characterRecord == null)
        {
            return;
        }
        try
        {
            CaptureUndoState("edited linked character");
            string name = SelectedNode.Character.Name;
            SelectedNode = service.ReplaceNodeCharacter(graph, SelectedNode.Id, characterRecord);
            RefreshCollections();
            Status = $"Replaced {name} with {characterRecord.Name}; every linked route now follows {characterRecord.Id}.";
        }
        catch (InvalidOperationException ex)
        {
            if (undoStates.Count > 0)
            {
                undoStates.RemoveAt(undoStates.Count - 1);
                OnPropertyChanged("UndoLabel");
            }
            dialogs.ShowError("Character already present", ex.Message);
            NotifyCommands();
        }
    }

    private void ConnectSelected()
    {
        if (ConnectionSource != null && ConnectionResult != null && ConnectionSource != ConnectionResult)
        {
            TransformationGraphEdge? existing = FindConnection(ConnectionSource, ConnectionResult);
            if (existing != null)
            {
                SelectRoute(existing);
                Status = $"Opened the existing {ConnectionSource.Character.Name} → {ConnectionResult.Character.Name} route. No duplicate was created.";
                return;
            }
            CaptureUndoState("connection");
            TransformationGraphNode transformationGraphNode = ConnectionSource;
            TransformationGraphNode transformationGraphNode2 = ConnectionResult;
            SelectedEdge = service.Connect(graph, transformationGraphNode.Id, transformationGraphNode2.Id);
            RefreshCollections();
            SelectedNode = transformationGraphNode2;
            RevertTargetNode = transformationGraphNode;
            SetConnectionPair(transformationGraphNode, transformationGraphNode2);
            SetWizardStep(4);
            Status = $"Created {transformationGraphNode.Character.Name} → {transformationGraphNode2.Character.Name}. The route editor now belongs to this line only.";
            return;
        }
        Status = "Choose both a source and a result. SparkForge will not guess which branch you intended.";
    }

    public void SelectRoute(TransformationGraphEdge? edge)
    {
        SelectedEdge = edge;
        if (edge == null)
        {
            return;
        }
        TransformationGraphNode? source = FindNode(edge.SourceNodeId);
        TransformationGraphNode? result = FindNode(edge.ResultNodeId);
        if (source != null && result != null)
        {
            SetConnectionPair(source, result);
            SelectedNode = result;
            RevertTargetNode = source;
            Status = $"Editing {source.Character.Name} → {result.Character.Name}. Every option on the right applies to this route only.";
        }
    }

    private void SetSelectedAsStart()
    {
        if (SelectedNode == null)
        {
            return;
        }
        StartingNode = SelectedNode;
        ConnectionSource = SelectedNode;
        ConnectionResult = null;
        SelectedEdge = null;
        Status = $"Pinned {SelectedNode.Character.Name} as the chain start. Existing routes were not changed.";
    }

    private void UseSelectedAsSource()
    {
        if (SelectedNode == null)
        {
            return;
        }
        ConnectionSource = SelectedNode;
        if (ConnectionResult == SelectedNode)
        {
            ConnectionResult = null;
        }
        Status = $"The next route will start at {SelectedNode.Character.Name}. Choose its result, then create the route.";
    }

    private void UseSelectedAsResult()
    {
        if (SelectedNode == null)
        {
            return;
        }
        ConnectionResult = SelectedNode;
        if (ConnectionSource == SelectedNode)
        {
            ConnectionSource = null;
        }
        ResolveConnectionSelection();
    }

    private void ContinueFromResult()
    {
        TransformationGraphNode? result = FindNode(SelectedEdge?.ResultNodeId);
        if (result == null)
        {
            return;
        }
        ConnectionSource = result;
        ConnectionResult = null;
        SelectedNode = result;
        SelectedEdge = null;
        SetWizardStep(3);
        Status = $"Ready for the next link from {result.Character.Name}. The pinned chain start remains {StartingNode?.Character.Name}.";
    }

    private void StartBranch()
    {
        if (StartingNode == null)
        {
            return;
        }
        ConnectionSource = StartingNode;
        ConnectionResult = null;
        SelectedNode = StartingNode;
        SelectedEdge = null;
        SetWizardStep(3);
        Status = $"Ready to add another branch from the pinned start, {StartingNode.Character.Name}.";
    }

    private void PickSupportCharacter()
    {
        if (SelectedEdge != null)
        {
            CharacterRecord characterRecord = pickCharacter();
            if ((object)characterRecord != null)
            {
                CaptureUndoState("support character");
                SelectedEdge.SupportCharacterId = characterRecord.Id;
                SelectedEdge.IsDirty = true;
                OnPropertyChanged("SelectedSupportCharacter");
                OnPropertyChanged("Edges");
                Status = $"Support character set to {characterRecord.Name} ({characterRecord.Id}).";
            }
        }
    }

    private void DeleteNode()
    {
        if (SelectedNode != null && graph.Edges.All((TransformationGraphEdge item) => item.IsRemoved || (!item.SourceNodeId.Equals(SelectedNode.Id, StringComparison.OrdinalIgnoreCase) && !item.ResultNodeId.Equals(SelectedNode.Id, StringComparison.OrdinalIgnoreCase))))
        {
            CaptureUndoState("deleted character");
            service.DeleteUnusedNode(graph, SelectedNode.Id);
            SelectedNode = null;
            RefreshCollections();
            Status = "Deleted the unused node.";
        }
        else
        {
            Status = "Only unused nodes can be deleted. Delete connected edges first.";
        }
    }

    private void DeleteEdge()
    {
        if (SelectedEdge != null)
        {
            CaptureUndoState("deleted route");
            service.DeleteEdge(graph, SelectedEdge.Id);
            SelectedEdge = null;
            RefreshCollections();
            Status = "Removed the edge from the generated preview; imported source data remains untouched until export.";
        }
    }

    private void DuplicateEdge()
    {
        if (SelectedEdge != null)
        {
            CaptureUndoState("duplicated route");
            SelectedEdge = service.DuplicateEdge(graph, SelectedEdge.Id);
            RefreshCollections();
            Validate();
        }
    }

    private void ReverseEdge()
    {
        if (SelectedEdge != null)
        {
            CaptureUndoState("reverse route");
            SelectedEdge = service.ReverseEdge(graph, SelectedEdge.Id);
            RefreshCollections();
            Status = "Added a reverse edge. It remains optional and editable.";
        }
    }

    private void AddRevertToBase()
    {
        if (SelectedNode != null && RevertTargetNode != null && !SelectedNode.Id.Equals(RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase))
        {
            if (graph.Edges.Any((TransformationGraphEdge item) => !item.IsRemoved && item.IsRevert && item.SourceNodeId.Equals(SelectedNode.Id, StringComparison.OrdinalIgnoreCase) && item.ResultNodeId.Equals(RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase)))
            {
                Status = SelectedNode.Character.Name + " already has a revert footnote to " + RevertTargetNode.Character.Name + ".";
                return;
            }
            CaptureUndoState("revert footnote");
            string name = SelectedNode.Character.Name;
            string name2 = RevertTargetNode.Character.Name;
            SelectedEdge = service.AddRevertToBase(graph, SelectedNode.Id, RevertTargetNode.Id);
            RefreshCollections();
            Status = $"Added an optional revert footnote from {name} to {name2}. It does not change the main chain hierarchy.";
        }
    }

    private void SuggestRevertTarget(TransformationGraphNode? node)
    {
        if (node == null)
        {
            return;
        }
        string predecessorId = graph.Edges.LastOrDefault((TransformationGraphEdge edge) => !edge.IsRemoved && !edge.IsRevert && edge.ResultNodeId.Equals(node.Id, StringComparison.OrdinalIgnoreCase))?.SourceNodeId;
        TransformationGraphNode transformationGraphNode = ((predecessorId == null) ? null : graph.Nodes.FirstOrDefault((TransformationGraphNode candidate) => candidate.Id.Equals(predecessorId, StringComparison.OrdinalIgnoreCase)));
        if (transformationGraphNode != null)
        {
            RevertTargetNode = transformationGraphNode;
            return;
        }
        TransformationGraphNode? transformationGraphNode2 = RevertTargetNode;
        if (transformationGraphNode2 != null && transformationGraphNode2.Id.Equals(node.Id, StringComparison.OrdinalIgnoreCase))
        {
            RevertTargetNode = null;
        }
    }

    private void AutoLayout()
    {
        CaptureUndoState("arranged graph");
        service.AutoLayout(graph);
        RefreshCollections();
        Status = "Applied a left-to-right graph layout immediately. Revert footnotes were kept out of the main hierarchy.";
    }

    private void Undo()
    {
        if (undoStates.Count != 0)
        {
            List<GraphUndoState> list = undoStates;
            GraphUndoState graphUndoState = list[list.Count - 1];
            undoStates.RemoveAt(undoStates.Count - 1);
            RestoreState(graphUndoState);
            Status = "Undid " + graphUndoState.Description + ".";
            OnPropertyChanged("UndoLabel");
            NotifyCommands();
        }
    }

    private void RestoreBaseline()
    {
        if ((object)baselineState != null)
        {
            CaptureUndoState("baseline restore");
            RestoreState(baselineState);
            Status = "Restored the graph to its last import or new-graph baseline. Disk files were not changed.";
        }
    }

    private void Validate()
    {
        IReadOnlyList<GraphValidationFinding> readOnlyList = service.Validate(graph);
        Replace(Findings, readOnlyList);
        Status = ((readOnlyList.Count == 0) ? "Graph validation found no known issues." : $"Graph validation found {readOnlyList.Count} item(s).");
    }

    private void Import()
    {
        string text = dialogs.PickOpenJson(null);
        if (text == null)
        {
            return;
        }
        ImportFromPath(text);
    }

    private void SetGraph(TransformationGraphDocument value, string message)
    {
        graph = value;
        OnPropertyChanged("Graph");
        OnPropertyChanged("HasImportedSource");
        OnPropertyChanged("ImportedSourceLabel");
        SelectedNode = null;
        SelectedEdge = null;
        ConnectionSource = null;
        ConnectionResult = null;
        RevertTargetNode = null;
        RefreshCollections();
        StartingNode = InferStartingNode();
        Validate();
        undoStates.Clear();
        baselineState = CreateState("graph baseline");
        OnPropertyChanged("UndoLabel");
        NotifyCommands();
        Status = message;
    }

    private void RefreshCollections()
    {
        Replace(Nodes, graph.Nodes);
        Replace(Edges, graph.Edges.Where((TransformationGraphEdge item) => !item.IsRemoved));
        Replace(UnmappedEntries, graph.UnmappedEntries);
        if (ConnectionSource != null)
        {
            ConnectionSource = Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(ConnectionSource.Id, StringComparison.OrdinalIgnoreCase));
        }
        if (ConnectionResult != null)
        {
            ConnectionResult = Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(ConnectionResult.Id, StringComparison.OrdinalIgnoreCase));
        }
        if (RevertTargetNode != null)
        {
            RevertTargetNode = Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(RevertTargetNode.Id, StringComparison.OrdinalIgnoreCase));
        }
        if (StartingNode != null)
        {
            StartingNode = Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(StartingNode.Id, StringComparison.OrdinalIgnoreCase));
        }
        StartingNode ??= InferStartingNode();
        if (ConnectionSource == null)
        {
            TransformationGraphNode transformationGraphNode = (ConnectionSource = Nodes.FirstOrDefault());
        }
        if (ConnectionResult == null)
        {
            TransformationGraphNode transformationGraphNode = (ConnectionResult = Nodes.FirstOrDefault((TransformationGraphNode item) => item != ConnectionSource));
        }
        RefreshDerivedState();
        VisualRevision = Guid.NewGuid();
        OnPropertyChanged("Graph");
        NotifyCommands();
    }

    private void RefreshDerivedState()
    {
        string? selectedTerminalId = SelectedTerminalNode?.Id;
        ChainRouteSummary[] summaries = Edges
            .Where(item => !item.IsRemoved)
            .Select(edge =>
            {
                TransformationGraphNode? source = FindNode(edge.SourceNodeId);
                TransformationGraphNode? result = FindNode(edge.ResultNodeId);
                bool localConflict = !edge.IsRevert
                    && edge.Slot is >= 0 and <= 3
                    && Edges.Any(other =>
                        other.Id != edge.Id
                        && !other.IsRemoved
                        && !other.IsRevert
                        && other.SourceNodeId.Equals(edge.SourceNodeId, StringComparison.OrdinalIgnoreCase)
                        && string.Equals(other.SupportCharacterId, edge.SupportCharacterId, StringComparison.OrdinalIgnoreCase)
                        && other.Panel == edge.Panel
                        && other.Slot == edge.Slot);
                bool unsupported = edge.Slot is < 0 or > 3;
                bool indexedConflict = edge.SlotRecommendation?.RequestedIsOccupied == true;
                bool conflict = localConflict || unsupported || (indexedConflict && !edge.ConflictOverrideApproved);
                string conflictText = unsupported
                    ? "Invalid or unsupported slot"
                    : localConflict
                        ? "Conflicts with another route in this chain"
                        : indexedConflict
                            ? edge.ConflictOverrideApproved
                                ? "Indexed warning acknowledged"
                                : "Conflicts with an indexed JSON route"
                            : "No known conflict";
                return new ChainRouteSummary(
                    edge,
                    source?.Character.Name ?? edge.SourceNodeId,
                    result?.Character.Name ?? edge.ResultNodeId,
                    conflict,
                    conflictText);
            })
            .ToArray();
        Replace(RouteSummaries, summaries);

        HashSet<string> hasForwardResult = Edges
            .Where(edge => !edge.IsRemoved && !edge.IsRevert)
            .Select(edge => edge.SourceNodeId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        Replace(TerminalNodes, Nodes.Where(node => !hasForwardResult.Contains(node.Id)));
        SelectedTerminalNode = TerminalNodes.FirstOrDefault(node => node.Id.Equals(selectedTerminalId, StringComparison.OrdinalIgnoreCase))
            ?? TerminalNodes.FirstOrDefault();

        OnPropertyChanged("HasRoutes");
        OnPropertyChanged("HasBlockingRouteConflict");
        OnPropertyChanged("LiveConflictSummary");
        OnPropertyChanged("IsFusionStyle");
        OnPropertyChanged("WizardTitle");
        OnPropertyChanged("WizardDescription");
        OnPropertyChanged("ImportedSourceLabel");
    }

    private void NotifyCommands()
    {
        foreach (RelayCommand item in new ICommand[18] { ConnectCommand, PickSupportCharacterCommand, DeleteNodeCommand, DeleteEdgeCommand, DuplicateEdgeCommand, ReverseEdgeCommand, AddRevertToBaseCommand, EditSelectedNodeCommand, SetSelectedAsStartCommand, UseSelectedAsSourceCommand, UseSelectedAsResultCommand, ContinueFromResultCommand, StartBranchCommand, UndoCommand, RestoreBaselineCommand, ChooseNextCharacterCommand, WizardBackCommand, FinishRouteCommand }.OfType<RelayCommand>())
        {
            item.NotifyCanExecuteChanged();
        }
    }

    private void ResolveConnectionSelection()
    {
        OnPropertyChanged("ConnectionActionLabel");
        if (syncingConnectionSelection || ConnectionSource == null || ConnectionResult == null || ConnectionSource == ConnectionResult)
        {
            return;
        }
        TransformationGraphEdge? existing = FindConnection(ConnectionSource, ConnectionResult);
        if (existing != null)
        {
            SelectedEdge = existing;
            Status = $"Existing route selected: {ConnectionSource.Character.Name} → {ConnectionResult.Character.Name}. Edit it on the right or choose a different pair.";
        }
        else
        {
            SelectedEdge = null;
            Status = $"New route draft: {ConnectionSource.Character.Name} → {ConnectionResult.Character.Name}. Choose Create this route when ready.";
        }
    }

    private void SetConnectionPair(TransformationGraphNode source, TransformationGraphNode result)
    {
        syncingConnectionSelection = true;
        try
        {
            ConnectionSource = source;
            ConnectionResult = result;
        }
        finally
        {
            syncingConnectionSelection = false;
        }
        OnPropertyChanged("ConnectionActionLabel");
    }

    private TransformationGraphEdge? FindConnection(TransformationGraphNode source, TransformationGraphNode result)
    {
        return Edges.FirstOrDefault((TransformationGraphEdge item) =>
            !item.IsRemoved &&
            !item.IsRevert &&
            item.SourceNodeId.Equals(source.Id, StringComparison.OrdinalIgnoreCase) &&
            item.ResultNodeId.Equals(result.Id, StringComparison.OrdinalIgnoreCase));
    }

    private TransformationGraphNode? InferStartingNode()
    {
        return Nodes.FirstOrDefault(node => !Edges.Any(edge =>
                   !edge.IsRemoved &&
                   !edge.IsRevert &&
                   edge.ResultNodeId.Equals(node.Id, StringComparison.OrdinalIgnoreCase)))
               ?? Nodes.FirstOrDefault();
    }

    private static void Replace<T>(ObservableCollection<T> destination, IEnumerable<T> source)
    {
        destination.Clear();
        foreach (T item in source)
        {
            destination.Add(item);
        }
    }

    private GraphUndoState CreateState(string description)
    {
        return new GraphUndoState(CloneGraph(graph), SelectedNode?.Id, SelectedEdge?.Id, ConnectionSource?.Id, ConnectionResult?.Id, RevertTargetNode?.Id, StartingNode?.Id, description);
    }

    private void RestoreState(GraphUndoState state)
    {
        graph = CloneGraph(state.Graph);
        OnPropertyChanged("Graph");
        selectedNode = null;
        selectedEdge = null;
        connectionSource = null;
        connectionResult = null;
        revertTargetNode = null;
        RefreshCollections();
        SelectedNode = FindNode(state.SelectedNodeId);
        SelectedEdge = (string.IsNullOrWhiteSpace(state.SelectedEdgeId) ? null : Edges.FirstOrDefault((TransformationGraphEdge item) => item.Id == state.SelectedEdgeId));
        ConnectionSource = FindNode(state.ConnectionSourceId) ?? Nodes.FirstOrDefault();
        ConnectionResult = FindNode(state.ConnectionResultId) ?? Nodes.FirstOrDefault((TransformationGraphNode item) => item != ConnectionSource);
        RevertTargetNode = FindNode(state.RevertTargetNodeId);
        StartingNode = FindNode(state.StartingNodeId) ?? InferStartingNode();
        Validate();
        VisualRevision = Guid.NewGuid();
    }

    private TransformationGraphNode? FindNode(string? id)
    {
        if (!string.IsNullOrWhiteSpace(id))
        {
            return Nodes.FirstOrDefault((TransformationGraphNode item) => item.Id.Equals(id, StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }

    private static TransformationGraphDocument CloneGraph(TransformationGraphDocument source)
    {
        TransformationGraphDocument transformationGraphDocument = new TransformationGraphDocument(source.SourceDocument, source.SourcePath, source.OriginalSourceJson);
        transformationGraphDocument.Nodes.AddRange(source.Nodes.Select((TransformationGraphNode item) => new TransformationGraphNode(item.Id, item.Character, item.X, item.Y)));
        transformationGraphDocument.Edges.AddRange(source.Edges.Select(CloneEdge));
        transformationGraphDocument.UnmappedEntries.AddRange(source.UnmappedEntries.Select((UnmappedGraphEntry item) => new UnmappedGraphEntry(item.GroupName, item.EntryName, item.Value?.DeepClone(), item.Status, item.Reason)));
        return transformationGraphDocument;
    }

    private static TransformationGraphEdge CloneEdge(TransformationGraphEdge item)
    {
        return new TransformationGraphEdge
        {
            Id = item.Id,
            SourceNodeId = item.SourceNodeId,
            ResultNodeId = item.ResultNodeId,
            SupportCharacterId = item.SupportCharacterId,
            Panel = item.Panel,
            Slot = item.Slot,
            AnimationSelection = item.AnimationSelection,
            DonorPart1 = item.DonorPart1,
            DonorPart2 = item.DonorPart2,
            OverwriteSlot = item.OverwriteSlot,
            BlastStockCost = item.BlastStockCost,
            HpRecovery = item.HpRecovery,
            AddTransformation = item.AddTransformation,
            KeepCostume = item.KeepCostume,
            GroupName = item.GroupName,
            EntryName = item.EntryName,
            OriginalPath = item.OriginalPath,
            OriginalGroupName = item.OriginalGroupName,
            OriginalEntryName = item.OriginalEntryName,
            OriginalValue = ((item.OriginalValue == null) ? null : ((JsonObject)item.OriginalValue.DeepClone())),
            UnknownPreservedFields = (JsonObject)item.UnknownPreservedFields.DeepClone(),
            MappingStatus = item.MappingStatus,
            MappingWarnings = item.MappingWarnings.ToArray(),
            IsRemoved = item.IsRemoved,
            IsDirty = item.IsDirty,
            SlotRecommendation = item.SlotRecommendation,
            ExperimentalSlotConfirmed = item.ExperimentalSlotConfirmed,
            ConflictOverrideApproved = item.ConflictOverrideApproved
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

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
