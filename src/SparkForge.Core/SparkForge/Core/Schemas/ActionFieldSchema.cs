using System.Collections.Generic;

namespace SparkForge.Core.Schemas;

public sealed record ActionFieldSchema(string JsonName, string DisplayLabel, JsonFieldType Type, FieldRequirement Requirement, IReadOnlyList<string> EnumChoices, bool CharacterPickerApplicable, string HelpText, bool VisibleInSimpleMode, string? ExperimentalOrDependencyNotes, string Source);
