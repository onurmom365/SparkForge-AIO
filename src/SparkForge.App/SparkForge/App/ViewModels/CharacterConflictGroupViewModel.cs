using System;
using System.Collections.Generic;
using System.Linq;
using SparkForge.Core.Contracts;

namespace SparkForge.App.ViewModels;

public sealed class CharacterConflictGroupViewModel
{
    public string CharacterId { get; }

    public string CharacterName { get; }

    public string PortraitPath { get; }

    public IReadOnlyList<ConflictRecord> Conflicts { get; }

    public int ErrorCount => Conflicts.Count(item => item.Severity == FindingSeverity.Error);

    public int WarningCount => Conflicts.Count - ErrorCount;

    public string Summary => $"{Conflicts.Count} coordinate{(Conflicts.Count == 1 ? string.Empty : "s")} · {ErrorCount} confirmed · {WarningCount} potential";

    public string FallbackInitials => string.Concat(
        CharacterName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2)
            .Select(item => char.ToUpperInvariant(item[0])));

    public CharacterConflictGroupViewModel(
        string characterId,
        string characterName,
        string portraitPath,
        IReadOnlyList<ConflictRecord> conflicts)
    {
        CharacterId = characterId;
        CharacterName = characterName;
        PortraitPath = portraitPath;
        Conflicts = conflicts;
    }
}
