using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Packages;

public interface IPackageCreationService
{
    Task<PackageCreationPreview> PreviewAsync(PackageCreationRequest request, CancellationToken cancellationToken = default(CancellationToken));

    Task<PackageCreationResult> CreateAsync(PackageCreationRequest request, PackageCreationPreview confirmedPreview, bool allowLiveGameDestination = false, CancellationToken cancellationToken = default(CancellationToken));

    Task<JsonFilesRegistrationResult> RetryRegistrationAsync(PackageCreationResult partialResult, CancellationToken cancellationToken = default(CancellationToken));
}
