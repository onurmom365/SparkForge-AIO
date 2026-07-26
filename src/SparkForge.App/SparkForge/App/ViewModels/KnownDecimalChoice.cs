namespace SparkForge.App.ViewModels;

public sealed record KnownDecimalChoice(decimal Value, string Label)
{
    public override string ToString()
    {
        return Label;
    }
}
