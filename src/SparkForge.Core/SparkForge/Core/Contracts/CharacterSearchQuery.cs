using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record CharacterSearchQuery(
    string Text = "",
    IReadOnlySet<CharacterSource>? Sources = null,
    bool IncludeVanilla = true,
    bool IncludeModded = true,
    bool IncludeHidden = true,
    bool IncludeChrono = true,
    int MaximumResults = 250,
    bool IncludeDlc = true);
