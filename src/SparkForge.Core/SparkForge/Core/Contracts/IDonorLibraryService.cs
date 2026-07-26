using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IDonorLibraryService
{
    IReadOnlyList<DonorPreset> BuiltIns { get; }

    string? LastWarning { get; }

    Task<IReadOnlyList<DonorPreset>> LoadAsync(CancellationToken cancellationToken = default(CancellationToken));

    IReadOnlyList<DonorPreset> Search(IReadOnlyList<DonorPreset> presets, string? searchText, string? type = null, bool includeExperimental = true);

    Task SaveUserPresetAsync(DonorPreset preset, CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> DeleteUserPresetAsync(string id, CancellationToken cancellationToken = default(CancellationToken));

    Task<int> ImportUserPresetsAsync(string path, CancellationToken cancellationToken = default(CancellationToken));

    Task ExportUserPresetsAsync(string path, CancellationToken cancellationToken = default(CancellationToken));
}
