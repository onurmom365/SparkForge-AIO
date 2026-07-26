using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IUploadPreparationService
{
    UploadPreparationPreview Preview(string sourcePackage, string destination);

    Task<UploadPreparationResult> PrepareAsync(UploadPreparationPreview preview, string packageName, CancellationToken cancellationToken = default(CancellationToken));
}
