using System.Threading.Tasks;
using SparkForge.App.ViewModels;
using SparkForge.Core.Packages;

namespace SparkForge.App.Services;

public interface ICreatePackageDialogService
{
    Task<PackageCreationResult?> ShowAsync(CreatePackageViewModel viewModel);
}
