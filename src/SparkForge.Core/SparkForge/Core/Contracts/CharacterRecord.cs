using System.Collections.Generic;

namespace SparkForge.Core.Contracts;

public sealed record CharacterRecord(
    string Id,
    string Name,
    string? Variant,
    string? Form,
    CharacterSource Source,
    string? SourcePath = null,
    bool IsVanilla = false,
    bool IsCustom = false,
    IReadOnlyList<CharacterSource>? Sources = null,
    int? SortOrder = null,
    bool IsHidden = false,
    bool IsChrono = false,
    CharacterRosterKind RosterKind = CharacterRosterKind.Mod)
{
    public string RosterLabel => RosterKind switch
    {
        CharacterRosterKind.Vanilla => "Vanilla",
        CharacterRosterKind.Dlc => "DLC",
        _ => "Mod"
    };
}
