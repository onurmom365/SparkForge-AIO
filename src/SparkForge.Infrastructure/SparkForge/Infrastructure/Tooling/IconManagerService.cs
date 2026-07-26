using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;

namespace SparkForge.Infrastructure.Tooling;

public sealed class IconManagerService : IIconManagerService
{
    public async Task<IReadOnlyList<IconFileRecord>> ScanAsync(IReadOnlyDictionary<string, string?> roots, string? characterId = null, IProgress<JsonIndexProgress>? progress = null, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(roots, "roots");
        (string Source, string Path)[] discovered = roots.Where<KeyValuePair<string, string>>((KeyValuePair<string, string> item) => !string.IsNullOrWhiteSpace(item.Value) && Directory.Exists(item.Value)).SelectMany((KeyValuePair<string, string> item) => from path in Directory.EnumerateFiles(item.Value, "*.png", SearchOption.AllDirectories)
                                                                                                                                                                                                                                                               select (Source: item.Key, Path: path)).ToArray();
        ConcurrentBag<IconFileRecord> output = new ConcurrentBag<IconFileRecord>();
        int completed = 0;
        await Parallel.ForEachAsync(discovered, new ParallelOptions
        {
            MaxDegreeOfParallelism = 4,
            CancellationToken = cancellationToken
        }, delegate ((string Source, string Path) item, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(item.Path);
            string value = CharacterIdPattern().Match(fileNameWithoutExtension).Value;
            if (value.Length > 0 && (string.IsNullOrWhiteSpace(characterId) || value.Equals(characterId, StringComparison.OrdinalIgnoreCase)))
            {
                FileInfo fileInfo = new FileInfo(item.Path);
                output.Add(new IconFileRecord(value, Classify(fileNameWithoutExtension), fileInfo.FullName, item.Source, fileInfo.Length, fileInfo.LastWriteTimeUtc));
            }
            int num = Interlocked.Increment(ref completed);
            if (num == discovered.Length || num % 50 == 0)
            {
                progress?.Report(new JsonIndexProgress("Scanning PNGs", num, discovered.Length, item.Path));
            }
            return ValueTask.CompletedTask;
        }).ConfigureAwait(continueOnCapturedContext: false);
        return output.OrderBy<IconFileRecord, string>((IconFileRecord item) => item.CharacterId, StringComparer.OrdinalIgnoreCase).ThenBy<IconFileRecord, string>((IconFileRecord item) => item.IconType, StringComparer.OrdinalIgnoreCase).ThenBy<IconFileRecord, string>((IconFileRecord item) => item.Path, StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public IconCopyPlan PreviewCopy(string sourcePath, string destinationFolder, bool isLiveDestination)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePath, "sourcePath");
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationFolder, "destinationFolder");
        string fullPath = Path.GetFullPath(sourcePath);
        if (!File.Exists(fullPath) || !Path.GetExtension(fullPath).Equals(".png", StringComparison.OrdinalIgnoreCase))
        {
            throw new FileNotFoundException("A source PNG is required.", fullPath);
        }
        string text = Path.Combine(Path.GetFullPath(destinationFolder), Path.GetFileName(fullPath));
        return new IconCopyPlan(fullPath, text, File.Exists(text), isLiveDestination, isLiveDestination ? "This destination is live. The loader's raw-PNG consumption may be inconsistent; in-game application is not guaranteed." : "Dry-run ready. Existing destinations are backed up before overwrite.");
    }

    public async Task<string?> ExecuteCopyAsync(IconCopyPlan plan, bool confirmedLiveWrite, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(plan, "plan");
        if (plan.IsLiveDestination && !confirmedLiveWrite)
        {
            throw new InvalidOperationException("Copying to a live icon folder requires explicit confirmation.");
        }
        string text = Path.GetDirectoryName(plan.DestinationPath) ?? throw new InvalidOperationException("The icon destination has no parent directory.");
        Directory.CreateDirectory(text);
        string temporary = Path.Combine(text, $".{Path.GetFileName(plan.DestinationPath)}.{Guid.NewGuid():N}.tmp");
        string backup = null;
        try
        {
            await using (FileStream source = new FileStream(plan.SourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
            {
                await using FileStream target = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                await source.CopyToAsync(target, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                await target.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            }
            byte[] sourceHash = await HashAsync(plan.SourcePath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            byte[] array = await HashAsync(temporary, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!CryptographicOperations.FixedTimeEquals(sourceHash, array))
            {
                throw new IOException("The staged icon did not match the source PNG.");
            }
            if (File.Exists(plan.DestinationPath))
            {
                backup = $"{plan.DestinationPath}.backup_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss_fff}";
                File.Copy(plan.DestinationPath, backup, overwrite: false);
                File.Move(temporary, plan.DestinationPath, overwrite: true);
            }
            else
            {
                File.Move(temporary, plan.DestinationPath);
            }
            return backup;
        }
        finally
        {
            if (File.Exists(temporary))
            {
                File.Delete(temporary);
            }
        }
    }

    private static async Task<byte[]> HashAsync(string path, CancellationToken cancellationToken)
    {
        byte[] result;
        await using (FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true))
        {
            result = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        }
        return result;
    }

    private static string Classify(string fileName)
    {
        string text = fileName.ToLowerInvariant();
        if (text.Contains("css", StringComparison.Ordinal) && text.Contains("p2", StringComparison.Ordinal))
        {
            return "CSS 2P";
        }
        if (text.Contains("css", StringComparison.Ordinal))
        {
            return "CSS 1P";
        }
        if (text.Contains("hud", StringComparison.Ordinal) && text.Contains("p2", StringComparison.Ordinal))
        {
            return "HUD 2P";
        }
        if (text.Contains("hud", StringComparison.Ordinal))
        {
            return "HUD 1P";
        }
        if (text.Contains("transform", StringComparison.Ordinal))
        {
            return "Transformation";
        }
        if (text.Contains("costume", StringComparison.Ordinal) || text.Contains("outfit", StringComparison.Ordinal))
        {
            return "Costume";
        }
        return "Unclassified";
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex CharacterIdPattern()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__CharacterIdPattern_5.Instance;
    }
}
