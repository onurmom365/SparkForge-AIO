using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Settings;

public sealed class JsonSettingsStore : ISettingsStore, IDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly SettingsLocation location;

    private readonly SemaphoreSlim writeLock = new SemaphoreSlim(1, 1);

    public string? LastLoadWarning { get; private set; }

    public JsonSettingsStore(SettingsLocation location)
    {
        this.location = location ?? throw new ArgumentNullException("location");
    }

    public async Task<SparkForgeSettings> LoadAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        LastLoadWarning = null;
        if (!File.Exists(location.SettingsFile))
        {
            return CreateDefaults();
        }
        try
        {
            SparkForgeSettings result;
            await using (FileStream stream = new FileStream(location.SettingsFile, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                SparkForgeSettings sparkForgeSettings = await JsonSerializer.DeserializeAsync<SparkForgeSettings>((Stream)stream, SerializerOptions, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                if ((object)sparkForgeSettings == null)
                {
                    throw new JsonException("The settings document contains JSON null.");
                }
                bool legacyCatalogVisibility = sparkForgeSettings.Version < 2;
                result = sparkForgeSettings with
                {
                    Version = 2,
                    ShowHiddenCharacters = legacyCatalogVisibility
                        ? false
                        : sparkForgeSettings.ShowHiddenCharacters,
                    PortableMode = location.PortableMode
                };
            }
            return result;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex2) when (((ex2 is JsonException || ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            LastLoadWarning = "Settings could not be loaded and safe defaults were used: " + ex2.Message;
            return CreateDefaults();
        }
    }

    public async Task SaveAsync(SparkForgeSettings settings, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(settings, "settings");
        await writeLock.WaitAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        string temporaryPath = null;
        try
        {
            Directory.CreateDirectory(location.RootDirectory);
            temporaryPath = Path.Combine(location.RootDirectory, $".{Path.GetFileName(location.SettingsFile)}.{Guid.NewGuid():N}.tmp");
            byte[] array = JsonSerializer.SerializeToUtf8Bytes(settings with
            {
                PortableMode = location.PortableMode
            }, SerializerOptions);
            FileStreamOptions options = new FileStreamOptions
            {
                Mode = FileMode.CreateNew,
                Access = FileAccess.Write,
                Share = FileShare.None,
                Options = (FileOptions.WriteThrough | FileOptions.Asynchronous)
            };
            await using (FileStream stream = new FileStream(temporaryPath, options))
            {
                await stream.WriteAsync(array, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                stream.Flush(flushToDisk: true);
            }
            await using (FileStream stream = File.OpenRead(temporaryPath))
            {
                if ((object)(await JsonSerializer.DeserializeAsync<SparkForgeSettings>((Stream)stream, SerializerOptions, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) == null)
                {
                    throw new InvalidDataException("The temporary settings file did not verify.");
                }
            }
            if (File.Exists(location.SettingsFile))
            {
                File.Replace(temporaryPath, location.SettingsFile, null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(temporaryPath, location.SettingsFile);
            }
            temporaryPath = null;
        }
        finally
        {
            if (temporaryPath != null && File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
            writeLock.Release();
        }
    }

    public void Dispose()
    {
        writeLock.Dispose();
    }

    private SparkForgeSettings CreateDefaults()
    {
        return new SparkForgeSettings
        {
            PortableMode = location.PortableMode
        };
    }
}
