using System.Collections.Generic;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.App.Services;

public interface ICharacterPickerService
{
    CharacterRecord? Pick(CharacterCatalogSnapshot catalog, SparkForgeSettings settings, IReadOnlyList<CharacterRecord> recent, CharacterRecord? current = null);
}
