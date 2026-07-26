namespace SparkForge.App.ViewModels;

public sealed record KnownNullableNumberChoice(int? Value, string Label)
{
    public override string ToString()
    {
        return Label;
    }
}
