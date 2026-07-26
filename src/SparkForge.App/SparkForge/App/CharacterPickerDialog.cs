using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Markup;
using SparkForge.App.ViewModels;

namespace SparkForge.App;

public partial class CharacterPickerDialog : Window, IComponentConnector
{
    private readonly CharacterPickerViewModel viewModel;

    public CharacterPickerDialog(CharacterPickerViewModel viewModel)
    {
        this.viewModel = viewModel ?? throw new ArgumentNullException("viewModel");
        InitializeComponent();
        base.DataContext = viewModel;
        base.Loaded += delegate
        {
            SearchBox.Focus();
        };
        base.PreviewKeyDown += HandlePreviewKeyDown;
    }

    private void ChooseClick(object sender, RoutedEventArgs e)
    {
        Accept();
    }

    private void ResultsDoubleClick(object sender, MouseButtonEventArgs e)
    {
        Accept();
    }

    private void HandlePreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Return && (object)viewModel.SelectedCharacter != null)
        {
            Accept();
            e.Handled = true;
        }
    }

    private void Accept()
    {
        if ((object)viewModel.SelectedCharacter != null)
        {
            base.DialogResult = true;
        }
    }
}
