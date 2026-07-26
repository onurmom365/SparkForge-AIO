using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IQuickBuildExportService
{
    Task<QuickBuildExportPreview> PreviewAsync(QuickBuildSession session, QuickBuildExportRequest request, CancellationToken cancellationToken = default(CancellationToken));

    Task<QuickBuildExportResult> ExportAsync(QuickBuildSession session, QuickBuildExportPreview confirmedPreview, CancellationToken cancellationToken = default(CancellationToken));
}
