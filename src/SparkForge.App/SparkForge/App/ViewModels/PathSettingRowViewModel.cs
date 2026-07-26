using System.ComponentModel;
using System.Runtime.CompilerServices;
using SparkForge.Core.Contracts;

namespace SparkForge.App.ViewModels;

public sealed class PathSettingRowViewModel : INotifyPropertyChanged
{
    private string manualPath = string.Empty;

    private string status = "Missing";

    private string detail = "Not configured.";

    public PathSettingKind Kind { get; }

    public string DisplayName { get; }

    public bool IsFile { get; }

    public string ManualPath
    {
        get
        {
            return manualPath;
        }
        set
        {
            manualPath = value ?? string.Empty;
            OnPropertyChanged("ManualPath");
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
            status = value;
            OnPropertyChanged("Status");
        }
    }

    public string Detail
    {
        get
        {
            return detail;
        }
        private set
        {
            detail = value;
            OnPropertyChanged("Detail");
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public PathSettingRowViewModel(PathSettingKind kind, string displayName, bool isFile)
    {
        Kind = kind;
        DisplayName = displayName;
        IsFile = isFile;
    }

    public void Apply(PathDetectionResult result)
    {
        if (result.Path != null)
        {
            ManualPath = result.Path;
        }
        string text;
        switch (result.State)
        {
            case PathDetectionState.DetectedAutomatically:
                text = "Detected automatically";
                break;
            case PathDetectionState.PreservedManual:
                text = "Found · manual preserved";
                break;
            case PathDetectionState.LivePath:
                text = "Found · Live path";
                break;
            case PathDetectionState.Missing:
                if (Kind != PathSettingKind.GameRoot)
                {
                    text = "Missing · Optional";
                    break;
                }
                goto default;
            case PathDetectionState.ReadOnly:
                text = "Read-only";
                break;
            default:
                text = result.State.ToString();
                break;
        }
        Status = text;
        Detail = result.Detail;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
