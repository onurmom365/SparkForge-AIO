using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Packages;

public interface IJsonFilesRegistrationService
{
    Task<JsonFilesRegistrationPreview> PreviewAsync(string jsonFilesPath, string jsonFileName, string section = "Default", CancellationToken cancellationToken = default(CancellationToken));

    Task<JsonFilesRegistrationResult> RegisterAsync(JsonFilesRegistrationPreview preview, CancellationToken cancellationToken = default(CancellationToken));
}
