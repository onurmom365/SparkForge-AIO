namespace SparkForge.App.ViewModels;

public sealed record SlotChoice(int Value, string Label, bool IsAdvanced)
{
    public override string ToString()
    {
        return Label;
    }
}
