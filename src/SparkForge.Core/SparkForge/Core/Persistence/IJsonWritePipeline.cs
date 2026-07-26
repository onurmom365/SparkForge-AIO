using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Persistence;

public interface IJsonWritePipeline
{
    Task<JsonWriteResult> WriteAsync(JsonWriteRequest request, CancellationToken cancellationToken = default(CancellationToken));
}
