using System;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using SparkForge.Core.Contracts;

namespace SparkForge.App.ViewModels;

public sealed class CharacterSelectionCardViewModel : INotifyPropertyChanged
{
    private CharacterRecord? character;

    private string portraitPath = string.Empty;

    private string portraitSource = "No icon";

    private string role;

    public string Role
    {
        get
        {
            return role;
        }
        set
        {
            if (!string.Equals(role, value, StringComparison.Ordinal))
            {
                role = value;
                OnPropertyChanged("Role");
            }
        }
    }

    public CharacterRecord? Character
    {
        get
        {
            return character;
        }
        set
        {
            character = value;
            OnPropertyChanged("Character");
            OnPropertyChanged("FallbackInitials");
        }
    }

    public string PortraitPath
    {
        get
        {
            return portraitPath;
        }
        set
        {
            portraitPath = value;
            OnPropertyChanged("PortraitPath");
        }
    }

    public string PortraitSource
    {
        get
        {
            return portraitSource;
        }
        set
        {
            portraitSource = value;
            OnPropertyChanged("PortraitSource");
        }
    }

    public string FallbackInitials => string.Concat(from item in (Character?.Name ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2)
                                                    select char.ToUpperInvariant(item[0]));

    public event PropertyChangedEventHandler? PropertyChanged;

    public CharacterSelectionCardViewModel(string role)
    {
        this.role = role;
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
    {
        this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
