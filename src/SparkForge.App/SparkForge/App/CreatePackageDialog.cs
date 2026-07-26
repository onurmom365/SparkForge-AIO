using System;
using System.Windows;
using System.Windows.Markup;
using SparkForge.App.ViewModels;

namespace SparkForge.App;

public partial class CreatePackageDialog : Window, IComponentConnector
{
    private readonly CreatePackageViewModel viewModel;

    public CreatePackageDialog(CreatePackageViewModel viewModel)
    {
        this.viewModel = viewModel ?? throw new ArgumentNullException("viewModel");
        InitializeComponent();
        base.DataContext = viewModel;
        viewModel.RequestClose += ViewModelRequestClose;
        base.Closed += DialogClosed;
    }

    private void ViewModelRequestClose(object? sender, EventArgs e)
    {
        base.DialogResult = viewModel.Result?.PackageCreated ?? false;
    }

    private void DialogClosed(object? sender, EventArgs e)
    {
        viewModel.RequestClose -= ViewModelRequestClose;
        base.Closed -= DialogClosed;
    }
}
