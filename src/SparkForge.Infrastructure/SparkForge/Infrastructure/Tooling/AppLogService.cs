using System;
using System.CodeDom.Compiler;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;

namespace SparkForge.Infrastructure.Tooling;

public sealed class AppLogService : IAppLogService, IDisposable
{
    private const long MaximumLogBytes = 2000000L;

    private readonly SemaphoreSlim gate = new SemaphoreSlim(1, 1);

    public string LogDirectory { get; }

    public AppLogService(string logDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logDirectory, "logDirectory");
        LogDirectory = Path.GetFullPath(logDirectory);
    }

    public async Task WriteAsync(string level, string eventName, string message, Exception? exception = null, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(level, "level");
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName, "eventName");
        cancellationToken.ThrowIfCancellationRequested();
        bool entered = false;
        try
        {
            await gate.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            entered = true;
            Directory.CreateDirectory(LogDirectory);
            string path = Path.Combine(LogDirectory, "sparkforge.log.jsonl");
            Rotate(path);
            string contents = JsonSerializer.Serialize(new
            {
                timestampUtc = DateTimeOffset.UtcNow,
                level = level,
                eventName = eventName,
                message = Redact(message),
                exception = ((exception == null) ? null : new
                {
                    type = exception.GetType().FullName,
                    message = Redact(exception.Message)
                })
            }) + Environment.NewLine;
            await File.AppendAllTextAsync(path, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
        }
        finally
        {
            if (entered)
            {
                gate.Release();
            }
        }
    }

    public void Dispose()
    {
        gate.Dispose();
    }

    private static string Redact(string value)
    {
        string input = UserProfilePath().Replace(value ?? string.Empty, "C:\\Users\\[redacted]");
        input = SecretAssignment().Replace(input, "$1=[redacted]");
        return input.Replace(Environment.UserName, "[redacted]", StringComparison.OrdinalIgnoreCase);
    }

    private static void Rotate(string path)
    {
        if (File.Exists(path) && new FileInfo(path).Length >= 2000000)
        {
            string destFileName = path + ".1";
            File.Move(path, destFileName, overwrite: true);
        }
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex UserProfilePath()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__UserProfilePath_3.Instance;
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex SecretAssignment()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__SecretAssignment_4.Instance;
    }
}
