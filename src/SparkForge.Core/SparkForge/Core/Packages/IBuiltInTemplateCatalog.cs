using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Packages;

public interface IBuiltInTemplateCatalog
{
    IReadOnlyList<BuiltInTemplateDescriptor> Templates { get; }

    Task<TemplateDocumentResult> CreateDocumentAsync(PackageStarterSource source, CancellationToken cancellationToken = default(CancellationToken));
}
