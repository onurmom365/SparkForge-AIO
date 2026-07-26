namespace SparkForge.App.ViewModels;

public sealed record KnownNumberChoice(int Value, string Label)
{
    public override string ToString()
    {
        return Label;
    }
}
