using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Tooling;

public sealed class DpEditorService : IDpEditorService
{
    public const int MinimumDp = 1;

    public const int MaximumDp = 10;

    private static readonly JsonSerializerOptions PreviewOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    private readonly IAtomicJsonFileWriter writer;

    public DpEditorService(IAtomicJsonFileWriter writer)
    {
        this.writer = writer ?? throw new ArgumentNullException("writer");
    }

    public async Task<DpConfigSnapshot> LoadAsync(string path, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        string fullPath = Path.GetFullPath(path);
        JsonObject jsonObject = (JsonNode.Parse(await File.ReadAllBytesAsync(fullPath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)) as JsonObject) ?? throw new InvalidDataException("The DP config root must be a JSON object.");
        List<DpEntry> list = new List<DpEntry>();
        List<string> list2 = new List<string>();
        bool usesKnownShape = true;
        foreach (KeyValuePair<string, JsonNode> item in jsonObject)
        {
            if (item.Value is JsonObject jsonObject2)
            {
                string text = ReadString(jsonObject2["CharacterID"]);
                if (text != null && text.Length > 0 && TryReadDp(jsonObject2["DP"], out var dp))
                {
                    list.Add(new DpEntry(item.Key, text, dp));
                    continue;
                }
            }
            usesKnownShape = false;
            list2.Add("'" + item.Key + "' is not the legacy Slot Info { CharacterID, DP } shape and will be preserved.");
        }
        return new DpConfigSnapshot(fullPath, list, jsonObject, list2, usesKnownShape);
    }

    public DpEditPreview Preview(DpConfigSnapshot snapshot, string characterId, int dp, bool allowExperimentalShape = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot, "snapshot");
        ArgumentException.ThrowIfNullOrWhiteSpace(characterId, "characterId");
        if ((dp < 1 || dp > 10) ? true : false)
        {
            throw new ArgumentOutOfRangeException("dp", $"DP must be between {1} and {10}.");
        }
        if (!snapshot.UsesKnownShape && !allowExperimentalShape)
        {
            throw new InvalidOperationException("This config contains an ambiguous shape. Read-only lookup remains available; enable the experimental Advanced path to preview a write.");
        }
        JsonObject jsonObject = (JsonObject)snapshot.Original.DeepClone();
        DpEntry dpEntry = snapshot.Entries.FirstOrDefault((DpEntry item) => item.CharacterId.Equals(characterId.Trim(), StringComparison.OrdinalIgnoreCase));
        string propertyName = dpEntry?.Key ?? NextKey(jsonObject);
        jsonObject[propertyName] = new JsonObject
        {
            ["CharacterID"] = characterId.Trim(),
            ["DP"] = dp.ToString(CultureInfo.InvariantCulture)
        };
        List<string> list = snapshot.Warnings.ToList();
        list.Add("DP Editor is a separate Mastaklo tool. SparkForge only edits the compatible config selected by the user.");
        return new DpEditPreview(snapshot.Path, characterId.Trim(), dpEntry?.Dp, dp, jsonObject, jsonObject.ToJsonString(PreviewOptions), !snapshot.UsesKnownShape, list);
    }

    public async Task<string?> ApplyAsync(DpEditPreview preview, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(preview, "preview");
        if (IsLikelyLivePath(preview.Path) && !confirmedLiveWrite)
        {
            throw new InvalidOperationException("Writing this live DP config requires explicit live-file confirmation.");
        }
        AtomicJsonWriteResult atomicJsonWriteResult = await writer.WriteAsync(new AtomicJsonWriteRequest(preview.Path, preview.Document, CreateBackup: true), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        if (!atomicJsonWriteResult.Success)
        {
            throw new IOException("DP config write failed (" + atomicJsonWriteResult.ErrorCode + "): " + atomicJsonWriteResult.ErrorMessage);
        }
        return atomicJsonWriteResult.BackupPath;
    }

    private static bool IsLikelyLivePath(string path)
    {
        if (!path.Contains("steamapps", StringComparison.OrdinalIgnoreCase))
        {
            return path.Contains("SparkingZERO", StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    private static string? ReadString(JsonNode? node)
    {
        if (!(node is JsonValue jsonValue))
        {
            return null;
        }
        if (!jsonValue.TryGetValue<string>(out string value))
        {
            return null;
        }
        return value;
    }

    private static bool TryReadDp(JsonNode? node, out int dp)
    {
        dp = 0;
        if (!(node is JsonValue jsonValue))
        {
            return false;
        }
        if (!jsonValue.TryGetValue<int>(out dp))
        {
            if (jsonValue.TryGetValue<string>(out string value))
            {
                return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out dp);
            }
            return false;
        }
        return true;
    }

    private static string NextKey(JsonObject document)
    {
        int num = 1;
        string text;
        while (true)
        {
            IFormatProvider invariantCulture = CultureInfo.InvariantCulture;
            DefaultInterpolatedStringHandler handler = new DefaultInterpolatedStringHandler(10, 1, invariantCulture);
            handler.AppendLiteral("Slot Info ");
            handler.AppendFormatted(num);
            text = string.Create(invariantCulture, ref handler);
            if (!document.ContainsKey(text))
            {
                break;
            }
            num++;
        }
        return text;
    }
}
