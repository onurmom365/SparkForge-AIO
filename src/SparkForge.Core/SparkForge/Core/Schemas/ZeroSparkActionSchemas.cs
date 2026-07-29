using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SparkForge.Core.Schemas;

public static class ZeroSparkActionSchemas
{
    public const string AuthoritativeFieldSource = "reference/Documentation/Zero-Spark JSON Fields.txt";

    private static readonly string[] UnlockTypes = new string[6] { "Defaut", "Default", "Non", "Shop", "Dlc", "Battle" };

    private static readonly string[] MoraleTypes = new string[3] { "Justice", "Evil", "Neither" };

    private static readonly string[] FateRelations = new string[8] { "None", "Friend", "Enemy", "Unknown", "Rival", "Great Ape", "Mirror", "Max" };

    private static readonly string[] AdditionalBlastAbilities = new string[5] { "Skill 1", "Skill 2", "Blast 1", "Blast 2", "Ultimate" };

    private static readonly string[] PersonalizeAbilities = new string[5] { "Blast1", "Blast2", "Skill1", "Skill2", "Ultimate" };

    public static IReadOnlyList<ActionSchema> All { get; } = new _003C_003Ez__ReadOnlyArray<ActionSchema>(new ActionSchema[17]
    {
        Action("CreateCharacter", "Create character", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[16]
        {
            F("NewCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true, "ID created or overridden by this entry."),
            F("BaseCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true, "Character ID used as the copy/base source."),
            F("UnlockType", JsonFieldType.Enum, FieldRequirement.Unknown, UnlockTypes, simple: false, "Loader unlock category. The documentation spells Default as Defaut; both spellings remain visible pending loader confirmation.", "Documented enum contains the spelling 'Defaut'; templates commonly use 'Default'."),
            F("CloneCostumes", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Whether base-character costumes are cloned."),
            F("CloneItems", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Whether base-character items are cloned."),
            F("CopyName", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID whose display name should be copied."),
            F("UseShortNameForCopy", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: true, "Use the source short name while copying name data."),
            F("Name", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: true, "Explicit display name for the created or renamed character."),
            F("CopyFormName", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID whose form name should be copied."),
            F("FormName", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: true, "Explicit form name; an empty string is allowed by the experimental rename fixture."),
            F("CopyRosterPosition", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID used for primary roster position."),
            F("RosterPosition", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, "Explicit primary roster position."),
            F("DP", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, "Destruction Point value."),
            F("SamePerson", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID treated as the same person."),
            F("Filters", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID used as the filter source."),
            F("CopyRosterPosition2", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID used for the second CSS sorting method.")
        }), null, "The experimental rename template uses a minimal self-copy CreateCharacter entry. Vanilla rename is confirmed; modded results vary."),
        Action("CustomizeCharacter", "Customize character", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[30]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("IntroAnimation", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID that supplies the intro or battle-entrance animation."),
            F("IdleMovement", JsonFieldType.CharacterId),
            F("ChargeAnimation", JsonFieldType.CharacterId),
            F("AuraFX", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: true),
            F("KaiokenAura", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: true),
            F("GetBaseAuraForKaiokenAura", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Use the donor's base aura for Kaioken aura behavior."),
            F("Throw", JsonFieldType.CharacterId),
            F("Blast1", JsonFieldType.CharacterId),
            F("GetBlast2ForBlast1", JsonFieldType.Boolean),
            F("GetUltimateForBlast1", JsonFieldType.Boolean),
            F("Blast2", JsonFieldType.CharacterId),
            F("GetBlast1ForBlast2", JsonFieldType.Boolean),
            F("GetUltimateForBlast2", JsonFieldType.Boolean),
            F("Skill1", JsonFieldType.CharacterId),
            F("GetSkill2ForSkill1", JsonFieldType.Boolean),
            F("Skill2", JsonFieldType.CharacterId),
            F("GetSkill1ForSkill2", JsonFieldType.Boolean),
            F("Ultimate", JsonFieldType.CharacterId),
            F("WinAnimation", JsonFieldType.CharacterId),
            F("BattleAlwaysAuraKey", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: false, "Always-aura key used in battle."),
            F("AlwaysAuraKey", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: false, "General always-aura key."),
            F("NumericStats", JsonFieldType.CharacterId),
            F("SquareCombo", JsonFieldType.CharacterId),
            F("KiBlastAnimation", JsonFieldType.CharacterId),
            F("HoldSquareAttack", JsonFieldType.CharacterId),
            F("FollowUpAttack", JsonFieldType.CharacterId),
            F("AbiliyFlag", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, null, "Spelling follows the authoritative field reference."),
            F("ActionFlag", JsonFieldType.CharacterId),
            F("CameraData", JsonFieldType.CharacterId)
        })),
        Action("SetTransformation", "Set transformation", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[13]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("AddTransformationInsteadOfReplace", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: true),
            F("SlotNumber", JsonFieldType.WholeNumber, FieldRequirement.Required, null, simple: true),
            F("Panel", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: true),
            F("SelectAnimationToCopy", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, "Animation mode 0-7 as documented: powering-up/down, fusion, Potara, or alternate variants."),
            F("CopyPart1TransformationAnimationFrom", JsonFieldType.CharacterId),
            F("CopyPart2TransformationAnimationFrom", JsonFieldType.CharacterId),
            F("AnimationSlotToOverwrite", JsonFieldType.WholeNumber, FieldRequirement.Optional, null, simple: false, "Optional destination animation slot 0-4 to overwrite; working transformations may omit it, and mode 4 is the alternate powering-down slot."),
            F("SupportCharacter", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Support/fusion participant when the transformation is linked."),
            F("ResultingCharacter", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("ConsumeBlastStock", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: true),
            F("HPRecovery", JsonFieldType.DecimalNumber, FieldRequirement.Unknown, null, simple: true),
            F("KeepCostumeFlg", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Preserve the current costume across the transformation.", "Documented but omitted by the HF5 simple builder.")
        })),
        Action("SetCostume", "Set costume", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[13]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("AddAsNewItem", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: true),
            F("AddInEmptySlot", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: true),
            F("SortID", JsonFieldType.WholeNumber),
            F("IconPath", JsonFieldType.AssetPath),
            F("BPCHRPath", JsonFieldType.AssetPath),
            F("BPCHRPathDamage", JsonFieldType.AssetPath, FieldRequirement.Unknown, null, simple: false, null, "Documented but omitted by the HF5 builder."),
            F("BPCHRPathDamage2", JsonFieldType.AssetPath, FieldRequirement.Unknown, null, simple: false, null, "Documented but omitted by the HF5 builder."),
            F("OutfitDescription", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: false, "Outfit description text. Existing templates use the literal string 'null'; loader behavior needs validation."),
            F("UnlockType", JsonFieldType.Enum, FieldRequirement.Unknown, UnlockTypes, simple: false, null, "Documented enum contains 'Defaut'; templates commonly use 'Default'."),
            F("ForceCostumeIDNumber", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, null, "Documented but omitted by the HF5 builder."),
            F("FaceChip1P", JsonFieldType.AssetPath),
            F("FaceChip2P", JsonFieldType.AssetPath)
        })),
        Action("SetUIData", "Set UI data", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[7]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("FaceChip1P", JsonFieldType.AssetPath),
            F("FaceChip2P", JsonFieldType.AssetPath),
            F("FaceChipCharacterSelect1P", JsonFieldType.AssetPath),
            F("FaceChipCharacterSelect2P", JsonFieldType.AssetPath),
            F("FaceChipTransformation", JsonFieldType.AssetPath),
            F("CharacterSelectAnimation", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Character ID that supplies the character-select-screen animation.")
        })),
        Action("SetFateData", "Set fate data", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[12]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("CopyInteractionsFrom", JsonFieldType.CharacterId),
            F("CopySpecialInteractions", JsonFieldType.Boolean),
            F("MoraleType", JsonFieldType.Enum, FieldRequirement.Unknown, MoraleTypes),
            F("TurnNoneTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnFriendTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnEnemyTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnUnknownTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnRivalTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnGreatApeTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnMirrorTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations),
            F("TurnMaxTo", JsonFieldType.Enum, FieldRequirement.Unknown, FateRelations)
        })),
        Action("SetLevelSequence", "Set level sequence", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[4]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("ActionKey", JsonFieldType.Text),
            F("AnimMontage", JsonFieldType.AssetPath),
            F("LevelSequence", JsonFieldType.AssetPath)
        })),
        Action("SetCombinationLevelSequence", "Set combination level sequence", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[4]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("ActionKey", JsonFieldType.Text),
            F("AnimMontage", JsonFieldType.AssetPath),
            F("LevelSequence", JsonFieldType.AssetPath)
        })),
        Action("SetAdditionalBlast", "Set additional blast", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[6]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("AbilityToSwap", JsonFieldType.Enum, FieldRequirement.Required, AdditionalBlastAbilities, simple: true),
            F("SourceCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("UseModifiedBulletVisual", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Use the source/modified bullet visual when selected.", "Present in docs/template but omitted by the HF5 writer."),
            F("NotToBeAddedAsCapsule", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, "Do not add the ability as a capsule when selected.", "Present in docs/template but omitted by the HF5 writer."),
            F("BuffFormTriggerKey", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: false, "Optional trigger key such as SNK, KOK, KO2, ZS1, ZS2, or ZS3.")
        })),
        Action("SetAccessory", "Set accessory", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[7]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F(
                "AccesoryCall",
                JsonFieldType.Text,
                FieldRequirement.Unknown,
                null,
                simple: false,
                "Enter only a loader value confirmed by a working JSON. Known accessory IDs are listed in Resources, but their mapping to this field is not verified.",
                "Spelling follows the authoritative reference. The known accessory-ID list does not prove that those IDs belong in this field."),
            F("SortID", JsonFieldType.WholeNumber),
            F("IconPath", JsonFieldType.AssetPath),
            F("Name", JsonFieldType.Text),
            F("OutfitDescription", JsonFieldType.Text),
            F(
                "ItemID",
                JsonFieldType.Text,
                FieldRequirement.Unknown,
                null,
                simple: false,
                "Known accessory IDs are listed in Resources. Use one here only after confirming this field mapping against a working JSON.",
                "The accessory reference establishes IDs and names, not which SetAccesory field consumes the ID.")
        }), new _003C_003Ez__ReadOnlyArray<string>(new string[2] { "SetAccesory", "SetAccessory" }), "The authoritative document and HF5 use SetAccesory. SetAccessory is retained as an explicit spelling variant but is loader-unverified."),
        Action("SetAudioFiles", "Set audio files", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[4]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true),
            F("Japanese", JsonFieldType.AssetPath),
            F("English", JsonFieldType.AssetPath),
            F("SFX", JsonFieldType.AssetPath)
        })),
        Action("ReplaceAction", "Replace action", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[3]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("SourceCharacterID", JsonFieldType.CharacterIdArray, FieldRequirement.Unknown, null, simple: false, "Array of source character IDs. The authoritative reference calls this an Array field."),
            F("ArrayOfActionsToReplace", JsonFieldType.StringArray, FieldRequirement.Unknown, null, simple: false, "Action keys to replace.")
        })),
        Action("RemoveAction", "Remove action", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[2]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("ArrayOfActionsToRemove", JsonFieldType.StringArray, FieldRequirement.Unknown, null, simple: false, "Action keys to remove.")
        })),
        Action("ReplacePatternSubtitleCall", "Replace pattern subtitle call", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[4]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("StringToBeReplaced", JsonFieldType.StringArray, FieldRequirement.Unknown, null, simple: false, "Exactly four-character strings to replace, padded with zeroes where required."),
            F("StringToBeReplacedBy", JsonFieldType.StringArray, FieldRequirement.Unknown, null, simple: false, "Replacement strings aligned by array index.", "The prose reference prints a trailing delimiter hyphen; HF5 uses the JSON name without it."),
            F("HiddenSubtitles", JsonFieldType.Boolean, FieldRequirement.Unknown, null, simple: false, null, "The prose reference prints a trailing delimiter hyphen; HF5 uses the JSON name without it.")
        })),
        Action("SetEffects", "Set effects", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[2]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("EffectsToReplace", JsonFieldType.AssetPathArray, FieldRequirement.Unknown, null, simple: false, "Array of effect asset paths or documented structured effect entries.")
        })),
        Action("SetBullet", "Set bullet", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[11]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required),
            F("BulletLevelSequenceIn", JsonFieldType.AssetPath),
            F("SmashLevelSequenceChargeIn", JsonFieldType.AssetPath),
            F("SmashLevelSequenceLoop2", JsonFieldType.AssetPath),
            F("ChargeLevelSequence", JsonFieldType.AssetPath),
            F("MuzleFlashLevelSequence", JsonFieldType.AssetPath, FieldRequirement.Unknown, null, simple: false, null, "Spelling follows the authoritative field reference."),
            F("MuzzleFlashSmashLevelSequence1", JsonFieldType.AssetPath),
            F("MuzzleFlashSmashLevelSequence2", JsonFieldType.AssetPath),
            F("BlastImpactLevelSequenceLead", JsonFieldType.AssetPath),
            F("BlastImpactLevelSequenceBehind", JsonFieldType.AssetPath),
            F("UniqueExplosionLevelSequence", JsonFieldType.AssetPath)
        })),
        Action("PersonalizeAttack", "Personalize attack", new _003C_003Ez__ReadOnlyArray<ActionFieldSchema>(new ActionFieldSchema[8]
        {
            F("TargetCharacterID", JsonFieldType.CharacterId, FieldRequirement.Required, null, simple: true, "Character whose existing ability is being personalized."),
            F("AbilityToPersonalize", JsonFieldType.Enum, FieldRequirement.Required, PersonalizeAbilities, simple: true, "Existing ability slot to rename or recost."),
            F("AbilityName", JsonFieldType.Text, FieldRequirement.Unknown, null, simple: true, "New displayed name for the selected ability."),
            F("AbilityCost", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: true, "New cost for the selected ability."),
            F("SupportCharacter1", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Optional first support-character reference; this is not an attack donor."),
            F("SupportCharacter1CostumeNumb", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, "Costume number for the optional first support character."),
            F("SupportCharacter2", JsonFieldType.CharacterId, FieldRequirement.Unknown, null, simple: false, "Optional second support-character reference; this is not an attack donor."),
            F("SupportCharacter2CostumeNumb", JsonFieldType.WholeNumber, FieldRequirement.Unknown, null, simple: false, "Costume number for the optional second support character.")
        }), null, "PersonalizeAttack has no attack-source field: it renames or recosts an existing target ability. Use SetAdditionalBlast with SourceCharacterID to copy a move from another character. Repeat PersonalizeAttack entries to personalize more than one ability.")
    });

    public static ActionSchema? FindByJsonName(string jsonName)
    {
        return All.FirstOrDefault((ActionSchema schema) => schema.AcceptedJsonNames.Contains<string>(jsonName, StringComparer.Ordinal));
    }

    private static ActionSchema Action(string canonicalName, string displayLabel, IReadOnlyList<ActionFieldSchema> fields, IReadOnlyList<string>? acceptedJsonNames = null, string? notes = null)
    {
        return new ActionSchema(canonicalName, displayLabel, acceptedJsonNames ?? new _003C_003Ez__ReadOnlySingleElementList<string>(canonicalName), fields, "reference/Documentation/Zero-Spark JSON Fields.txt", notes);
    }

    private static ActionFieldSchema F(string jsonName, JsonFieldType type, FieldRequirement requirement = FieldRequirement.Unknown, IReadOnlyList<string>? choices = null, bool simple = false, string? help = null, string? notes = null)
    {
        string displayLabel = SplitDisplayName(jsonName);
        IReadOnlyList<string> enumChoices = choices ?? Array.Empty<string>();
        bool characterPickerApplicable = (uint)type <= 1u;
        return new ActionFieldSchema(jsonName, displayLabel, type, requirement, enumChoices, characterPickerApplicable, help ?? DefaultHelp(type), simple, notes ?? ((requirement == FieldRequirement.Unknown) ? "Required/optional status is not specified by the authoritative field reference." : null), "reference/Documentation/Zero-Spark JSON Fields.txt");
    }

    private static string DefaultHelp(JsonFieldType type)
    {
        return type switch
        {
            JsonFieldType.CharacterId => "Select or enter the exact character ID.",
            JsonFieldType.CharacterIdArray => "Enter an ordered array of exact character IDs.",
            JsonFieldType.Enum => "Choose one of the documented loader values.",
            JsonFieldType.Boolean => "Enable only when this optional behavior is intended.",
            JsonFieldType.Text => "Enter the documented text or key value.",
            JsonFieldType.WholeNumber => "Enter a whole-number value.",
            JsonFieldType.DecimalNumber => "Enter a numeric value; decimals are allowed.",
            JsonFieldType.AssetPath => "Enter a normalized Unreal object path.",
            JsonFieldType.StringArray => "Enter an ordered array of string values.",
            JsonFieldType.AssetPathArray => "Enter an ordered array of Unreal object paths or documented effect objects.",
            _ => "Enter the documented value.",
        };
    }

    private static string SplitDisplayName(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return value;
        }
        StringBuilder stringBuilder = new StringBuilder(value.Length + 8);
        stringBuilder.Append(value[0]);
        for (int i = 1; i < value.Length; i++)
        {
            char c = value[i];
            char c2 = value[i - 1];
            if (char.IsUpper(c) && !char.IsUpper(c2))
            {
                stringBuilder.Append(' ');
            }
            stringBuilder.Append(c);
        }
        return stringBuilder.ToString();
    }
}
