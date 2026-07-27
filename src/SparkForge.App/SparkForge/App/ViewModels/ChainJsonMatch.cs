using System.IO;

namespace SparkForge.App.ViewModels;

public sealed record ChainJsonMatch(
    string Path,
    string SourceBucket,
    int OutboundCount,
    int ResultCount,
    int RevertCount,
    int FusionCount)
{
    public string FileName => System.IO.Path.GetFileName(Path);

    public string Summary
    {
        get
        {
            string direction = OutboundCount == 0
                ? $"{ResultCount} route(s) end at this character"
                : $"{OutboundCount} route(s) start at this character";
            string revert = RevertCount == 0 ? string.Empty : $" · {RevertCount} revert(s)";
            string fusion = FusionCount == 0 ? string.Empty : $" · {FusionCount} fusion/partner route(s)";
            return direction + revert + fusion;
        }
    }
}
