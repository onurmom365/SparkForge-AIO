using System;
using System.Windows;
using System.Windows.Markup;
using SparkForge.App.Services;
using SparkForge.Core.Projects;

namespace SparkForge.App;

public partial class ExternalChangeDialog : Window, IComponentConnector
{
    public ExternalChangeChoice Choice { get; private set; }

    public ExternalChangeDialog(ExternalChangeResult change)
    {
        ArgumentNullException.ThrowIfNull(change, "change");
        InitializeComponent();
        MessageText.Text = $"{change.Message}\n\nChange type: {change.Kind}\nContent matches the loaded baseline: {change.ContentMatchesBaseline}\nContent matches the current in-memory document: {change.ContentMatchesInMemoryDocument}";
    }

    private void ReloadClick(object sender, RoutedEventArgs e)
    {
        CloseWith(ExternalChangeChoice.Reload);
    }

    private void CompareClick(object sender, RoutedEventArgs e)
    {
        CloseWith(ExternalChangeChoice.Compare);
    }

    private void SaveAsClick(object sender, RoutedEventArgs e)
    {
        CloseWith(ExternalChangeChoice.SaveAs);
    }

    private void OverwriteClick(object sender, RoutedEventArgs e)
    {
        CloseWith(ExternalChangeChoice.Overwrite);
    }

    private void CancelClick(object sender, RoutedEventArgs e)
    {
        CloseWith(ExternalChangeChoice.Cancel);
    }

    private void CloseWith(ExternalChangeChoice choice)
    {
        Choice = choice;
        base.DialogResult = choice != ExternalChangeChoice.Cancel;
    }
}
