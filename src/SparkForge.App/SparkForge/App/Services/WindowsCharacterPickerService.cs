using System.Collections.Generic;
using System.Windows;
using SparkForge.App.ViewModels;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.App.Services;

public sealed class WindowsCharacterPickerService(ICharacterCatalogService catalogService, ICharacterPortraitService portraitService) : ICharacterPickerService
{
    public CharacterRecord? Pick(CharacterCatalogSnapshot catalog, SparkForgeSettings settings, IReadOnlyList<CharacterRecord> recent, CharacterRecord? current = null)
    {
        CharacterPickerViewModel characterPickerViewModel = new CharacterPickerViewModel(catalogService, portraitService, catalog, settings, recent, current);
        if (new CharacterPickerDialog(characterPickerViewModel)
        {
            Owner = Application.Current?.MainWindow
        }.ShowDialog() != true)
        {
            return null;
        }
        return characterPickerViewModel.SelectedCharacter;
    }
}
