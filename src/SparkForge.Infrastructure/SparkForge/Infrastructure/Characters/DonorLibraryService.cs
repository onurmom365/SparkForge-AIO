using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Characters;

public sealed class DonorLibraryService : IDonorLibraryService
{
    private const string ResourceName = "SparkForge.Data.BuiltInDonors.json";

    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private readonly IAtomicJsonFileWriter writer;

    private readonly string userLibraryPath;

    public IReadOnlyList<DonorPreset> BuiltIns { get; }

    public string? LastWarning { get; private set; }

    public DonorLibraryService(IAtomicJsonFileWriter writer, string userLibraryPath)
    {
        this.writer = writer ?? throw new ArgumentNullException("writer");
        ArgumentException.ThrowIfNullOrWhiteSpace(userLibraryPath, "userLibraryPath");
        this.userLibraryPath = Path.GetFullPath(userLibraryPath);
        BuiltIns = ReadEmbeddedBuiltIns();
    }

    public async Task<IReadOnlyList<DonorPreset>> LoadAsync(CancellationToken cancellationToken = default(CancellationToken))
    {
        cancellationToken.ThrowIfCancellationRequested();
        LastWarning = null;
        IReadOnlyList<DonorPreset> users = await ReadUserPresetsAsync(allowMalformedFallback: true, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return Merge(BuiltIns, users);
    }

    public IReadOnlyList<DonorPreset> Search(IReadOnlyList<DonorPreset> presets, string? searchText, string? type = null, bool includeExperimental = true)
    {
        ArgumentNullException.ThrowIfNull(presets, "presets");
        string[] terms = (searchText ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return (from preset in presets
                where type == null || preset.Type.Equals(type, StringComparison.OrdinalIgnoreCase)
                where includeExperimental || !preset.Experimental
                where terms.All((string term) => SearchableText(preset).Contains(term, StringComparison.OrdinalIgnoreCase))
                select preset).OrderBy<DonorPreset, string>((DonorPreset preset) => preset.Type, StringComparer.OrdinalIgnoreCase).ThenBy<DonorPreset, string>((DonorPreset preset) => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public async Task SaveUserPresetAsync(DonorPreset preset, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(preset, "preset");
        if (preset.BuiltIn || BuiltIns.Any((DonorPreset item) => SameIdentity(item, preset)))
        {
            throw new InvalidOperationException("Built-in donor presets are read-only and cannot be overwritten.");
        }
        Validate(preset);
        List<DonorPreset> list = (await ReadUserPresetsAsync(allowMalformedFallback: false, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)).ToList();
        DonorPreset normalized = Normalize(preset with
        {
            Id = (string.IsNullOrWhiteSpace(preset.Id) ? CreateId(preset.Name) : preset.Id.Trim()),
            BuiltIn = false
        }, builtIn: false);
        int num = list.FindIndex((DonorPreset item) => SameIdentity(item, normalized));
        if (num >= 0)
        {
            list[num] = normalized;
        }
        else
        {
            list.Add(normalized);
        }
        await WriteAsync(userLibraryPath, list, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    public async Task<bool> DeleteUserPresetAsync(string id, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id, "id");
        if (BuiltIns.Any((DonorPreset item) => item.Id?.Equals(id, StringComparison.OrdinalIgnoreCase) ?? false))
        {
            return false;
        }
        List<DonorPreset> list = (await ReadUserPresetsAsync(allowMalformedFallback: false, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)).ToList();
        bool removed = list.RemoveAll((DonorPreset item) => item.Id?.Equals(id, StringComparison.OrdinalIgnoreCase) ?? false) > 0;
        if (removed)
        {
            await WriteAsync(userLibraryPath, list, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        return removed;
    }

    public async Task<int> ImportUserPresetsAsync(string path, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        IReadOnlyList<DonorPreset> imported = await ReadFileAsync(Path.GetFullPath(path), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        List<DonorPreset> list = (await ReadUserPresetsAsync(allowMalformedFallback: false, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)).ToList();
        int accepted = 0;
        foreach (DonorPreset item in imported)
        {
            Validate(item);
            DonorPreset normalized = Normalize(item with
            {
                Id = (string.IsNullOrWhiteSpace(item.Id) ? CreateId(item.Name) : item.Id.Trim()),
                BuiltIn = false
            }, builtIn: false);
            if (!BuiltIns.Any((DonorPreset item) => SameIdentity(item, normalized)) && !list.Any((DonorPreset item) => SameIdentity(item, normalized)))
            {
                list.Add(normalized);
                accepted++;
            }
        }
        if (accepted > 0)
        {
            await WriteAsync(userLibraryPath, list, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        return accepted;
    }

    public async Task ExportUserPresetsAsync(string path, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        IReadOnlyList<DonorPreset> presets = await ReadUserPresetsAsync(allowMalformedFallback: false, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await WriteAsync(Path.GetFullPath(path), presets, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
    }

    private async Task<IReadOnlyList<DonorPreset>> ReadUserPresetsAsync(bool allowMalformedFallback, CancellationToken cancellationToken)
    {
        if (!File.Exists(userLibraryPath))
        {
            return Array.Empty<DonorPreset>();
        }
        try
        {
            return await ReadFileAsync(userLibraryPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        catch (Exception ex) when (((Func<bool>)delegate
        {
            // Could not convert BlockContainer to single expression
            bool flag = allowMalformedFallback;
            if (flag)
            {
                flag = ((ex is JsonException || ex is InvalidDataException) ? true : false);
            }
            return flag;
        }).Invoke())
        {
            LastWarning = "The user donor library could not be loaded; built-ins remain available. " + ex.Message;
            return Array.Empty<DonorPreset>();
        }
    }

    private static async Task<IReadOnlyList<DonorPreset>> ReadFileAsync(string path, CancellationToken cancellationToken)
    {
        IReadOnlyList<DonorPreset> result;
        await using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            DonorPreset[] source = (await JsonSerializer.DeserializeAsync<DonorPreset[]>((Stream)stream, SerializerOptions, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidDataException("The donor library contains null instead of an array.");
            result = source.Select((DonorPreset item) => Normalize(item, builtIn: false)).ToArray();
        }
        return result;
    }

    private async Task WriteAsync(string path, IReadOnlyList<DonorPreset> presets, CancellationToken cancellationToken)
    {
        JsonNode document = JsonSerializer.SerializeToNode(presets, SerializerOptions) ?? throw new InvalidDataException("The donor library could not be serialized.");
        AtomicJsonWriteResult atomicJsonWriteResult = await writer.WriteAsync(new AtomicJsonWriteRequest(path, document, File.Exists(path)), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("The donor library was not saved (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
    }

    private static DonorPreset[] ReadEmbeddedBuiltIns()
    {
        using Stream utf8Json = Assembly.GetExecutingAssembly().GetManifestResourceStream("SparkForge.Data.BuiltInDonors.json") ?? throw new InvalidOperationException("Embedded donor library 'SparkForge.Data.BuiltInDonors.json' was not found.");
        return (JsonSerializer.Deserialize<DonorPreset[]>(utf8Json, SerializerOptions) ?? throw new InvalidDataException("The embedded donor library contains null.")).Select((DonorPreset item) => Normalize(item, builtIn: true)).ToArray();
    }

    private static List<DonorPreset> Merge(IReadOnlyList<DonorPreset> builtIns, IReadOnlyList<DonorPreset> users)
    {
        List<DonorPreset> list = new List<DonorPreset>(builtIns);
        foreach (DonorPreset user in users)
        {
            if (!list.Any((DonorPreset item) => SameIdentity(item, user)))
            {
                list.Add(user);
            }
        }
        return list;
    }

    private static bool SameIdentity(DonorPreset left, DonorPreset right)
    {
        if (string.IsNullOrWhiteSpace(left.Id) || !left.Id.Equals(right.Id, StringComparison.OrdinalIgnoreCase))
        {
            if (left.Type.Equals(right.Type, StringComparison.OrdinalIgnoreCase) && string.Equals(left.Part1CharacterId, right.Part1CharacterId, StringComparison.OrdinalIgnoreCase))
            {
                return string.Equals(left.Part2CharacterId, right.Part2CharacterId, StringComparison.OrdinalIgnoreCase);
            }
            return false;
        }
        return true;
    }

    private static DonorPreset Normalize(DonorPreset preset, bool builtIn)
    {
        return preset with
        {
            Name = preset.Name.Trim(),
            Id = preset.Id?.Trim(),
            Type = (string.IsNullOrWhiteSpace(preset.Type) ? "transformation" : preset.Type.Trim()),
            Part1CharacterId = preset.Part1CharacterId?.Trim(),
            Part2CharacterId = preset.Part2CharacterId?.Trim(),
            Provenance = (preset.Provenance?.Trim() ?? string.Empty),
            Confidence = (preset.Confidence?.Trim() ?? string.Empty),
            Prerequisites = (preset.Prerequisites ?? Array.Empty<string>()),
            Tested = false,
            BuiltIn = builtIn
        };
    }

    private static void Validate(DonorPreset preset)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(preset.Name, "preset.Name");
        ArgumentException.ThrowIfNullOrWhiteSpace(preset.Type, "preset.Type");
        if (preset.Part1CharacterId == null && preset.Part2CharacterId == null)
        {
            throw new InvalidDataException("A donor preset must contain at least one donor character ID.");
        }
    }

    private static string SearchableText(DonorPreset preset)
    {
        InlineArray8<string> buffer = default(InlineArray8<string>);
        buffer[0] = preset.Name;
        buffer[1] = preset.Id;
        buffer[2] = preset.Type;
        buffer[3] = preset.Part1CharacterId;
        buffer[4] = preset.Part2CharacterId;
        buffer[5] = preset.Provenance;
        buffer[6] = preset.Confidence;
        buffer[7] = preset.Notes;
        return string.Join(' ', (ReadOnlySpan<string?>)buffer);
    }

    private static string CreateId(string name)
    {
        string text = NonSlugCharacter().Replace(name.Trim().ToLowerInvariant(), "-").Trim('-');
        if (!string.IsNullOrWhiteSpace(text))
        {
            return "user-" + text;
        }
        return $"donor-{Guid.NewGuid():N}";
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex NonSlugCharacter()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__NonSlugCharacter_0.Instance;
    }
}
