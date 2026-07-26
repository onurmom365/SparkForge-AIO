using System.Collections.Generic;

namespace SparkForge.Core.Packages;

public sealed record TemplateLibraryItem(string Id, string DisplayName, bool IsBuiltIn, BuiltInTemplateId? BuiltInId, string? Path, IReadOnlyList<string> Actions, IReadOnlyList<string> PlaceholderWarnings)
{
    public string Description
    {
        get
        {
            if (Actions.Count != 0)
            {
                return (IsBuiltIn ? "Built-in" : "Personal") + " starter for " + string.Join(", ", Actions);
            }
            return "Blank ZeroSpark JSON document";
        }
    }
}
