namespace SparkForge.App.ViewModels;

public sealed record KnownTextChoice(string Value, string Label, string Description = "")
{
    public string SearchText => $"{Label} {Description} {Value}";

    public override string ToString()
    {
        return Label;
    }
}
