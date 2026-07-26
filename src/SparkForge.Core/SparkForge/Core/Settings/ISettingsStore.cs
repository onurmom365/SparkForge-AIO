using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Settings;

public interface ISettingsStore
{
    string? LastLoadWarning { get; }

    Task<SparkForgeSettings> LoadAsync(CancellationToken cancellationToken = default(CancellationToken));

    Task SaveAsync(SparkForgeSettings settings, CancellationToken cancellationToken = default(CancellationToken));
}
