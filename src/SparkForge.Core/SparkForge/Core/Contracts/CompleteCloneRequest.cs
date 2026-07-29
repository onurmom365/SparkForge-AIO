using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SparkForge.Core.Contracts;

public sealed record CompleteCloneRequest(
    string GroupName,
    string NewCharacterId,
    string BaseCharacterId,
    string DisplayName,
    string FormName,
    int Dp,
    bool CloneCostumes = true,
    bool CloneItems = true,
    string? IconPath = null,
    string? BlueprintPath = null,
    string? FaceChip1P = null,
    string? FaceChip2P = null,
    string? TransformationIcon = null,
    string? EnglishAudio = null,
    string? JapaneseAudio = null,
    string? SoundEffects = null,
    bool CloneWholeCharacter = true,
    IReadOnlyDictionary<string, JsonNode?>? CustomizeFields = null,
    bool UseOfficialAssetDefaults = true,
    string? FaceChipCharacterSelect1P = null,
    string? FaceChipCharacterSelect2P = null,
    string? CharacterSelectAnimation = null,
    CompleteCloneSourceEntries? SourceEntries = null);

public sealed record CompleteCloneSourceEntry(string EntryName, JsonObject Value);

public sealed record CompleteCloneSourceEntries(
    CompleteCloneSourceEntry CreateCharacter,
    CompleteCloneSourceEntry? CustomizeCharacter = null,
    CompleteCloneSourceEntry? SetCostume = null,
    CompleteCloneSourceEntry? SetUiData = null,
    CompleteCloneSourceEntry? SetAudioFiles = null);
