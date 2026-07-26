using System;
using System.Threading.Tasks;
using System.Windows;
using SparkForge.App.ViewModels;
using SparkForge.Core.Packages;

namespace SparkForge.App.Services;

public sealed class WindowsCreatePackageDialogService : ICreatePackageDialogService
{
    public Task<PackageCreationResult?> ShowAsync(CreatePackageViewModel viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel, "viewModel");
        CreatePackageDialog createPackageDialog = new CreatePackageDialog(viewModel);
        createPackageDialog.Owner = Application.Current?.MainWindow;
        createPackageDialog.ShowDialog();
        return Task.FromResult(viewModel.Result);
    }
}
