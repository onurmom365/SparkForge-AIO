using System;
using System.Collections.Concurrent;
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
using SparkForge.Core.Schemas;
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

    private static readonly HashSet<string> CharacterFieldNames = BuildCharacterFieldNames();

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
        string[] roots = (from path in new string[2] { settings.ZeroSparkJsonFolder, settings.UnverumModsRoot }.Concat(settings.CustomScanRoots)
                          where !string.IsNullOrWhiteSpace(path) && Directory.Exists(path)
                          select Path.GetFullPath(path)).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
        await MergeJsonIdsAsync(records, roots, progress, warnings, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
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
                                where query.IncludeHidden || !record.IsHidden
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
                    string text = jsonObject["CharacterID"]?.GetValue<string>();
                    if (text != null && text.Length > 0)
                    {
                        string text2 = jsonObject["Name"]?.GetValue<string>()?.Trim();
                        int? sortOrder = TryGetInt(jsonObject["SortID"]);
                        Merge(records, new CharacterRecord(text.Trim(), string.IsNullOrWhiteSpace(text2) ? text.Trim() : text2, null, null, source, Path.GetFullPath(path), records.ContainsKey(text), !records.ContainsKey(text), new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(source), sortOrder, hidden, chrono));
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

    private async Task MergeJsonIdsAsync(Dictionary<string, CharacterRecord> records, IReadOnlyList<string> roots, IProgress<CharacterCatalogProgress>? progress, List<string> warnings, CancellationToken cancellationToken)
    {
        List<string> paths = new List<string>();
        foreach (string root in roots)
        {
            try
            {
                paths.AddRange(Directory.EnumerateFiles(root, "*.json", SearchOption.AllDirectories));
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
                warnings.Add("Character-ID discovery could not enumerate " + root + ": " + ex.Message);
            }
        }
        ConcurrentDictionary<string, string> discovered = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        ConcurrentBag<string> errors = new ConcurrentBag<string>();
        int completed = 0;
        await Parallel.ForEachAsync(paths.Distinct<string>(StringComparer.OrdinalIgnoreCase), new ParallelOptions
        {
            CancellationToken = cancellationToken,
            MaxDegreeOfParallelism = 4
        }, async delegate (string path, CancellationToken token)
        {
            try
            {
                byte[] array = await File.ReadAllBytesAsync(path, token).ConfigureAwait(continueOnCapturedContext: false);
                FindCharacterIds(documents.Load(array).Root, discovered, path);
            }
            catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException || ex2 is JsonException || ex2 is JsonDocumentFormatException || ex2 is InvalidOperationException) ? 1 : 0) != 0)
            {
                if (errors.Count < 20)
                {
                    errors.Add(path + ": " + ex2.Message);
                }
            }
            finally
            {
                int num = Interlocked.Increment(ref completed);
                if (num == paths.Count || num % 50 == 0)
                {
                    progress?.Report(new CharacterCatalogProgress("Associated JSON IDs", num, paths.Count, path));
                }
            }
        }).ConfigureAwait(continueOnCapturedContext: false);
        foreach (KeyValuePair<string, string> item in discovered)
        {
            if (records.TryGetValue(item.Key, out CharacterRecord value))
            {
                Merge(records, value with
                {
                    Source = value.Source,
                    SourcePath = value.SourcePath,
                    Sources = UnionSources(value, CharacterSource.JsonMod)
                });
            }
            else
            {
                Merge(records, new CharacterRecord(
                    item.Key,
                    item.Key,
                    null,
                    null,
                    CharacterSource.JsonMod,
                    item.Value,
                    IsVanilla: false,
                    IsCustom: true,
                    new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(CharacterSource.JsonMod),
                    RosterKind: CharacterRosterKind.Mod));
            }
        }
        if (!errors.IsEmpty)
        {
            warnings.Add($"{errors.Count} JSON file(s) could not be indexed; other catalog sources remain available.");
        }
    }

    private static void FindCharacterIds(JsonNode? node, ConcurrentDictionary<string, string> discovered, string path)
    {
        if (node is JsonObject jsonObject)
        {
            {
                foreach (KeyValuePair<string, JsonNode> item in jsonObject)
                {
                    if (CharacterFieldNames.Contains(item.Key))
                    {
                        if (item.Value is JsonValue jsonValue && jsonValue.TryGetValue<string>(out string value) && LooksCharacterId(value))
                        {
                            discovered.TryAdd(value, path);
                        }
                        else if (item.Value is JsonArray source)
                        {
                            foreach (JsonValue item2 in source.OfType<JsonValue>())
                            {
                                if (item2.TryGetValue<string>(out string value2) && LooksCharacterId(value2))
                                {
                                    discovered.TryAdd(value2, path);
                                }
                            }
                        }
                    }
                    FindCharacterIds(item.Value, discovered, path);
                }
                return;
            }
        }
        if (!(node is JsonArray jsonArray))
        {
            return;
        }
        foreach (JsonNode item3 in jsonArray)
        {
            FindCharacterIds(item3, discovered, path);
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

    private static CharacterSource[] UnionSources(CharacterRecord record, CharacterSource source)
    {
        return (record.Sources ?? new global::_003C_003Ez__ReadOnlySingleElementList<CharacterSource>(record.Source)).Append(source).Distinct().ToArray();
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

    private static bool LooksCharacterId(string value)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length <= 160 && value.Any(char.IsDigit))
        {
            return value.All(delegate (char character)
            {
                bool flag = char.IsLetterOrDigit(character);
                if (!flag)
                {
                    bool flag2 = ((character == '-' || character == '_') ? true : false);
                    flag = flag2;
                }
                return flag;
            });
        }
        return false;
    }

    private static bool LooksVanillaId(string value)
    {
        if (value.Length == 7 && value[4] == '_')
        {
            return value.Where((char _, int index) => index != 4).All(char.IsDigit);
        }
        return false;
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

    private static HashSet<string> BuildCharacterFieldNames()
    {
        return (from field in ZeroSparkActionSchemas.All.SelectMany((ActionSchema schema) => schema.Fields)
                where field.CharacterPickerApplicable
                select field.JsonName).Concat(new global::_003C_003Ez__ReadOnlyArray<string>(new string[4] { "ResultingCharacter", "SupportCharacter", "CopyPart1TransformationAnimationFrom", "CopyPart2TransformationAnimationFrom" })).ToHashSet<string>(StringComparer.Ordinal);
    }
}
