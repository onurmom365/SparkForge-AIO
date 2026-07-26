namespace SparkForge.App.ViewModels;

public sealed record KnownTextChoice(string Value, string Label)
{
    public override string ToString()
    {
        return Label;
    }
}
