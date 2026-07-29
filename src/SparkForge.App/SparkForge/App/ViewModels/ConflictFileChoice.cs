namespace SparkForge.App.ViewModels;

public sealed record ConflictFileChoice(
    string Path,
    string SourceBucket,
    int RouteCount)
{
    public string FileName => System.IO.Path.GetFileName(Path);

    public string Label => $"{SourceBucket} - {FileName} - {RouteCount} route{(RouteCount == 1 ? string.Empty : "s")}";
}
