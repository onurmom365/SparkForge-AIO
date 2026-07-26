using System;
using System.Windows;
using System.Windows.Markup;
using SparkForge.App.ViewModels;

namespace SparkForge.App;

public partial class QuickBuildExportDialog : Window, IComponentConnector
{
    public QuickBuildExportDialog(QuickBuildViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel, "viewModel");
        InitializeComponent();
        base.DataContext = viewModel;
    }
}
