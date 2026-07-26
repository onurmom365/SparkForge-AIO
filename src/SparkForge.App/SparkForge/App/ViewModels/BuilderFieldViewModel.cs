using System.ComponentModel;
using SparkForge.Core.Schemas;

namespace SparkForge.App.ViewModels;

public sealed class BuilderFieldViewModel : INotifyPropertyChanged
{
    private string value;

    public ActionFieldSchema Schema { get; }

    public string Label => Schema.DisplayLabel + ((Schema.Requirement == FieldRequirement.Required) ? " *" : string.Empty);

    public string Help
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Schema.ExperimentalOrDependencyNotes))
            {
                return Schema.HelpText + " " + Schema.ExperimentalOrDependencyNotes;
            }
            return Schema.HelpText;
        }
    }

    public string Value
    {
        get
        {
            return value;
        }
        set
        {
            if (!(this.value == value))
            {
                this.value = value;
                this.PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Value"));
            }
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public BuilderFieldViewModel(ActionFieldSchema schema, string value)
    {
        Schema = schema;
        this.value = value;
    }
}
