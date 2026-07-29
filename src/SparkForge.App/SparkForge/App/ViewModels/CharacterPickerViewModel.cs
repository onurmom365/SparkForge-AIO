using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using SparkForge.App.Commands;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.App.ViewModels;

public sealed class CharacterPickerViewModel : INotifyPropertyChanged
{
    private readonly ICharacterCatalogService catalogService;

    private readonly ICharacterPortraitService portraitService;

    private readonly CharacterCatalogSnapshot catalog;

    private readonly SparkForgeSettings settings;

    private readonly Action<bool>? hiddenPreferenceChanged;

    private string searchText = string.Empty;

    private CharacterRecord? selectedCharacter;

    private string manualId = string.Empty;

    private string manualName = string.Empty;

    private string portraitPath = string.Empty;

    private string portraitSource = "No icon";

    private bool includeVanilla = true;

    private bool includeModded = true;

    private bool includeDlc = true;

    private bool includeHidden;

    private bool includeChrono = true;

    private string selectedSortField = "Name";

    private bool sortDescending;

    public ObservableCollection<CharacterRecord> Results { get; } = new ObservableCollection<CharacterRecord>();

    public ObservableCollection<CharacterRecord> Recent { get; }

    public ICommand UseManualCommand { get; }

    public ICommand ClearSearchCommand { get; }

    public ICommand ToggleSortDirectionCommand { get; }

    public IReadOnlyList<string> SortFields { get; } = new[] { "Name", "Character ID", "Roster type" };

    public string SearchText
    {
        get
        {
            return searchText;
        }
        set
        {
            if (SetField(ref searchText, value ?? string.Empty, "SearchText"))
            {
                Filter();
            }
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
                OnPropertyChanged("FallbackInitials");
                _ = ResolvePortraitAsync(value);
            }
        }
    }

    public string ManualId
    {
        get
        {
            return manualId;
        }
        set
        {
            if (SetField(ref manualId, value ?? string.Empty, "ManualId"))
            {
                ((RelayCommand)UseManualCommand).NotifyCanExecuteChanged();
            }
        }
    }

    public string ManualName
    {
        get
        {
            return manualName;
        }
        set
        {
            SetField(ref manualName, value ?? string.Empty, "ManualName");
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

    public string PortraitSource
    {
        get
        {
            return portraitSource;
        }
        private set
        {
            SetField(ref portraitSource, value, "PortraitSource");
        }
    }

    public string FallbackInitials => string.Concat(from item in (SelectedCharacter?.Name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2)
                                                    select char.ToUpperInvariant(item[0]));

    public bool IncludeVanilla
    {
        get
        {
            return includeVanilla;
        }
        set
        {
            if (SetField(ref includeVanilla, value, "IncludeVanilla"))
            {
                Filter();
            }
        }
    }

    public bool IncludeModded
    {
        get
        {
            return includeModded;
        }
        set
        {
            if (SetField(ref includeModded, value, "IncludeModded"))
            {
                Filter();
            }
        }
    }

    public string SelectedSortField
    {
        get => selectedSortField;
        set
        {
            if (SetField(ref selectedSortField, value ?? "Name"))
            {
                Filter();
            }
        }
    }

    public bool SortDescending
    {
        get => sortDescending;
        private set
        {
            if (SetField(ref sortDescending, value))
            {
                OnPropertyChanged(nameof(SortDirectionLabel));
                OnPropertyChanged(nameof(SortDirectionGlyph));
                Filter();
            }
        }
    }

    public string SortDirectionLabel => SortDescending ? "Descending" : "Ascending";

    public string SortDirectionGlyph => SortDescending ? "↓" : "↑";

    public bool IncludeDlc
    {
        get
        {
            return includeDlc;
        }
        set
        {
            if (SetField(ref includeDlc, value, "IncludeDlc"))
            {
                Filter();
            }
        }
    }

    public bool IncludeHidden
    {
        get
        {
            return includeHidden;
        }
        set
        {
            if (SetField(ref includeHidden, value, "IncludeHidden"))
            {
                hiddenPreferenceChanged?.Invoke(value);
                Filter();
            }
        }
    }

    public bool IncludeChrono
    {
        get
        {
            return includeChrono;
        }
        set
        {
            if (SetField(ref includeChrono, value, "IncludeChrono"))
            {
                Filter();
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CharacterPickerViewModel(
        ICharacterCatalogService catalogService,
        ICharacterPortraitService portraitService,
        CharacterCatalogSnapshot catalog,
        SparkForgeSettings settings,
        IReadOnlyList<CharacterRecord> recent,
        CharacterRecord? current = null,
        Action<bool>? hiddenPreferenceChanged = null)
    {
        CharacterPickerViewModel characterPickerViewModel = this;
        this.catalogService = catalogService ?? throw new ArgumentNullException("catalogService");
        this.portraitService = portraitService ?? throw new ArgumentNullException("portraitService");
        this.catalog = catalog ?? throw new ArgumentNullException("catalog");
        this.settings = settings ?? throw new ArgumentNullException("settings");
        this.hiddenPreferenceChanged = hiddenPreferenceChanged;
        includeHidden = settings.ShowHiddenCharacters;
        Recent = new ObservableCollection<CharacterRecord>(recent.DistinctBy<CharacterRecord, string>((CharacterRecord item) => item.Id, StringComparer.OrdinalIgnoreCase));
        UseManualCommand = new RelayCommand(delegate
        {
            characterPickerViewModel.UseManual();
        }, (object? _) => !string.IsNullOrWhiteSpace(characterPickerViewModel.ManualId));
        ClearSearchCommand = new RelayCommand(delegate
        {
            SearchText = string.Empty;
        });
        ToggleSortDirectionCommand = new RelayCommand(delegate
        {
            SortDescending = !SortDescending;
        });
        Filter();
        SelectedCharacter = Results.FirstOrDefault((CharacterRecord item) => (object)current != null && item.Id.Equals(current.Id, StringComparison.OrdinalIgnoreCase)) ?? Results.FirstOrDefault();
    }

    public void SelectRecent(CharacterRecord character)
    {
        SelectedCharacter = character;
    }

    private void Filter()
    {
        string selectedId = SelectedCharacter?.Id;
        Results.Clear();
        IEnumerable<CharacterRecord> results = catalogService.Search(
                     catalog,
                     new CharacterSearchQuery(
                         SearchText,
                         IncludeVanilla: IncludeVanilla,
                         IncludeModded: IncludeModded,
                         IncludeHidden: IncludeHidden,
                         IncludeChrono: IncludeChrono,
                         MaximumResults: 1000,
                         IncludeDlc: IncludeDlc));
        results = (SelectedSortField, SortDescending) switch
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
            Results.Add(item);
        }
        SelectedCharacter = Results.FirstOrDefault((CharacterRecord item) => item.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase)) ?? Results.FirstOrDefault();
    }

    private void UseManual()
    {
        SelectedCharacter = catalogService.CreateManual(ManualId, ManualName);
    }

    private async Task ResolvePortraitAsync(CharacterRecord? character)
    {
        if ((object)character == null)
        {
            PortraitPath = string.Empty;
            PortraitSource = "No icon";
            return;
        }
        PortraitResolution portraitResolution = await portraitService.ResolveAsync(character, settings).ConfigureAwait(continueOnCapturedContext: true);
        if (!(SelectedCharacter?.Id != character.Id))
        {
            PortraitPath = portraitResolution.Selected?.Path ?? string.Empty;
            PortraitSource = SourceBadge(portraitResolution.Selected?.Source);
        }
    }

    private static string SourceBadge(string? source)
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
