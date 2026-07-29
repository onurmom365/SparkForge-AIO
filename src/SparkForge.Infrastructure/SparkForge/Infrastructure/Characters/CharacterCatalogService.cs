using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Json;
using SparkForge.Core.Persistence;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Characters;

public sealed class CharacterCatalogService : ICharacterCatalogService
{
    private sealed record VanillaRow(string Name, string Id);

    private const string VanillaResource = "SparkForge.Data.VanillaCharacters.json";

    private const string DlcResource = "SparkForge.Data.KnownDlcCharacterIds.json";

    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IJsonDocumentService documents;

    private readonly Assembly resources;

    private readonly IAtomicJsonFileWriter? writer;

    public CharacterCatalogService(IJsonDocumentService documents, Assembly? resourceAssembly = null, IAtomicJsonFileWriter? writer = null)
    {
        this.documents = documents ?? throw new ArgumentNullException("documents");
        resources = resourceAssembly ?? typeof(CharacterCatalogService).Assembly;
        this.writer = writer;
    }

    public async Task<CharacterCatalogSnapshot> LoadAsync(SparkForgeSettings settings, IProgress<CharacterCatalogProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(settings, "settings");
        List<string> warnings = new List<string>();
        Dictionary<string, CharacterRecord> records = LoadVanilla();
        progress?.Report(new CharacterCatalogProgress("Authoritative vanilla roster", records.Count, records.Count));
        await MergeCssAsync(records, settings.CssConfigPath, CharacterSource.CssConfig, hidden: false, chrono: false, warnings, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await MergeCssAsync(records, settings.CssHiddenPath, CharacterSource.CssHidden, hidden: true, chrono: false, warnings, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await MergeCssAsync(records, settings.CssChronoPath, CharacterSource.CssChrono, hidden: false, chrono: true, warnings, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await MergeCustomCatalogAsync(records, settings.CustomCatalogPath, warnings, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        CharacterRecord[] array = records.Values.OrderBy((CharacterRecord record) => record.SortOrder ?? int.MaxValue).ThenBy<CharacterRecord, string>((CharacterRecord record) => record.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy<CharacterRecord, string>((CharacterRecord record) => record.Id, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        Dictionary<CharacterSource, int> sourceCounts = (from source in array.SelectMany((CharacterRecord record) => record.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(record.Source))
                                                         group source by source).ToDictionary((IGrouping<CharacterSource, CharacterSource> group) => group.Key, (IGrouping<CharacterSource, CharacterSource> group) => group.Count());
        return new CharacterCatalogSnapshot(array, warnings, sourceCounts, DateTimeOffset.UtcNow, warnings.Count > 0);
    }

    public IReadOnlyList<CharacterRecord> Search(CharacterCatalogSnapshot catalog, CharacterSearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(catalog, "catalog");
        ArgumentNullException.ThrowIfNull(query, "query");
        string normalized = Normalize(query.Text);
        string exactId = query.Text.Trim();
        return (from result in (from record in catalog.Characters
                                where query.IncludeVanilla || record.RosterKind != CharacterRosterKind.Vanilla
                                where query.IncludeDlc || record.RosterKind != CharacterRosterKind.Dlc
                                where query.IncludeModded || record.RosterKind != CharacterRosterKind.Mod
                                where query.IncludeHidden || !record.IsHidden || record.Id.Equals(exactId, StringComparison.OrdinalIgnoreCase)
                                where query.IncludeChrono || !record.IsChrono
                                where query.Sources == null || (record.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(record.Source)).Any(query.Sources.Contains)
                                select new
                                {
                                    Record = record,
                                    Score = Score(record, normalized, exactId)
                                } into result
                                where string.IsNullOrEmpty(normalized) || result.Score > 0
                                orderby result.Score descending, result.Record.SortOrder ?? int.MaxValue
                                select result).ThenBy(result => result.Record.Name, StringComparer.CurrentCultureIgnoreCase).Take(Math.Clamp(query.MaximumResults, 1, 2000))
                select result.Record).ToArray();
    }

    public CharacterRecord CreateManual(string id, string? name = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id, "id");
        string text = id.Trim();
        return new CharacterRecord(
            text,
            string.IsNullOrWhiteSpace(name) ? text : name.Trim(),
            null,
            null,
            CharacterSource.Manual,
            null,
            IsVanilla: false,
            IsCustom: true,
            new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(CharacterSource.Manual),
            RosterKind: CharacterRosterKind.Mod);
    }

    public async Task<IReadOnlyList<CharacterRecord>> ImportCustomAsync(string path, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        IReadOnlyList<CharacterRecord> result;
        await using (FileStream stream = new FileStream(Path.GetFullPath(path), FileMode.Open, FileAccess.Read, FileShare.Read, 4096, FileOptions.Asynchronous | FileOptions.SequentialScan))
        {
            VanillaRow[] source = (await JsonSerializer.DeserializeAsync<VanillaRow[]>((Stream)stream, SerializerOptions, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) ?? throw new InvalidDataException("The custom catalog contains null instead of an array.");
            result = source.Select((VanillaRow row) => CreateManual(row.Id, row.Name) with
            {
                Source = CharacterSource.Custom,
                IsCustom = true,
                Sources = new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(CharacterSource.Custom),
                SourcePath = Path.GetFullPath(path)
            }).ToArray();
        }
        return result;
    }

    public async Task ExportCustomAsync(string path, IReadOnlyList<CharacterRecord> characters, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        ArgumentNullException.ThrowIfNull(characters, "characters");
        if (writer == null)
        {
            throw new InvalidOperationException("A persistence writer is required to export a custom catalog.");
        }
        JsonNode document = JsonSerializer.SerializeToNode(characters.Select((CharacterRecord character) => new VanillaRow(character.Name, character.Id)).ToArray(), SerializerOptions) ?? throw new InvalidDataException("The custom catalog could not be serialized.");
        AtomicJsonWriteResult atomicJsonWriteResult = await writer.WriteAsync(new AtomicJsonWriteRequest(Path.GetFullPath(path), document, File.Exists(path)), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("Custom catalog export failed (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
    }

    private async Task MergeCustomCatalogAsync(Dictionary<string, CharacterRecord> records, string? path, List<string> warnings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }
        try
        {
            foreach (CharacterRecord item in await ImportCustomAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false))
            {
                Merge(records, item);
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException || ex is InvalidDataException) ? 1 : 0) != 0)
        {
            warnings.Add("Custom catalog could not be loaded; other sources remain available: " + ex.Message);
        }
    }

    private Dictionary<string, CharacterRecord> LoadVanilla()
    {
        using Stream dlcJson = resources.GetManifestResourceStream(DlcResource) ?? throw new InvalidOperationException("Embedded DLC classification resource '" + DlcResource + "' is missing.");
        HashSet<string> dlcIds = (JsonSerializer.Deserialize<string[]>(dlcJson, SerializerOptions) ?? Array.Empty<string>())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        using Stream utf8Json = resources.GetManifestResourceStream("SparkForge.Data.VanillaCharacters.json") ?? throw new InvalidOperationException("Embedded catalog resource 'SparkForge.Data.VanillaCharacters.json' is missing.");
        return (JsonSerializer.Deserialize<VanillaRow[]>(utf8Json, SerializerOptions) ?? throw new InvalidDataException("The embedded vanilla catalog contains JSON null.")).ToDictionary<VanillaRow, string, CharacterRecord>(
            row => row.Id,
            row => new CharacterRecord(
                row.Id,
                row.Name,
                null,
                null,
                CharacterSource.AuthoritativeWorkbook,
                "Embedded authoritative roster",
                IsVanilla: true,
                IsCustom: false,
                new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(CharacterSource.AuthoritativeWorkbook),
                RosterKind: dlcIds.Contains(row.Id) ? CharacterRosterKind.Dlc : CharacterRosterKind.Vanilla),
            StringComparer.OrdinalIgnoreCase);
    }

    private async Task MergeCssAsync(Dictionary<string, CharacterRecord> records, string? path, CharacterSource source, bool hidden, bool chrono, List<string> warnings, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }
        if (!File.Exists(path))
        {
            warnings.Add($"{source} catalog is unavailable: {path}");
            return;
        }
        try
        {
            byte[] array = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            foreach (KeyValuePair<string, JsonNode> item in documents.Load(array).Root)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (item.Value is JsonObject jsonObject)
                {
                    string? idValue = TryGetString(jsonObject, "CharacterID");
                    if (!string.IsNullOrWhiteSpace(idValue))
                    {
                        string id = idValue.Trim();
                        string? configuredName = TryGetString(jsonObject, "Name")?.Trim();
                        int? sortOrder = TryGetInt(TryGetProperty(jsonObject, "SortID"));
                        bool isKnown = records.TryGetValue(id, out CharacterRecord? known);
                        string displayName = !string.IsNullOrWhiteSpace(configuredName)
                            ? configuredName
                            : known?.Name ?? "Unnamed CSS character";
                        Merge(records, new CharacterRecord(
                            id,
                            displayName,
                            null,
                            null,
                            source,
                            Path.GetFullPath(path),
                            IsVanilla: isKnown,
                            IsCustom: !isKnown,
                            new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(source),
                            sortOrder,
                            hidden,
                            chrono));
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is JsonException || ex2 is JsonDocumentFormatException || ex2 is InvalidOperationException) ? 1 : 0) != 0)
        {
            warnings.Add($"{source} catalog could not be loaded; the vanilla roster remains available: {ex2.Message}");
        }
    }

    private static void Merge(Dictionary<string, CharacterRecord> records, CharacterRecord incoming)
    {
        if (!records.TryGetValue(incoming.Id, out CharacterRecord value))
        {
            records[incoming.Id] = incoming;
            return;
        }
        CharacterSource[] sources = (value.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(value.Source)).Concat(incoming.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(incoming.Source)).Distinct().ToArray();
        records[incoming.Id] = value with
        {
            Name = ((value.IsVanilla && !string.IsNullOrWhiteSpace(value.Name)) ? value.Name : incoming.Name),
            Sources = sources,
            SortOrder = (incoming.SortOrder ?? value.SortOrder),
            IsVanilla = (value.IsVanilla || incoming.IsVanilla),
            IsCustom = (value.IsCustom || incoming.IsCustom),
            IsHidden = (value.IsHidden || incoming.IsHidden),
            IsChrono = (value.IsChrono || incoming.IsChrono),
            RosterKind = value.RosterKind != CharacterRosterKind.Mod ? value.RosterKind : incoming.RosterKind
        };
    }

    private static int Score(CharacterRecord record, string normalized, string exactId)
    {
        if (string.IsNullOrEmpty(normalized))
        {
            return 1;
        }
        if (record.Id.Equals(exactId, StringComparison.OrdinalIgnoreCase))
        {
            return 1000;
        }
        string text = Normalize(record.Id);
        string text2 = Normalize(record.Name);
        if (text2 == normalized)
        {
            return 900;
        }
        if (text.StartsWith(normalized, StringComparison.Ordinal))
        {
            return 800;
        }
        if (text2.StartsWith(normalized, StringComparison.Ordinal))
        {
            return 700;
        }
        if (text.Contains(normalized, StringComparison.Ordinal))
        {
            return 600;
        }
        if (text2.Contains(normalized, StringComparison.Ordinal))
        {
            return 500;
        }
        return 0;
    }

    private static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }
        string text = value.Normalize(NormalizationForm.FormD);
        StringBuilder stringBuilder = new StringBuilder(text.Length);
        bool flag = false;
        string text2 = text;
        foreach (char c in text2)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                if (char.IsLetterOrDigit(c))
                {
                    stringBuilder.Append(char.ToLowerInvariant(c));
                    flag = false;
                }
                else if (!flag)
                {
                    stringBuilder.Append(' ');
                    flag = true;
                }
            }
        }
        return stringBuilder.ToString().Trim();
    }

    private static JsonNode? TryGetProperty(JsonObject value, string name)
    {
        foreach (KeyValuePair<string, JsonNode?> property in value)
        {
            if (property.Key.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                return property.Value;
            }
        }
        return null;
    }

    private static string? TryGetString(JsonObject value, string name)
    {
        return TryGetProperty(value, name) is JsonValue property
               && property.TryGetValue<string>(out string? text)
            ? text
            : null;
    }

    private static int? TryGetInt(JsonNode? node)
    {
        if (node is JsonValue jsonValue)
        {
            if (jsonValue.TryGetValue<int>(out var value))
            {
                return value;
            }
            if (jsonValue.TryGetValue<string>(out string value2) && int.TryParse(value2, out value))
            {
                return value;
            }
        }
        return null;
    }

}
