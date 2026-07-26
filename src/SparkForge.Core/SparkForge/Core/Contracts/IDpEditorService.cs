using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IDpEditorService
{
    Task<DpConfigSnapshot> LoadAsync(string path, CancellationToken cancellationToken = default(CancellationToken));

    DpEditPreview Preview(DpConfigSnapshot snapshot, string characterId, int dp, bool allowExperimentalShape = false);

    Task<string?> ApplyAsync(DpEditPreview preview, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken));
}
