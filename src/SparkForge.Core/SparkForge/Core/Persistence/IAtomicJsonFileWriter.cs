using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Persistence;

public interface IAtomicJsonFileWriter
{
    Task<AtomicJsonWriteResult> WriteAsync(AtomicJsonWriteRequest request, CancellationToken cancellationToken = default(CancellationToken));
}
