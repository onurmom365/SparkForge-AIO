using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using SparkForge.Core.Schemas;

namespace SparkForge.App.ViewModels;

public sealed class CloneCustomizationFieldViewModel : INotifyPropertyChanged
{
    private bool isIncluded;
    private string value = string.Empty;
    private bool booleanValue;
    private bool hasManualValue;

    public ActionFieldSchema Schema { get; }

    public string Category { get; }

    public string JsonName => Schema.JsonName;

    public string Label => JsonName switch
    {
        "Blast1" => "Blast 1 · Square (PlayStation) / X (Xbox)",
        "Blast2" => "Blast 2 · Triangle (PlayStation) / Y (Xbox)",
        "Skill1" => "Skill 1 · D-pad Up / Down",
        "Skill2" => "Skill 2 · D-pad Left / Right",
        _ => Schema.DisplayLabel
    };

    public string Help => (string.IsNullOrWhiteSpace(Schema.HelpText)
        ? $"Optional {Schema.DisplayLabel.ToLowerInvariant()} value."
        : Schema.HelpText) + ControllerHint;

    private string ControllerHint => JsonName switch
    {
        "Blast1" => " Controller: Square on PlayStation or X on Xbox.",
        "Blast2" => " Controller: Triangle on PlayStation or Y on Xbox.",
        "Skill1" => " Controller: D-pad Up or Down.",
        "Skill2" => " Controller: D-pad Left or Right.",
        _ => string.Empty
    };

    public bool IsCharacterId => Schema.Type == JsonFieldType.CharacterId;

    public bool IsBoolean => Schema.Type == JsonFieldType.Boolean;

    public bool IsText => Schema.Type == JsonFieldType.Text;

    public bool IsAuraKey => JsonName is "BattleAlwaysAuraKey" or "AlwaysAuraKey";

    public ObservableCollection<CloneCustomizationFieldViewModel> InlineOptions { get; } = new();

    public bool HasInlineOptions => InlineOptions.Count > 0;

    public string InlineLabel => JsonName switch
    {
        "GetBlast2ForBlast1" => "Use donor Blast 2",
        "GetUltimateForBlast1" => "Use donor Ultimate",
        "GetBlast1ForBlast2" => "Use donor Blast 1",
        "GetUltimateForBlast2" => "Use donor Ultimate",
        "GetSkill2ForSkill1" => "Use donor Skill 2",
        "GetSkill1ForSkill2" => "Use donor Skill 1",
        "GetBaseAuraForKaiokenAura" => "Use donor base aura",
        _ => Label
    };

    public bool IsIncluded
    {
        get => isIncluded;
        set
        {
            if (SetField(ref isIncluded, value))
            {
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(InlineEnabled));
            }
        }
    }

    public string Value
    {
        get => value;
        set
        {
            string normalized = value ?? string.Empty;
            if (SetField(ref this.value, normalized))
            {
                hasManualValue = true;
                if (!string.IsNullOrWhiteSpace(normalized))
                {
                    IsIncluded = true;
                }
                OnPropertyChanged(nameof(Summary));
            }
        }
    }

    public bool BooleanValue
    {
        get => booleanValue;
        set
        {
            if (SetField(ref booleanValue, value))
            {
                hasManualValue = true;
                IsIncluded = true;
                OnPropertyChanged(nameof(Summary));
                OnPropertyChanged(nameof(InlineEnabled));
            }
        }
    }

    public bool InlineEnabled
    {
        get => IsIncluded && BooleanValue;
        set
        {
            if (value)
            {
                BooleanValue = true;
                IsIncluded = true;
            }
            else
            {
                Clear();
            }
            OnPropertyChanged();
        }
    }

    public string Summary => !IsIncluded
        ? "Omitted"
        : IsBoolean
            ? (BooleanValue ? "Enabled" : "Disabled")
            : string.IsNullOrWhiteSpace(Value) ? "Blank" : Value;

    public event PropertyChangedEventHandler? PropertyChanged;

    public CloneCustomizationFieldViewModel(ActionFieldSchema schema, string category)
    {
        Schema = schema ?? throw new ArgumentNullException(nameof(schema));
        Category = category ?? throw new ArgumentNullException(nameof(category));
    }

    public void SetBaseDefault(string? characterId)
    {
        if (IsCharacterId && !isIncluded && !hasManualValue)
        {
            value = characterId ?? string.Empty;
            OnPropertyChanged(nameof(Value));
            OnPropertyChanged(nameof(Summary));
        }
    }

    public void UseCharacter(string characterId)
    {
        value = characterId ?? string.Empty;
        hasManualValue = true;
        IsIncluded = true;
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(Summary));
    }

    public void Clear()
    {
        isIncluded = false;
        value = string.Empty;
        booleanValue = false;
        hasManualValue = false;
        OnPropertyChanged(nameof(IsIncluded));
        OnPropertyChanged(nameof(Value));
        OnPropertyChanged(nameof(BooleanValue));
        OnPropertyChanged(nameof(Summary));
        OnPropertyChanged(nameof(InlineEnabled));
    }

    public void AddInlineOption(CloneCustomizationFieldViewModel option)
    {
        InlineOptions.Add(option);
    }

    public JsonNode? ToJsonNode()
    {
        if (!IsIncluded)
        {
            return null;
        }
        return IsBoolean
            ? JsonValue.Create(BooleanValue)
            : JsonValue.Create(Value);
    }

    private bool SetField<T>(ref T field, T newValue, [CallerMemberName] string? propertyName = null)
    {
        if (Equals(field, newValue))
        {
            return false;
        }
        field = newValue;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
