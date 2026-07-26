using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Settings;

namespace SparkForge.Core.Contracts;

public interface ICharacterCatalogService
{
    Task<CharacterCatalogSnapshot> LoadAsync(SparkForgeSettings settings, IProgress<CharacterCatalogProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken));

    IReadOnlyList<CharacterRecord> Search(CharacterCatalogSnapshot catalog, CharacterSearchQuery query);

    CharacterRecord CreateManual(string id, string? name = null);

    Task<IReadOnlyList<CharacterRecord>> ImportCustomAsync(string path, CancellationToken cancellationToken = default(CancellationToken));

    Task ExportCustomAsync(string path, IReadOnlyList<CharacterRecord> characters, CancellationToken cancellationToken = default(CancellationToken));
}
