using System;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Contracts;

public interface IAppLogService
{
    string LogDirectory { get; }

    Task WriteAsync(string level, string eventName, string message, Exception? exception = null, CancellationToken cancellationToken = default(CancellationToken));
}
