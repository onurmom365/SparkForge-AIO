using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Settings;

namespace SparkForge.Core.Contracts;

public interface ICharacterPortraitService
{
    Task<PortraitResolution> ResolveAsync(CharacterRecord character, SparkForgeSettings settings, CancellationToken cancellationToken = default(CancellationToken));
}
