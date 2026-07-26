using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Json;

namespace SparkForge.Core.Packages;

public interface ITemplateLibraryService
{
    string UserTemplateDirectory { get; }

    Task<IReadOnlyList<TemplateLibraryItem>> LoadAsync(CancellationToken cancellationToken = default(CancellationToken));

    Task<TemplateDocumentResult> OpenAsync(TemplateLibraryItem item, CancellationToken cancellationToken = default(CancellationToken));

    Task<TemplateLibraryItem> SaveUserAsync(string displayName, SparkForgeJsonDocument document, CancellationToken cancellationToken = default(CancellationToken));

    Task<TemplateLibraryItem> DuplicateUserAsync(TemplateLibraryItem item, string newDisplayName, CancellationToken cancellationToken = default(CancellationToken));

    Task<bool> DeleteUserAsync(TemplateLibraryItem item, CancellationToken cancellationToken = default(CancellationToken));

    Task<TemplateLibraryItem> ImportAsync(string sourcePath, string? displayName = null, CancellationToken cancellationToken = default(CancellationToken));

    Task ExportAsync(TemplateLibraryItem item, string destinationPath, CancellationToken cancellationToken = default(CancellationToken));
}
