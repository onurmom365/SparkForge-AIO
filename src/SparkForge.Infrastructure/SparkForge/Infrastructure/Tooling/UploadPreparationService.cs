using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;

namespace SparkForge.Infrastructure.Tooling;

public sealed class UploadPreparationService : IUploadPreparationService
{
    private static readonly string[] ExcludedDirectoryNames = new string[11]
    {
        "bin", "obj", ".git", ".vs", ".idea", "TestResults", "logs", "cache", "tmp", "temp",
        "backups"
    };

    private static readonly string[] ExcludedExtensions = new string[8] { ".log", ".tmp", ".bak", ".user", ".suo", ".pdb", ".py", ".pyc" };

    public UploadPreparationPreview Preview(string sourcePackage, string destination)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourcePackage, "sourcePackage");
        ArgumentException.ThrowIfNullOrWhiteSpace(destination, "destination");
        string fullPath = Path.GetFullPath(sourcePackage);
        string fullPath2 = Path.GetFullPath(destination);
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException("Package source does not exist: " + fullPath);
        }
        if (IsInside(fullPath2, fullPath))
        {
            throw new InvalidOperationException("The clean upload destination cannot be inside the source package.");
        }
        List<UploadFileDecision> list = new List<UploadFileDecision>();
        List<string> list2 = new List<string>();
        foreach (string item in Directory.EnumerateFiles(fullPath, "*", SearchOption.AllDirectories))
        {
            string relativePath = Path.GetRelativePath(fullPath, item);
            string text = ExclusionReason(item, relativePath);
            bool flag = text == null;
            if (flag && IsTextCandidate(item) && ContainsPrivateOrDevelopmentText(item))
            {
                flag = false;
                text = "Contains a local absolute path, user profile reference, credential-like token, or development-system reference.";
                list2.Add("Excluded for privacy review: " + relativePath);
            }
            if (flag && Path.GetExtension(item).Equals(".json", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllBytes(item));
                    if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
                    {
                        flag = false;
                        text = "JSON root is not an object.";
                        list2.Add("Excluded invalid JSON: " + relativePath);
                    }
                }
                catch (JsonException ex)
                {
                    flag = false;
                    text = "Invalid JSON: " + ex.Message;
                    list2.Add("Excluded invalid JSON: " + relativePath);
                }
            }
            list.Add(new UploadFileDecision(item, relativePath, flag, text ?? "Required package content."));
        }
        if (!list.Any((UploadFileDecision item) => item.Included && Path.GetExtension(item.RelativePath).Equals(".json", StringComparison.OrdinalIgnoreCase)))
        {
            list2.Add("No distributable JSON file was found.");
        }
        return new UploadPreparationPreview(fullPath, fullPath2, list, list2);
    }

    public async Task<UploadPreparationResult> PrepareAsync(UploadPreparationPreview preview, string packageName, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(preview, "preview");
        ArgumentException.ThrowIfNullOrWhiteSpace(packageName, "packageName");
        if (Directory.Exists(preview.Destination) && Directory.EnumerateFileSystemEntries(preview.Destination).Any())
        {
            throw new IOException("The clean upload destination must be empty.");
        }
        Directory.CreateDirectory(preview.Destination);
        int copied = 0;
        foreach (UploadFileDecision file in preview.Files.Where((UploadFileDecision item) => item.Included))
        {
            cancellationToken.ThrowIfCancellationRequested();
            string destination = Path.Combine(preview.Destination, file.RelativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            await CopyAsync(file.SourcePath, destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            byte[] sourceHash = await HashAsync(file.SourcePath, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            byte[] array = await HashAsync(destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            if (!CryptographicOperations.FixedTimeEquals(sourceHash, array))
            {
                throw new IOException("Prepared upload verification failed for " + file.RelativePath + ".");
            }
            copied++;
        }
        string text = packageName + "\n\nThis package contains ZeroSpark-compatible mod configuration selected by its author.\n\nInstallation\n------------\nUse the installation method appropriate for the included package layout. Keep a backup of existing configuration before replacing or registering files.\n\nDependencies\n------------\nZeroSpark-compatible loader behavior is required for the included JSON actions. Optional assets or third-party mods referenced by the JSON must be installed separately.\n\nNotes\n-----\nReview conflicts with other character, transformation, fusion, costume, UI, audio, and icon modifications before enabling the package.";
        await File.WriteAllTextAsync(Path.Combine(preview.Destination, "README.txt"), text.Replace("\r\n", "\n", StringComparison.Ordinal), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        return new UploadPreparationResult(Success: true, preview.Destination, copied + 1, preview.Warnings);
    }

    private static string? ExclusionReason(string path, string relative)
    {
        InlineArray2<char> buffer = default(InlineArray2<char>);
        buffer[0] = Path.DirectorySeparatorChar;
        buffer[1] = Path.AltDirectorySeparatorChar;
        if (relative.Split(buffer).Any((string part) => ExcludedDirectoryNames.Contains<string>(part, StringComparer.OrdinalIgnoreCase)))
        {
            return "Development, cache, log, temporary, test-result, or backup directory.";
        }
        string fileName = Path.GetFileName(path);
        if (fileName.StartsWith('.') || fileName.Equals("settings.json", StringComparison.OrdinalIgnoreCase) || fileName.Contains("backup_", StringComparison.OrdinalIgnoreCase) || fileName.Contains("test", StringComparison.OrdinalIgnoreCase))
        {
            return "Private settings, hidden metadata, backup, or test file.";
        }
        if (ExcludedExtensions.Contains<string>(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
        {
            return "Development, log, Python, debug, backup, or temporary file type.";
        }
        return null;
    }

    private static bool ContainsPrivateOrDevelopmentText(string path)
    {
        try
        {
            if (new FileInfo(path).Length > 2000000)
            {
                return false;
            }
            string text = File.ReadAllText(path);
            return text.Contains("C:\\Users\\", StringComparison.OrdinalIgnoreCase) || text.Contains("C:\\\\Users\\\\", StringComparison.OrdinalIgnoreCase) || text.Contains(Environment.UserName, StringComparison.OrdinalIgnoreCase) || text.Contains("ChatGPT", StringComparison.OrdinalIgnoreCase) || text.Contains("OpenAI", StringComparison.OrdinalIgnoreCase) || text.Contains("Codex", StringComparison.OrdinalIgnoreCase) || text.Contains("api_key", StringComparison.OrdinalIgnoreCase) || text.Contains("access_token", StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is DecoderFallbackException) ? 1 : 0) != 0)
        {
            return true;
        }
    }

    private static bool IsTextCandidate(string path)
    {
        if (!Path.GetExtension(path).Equals(".json", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(path).Equals(".txt", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(path).Equals(".md", StringComparison.OrdinalIgnoreCase) && !Path.GetExtension(path).Equals(".ini", StringComparison.OrdinalIgnoreCase))
        {
            return Path.GetExtension(path).Equals(".cfg", StringComparison.OrdinalIgnoreCase);
        }
        return true;
    }

    private static bool IsInside(string child, string parent)
    {
        string relativePath = Path.GetRelativePath(parent, child);
        if (!relativePath.StartsWith("..", StringComparison.Ordinal))
        {
            return !Path.IsPathRooted(relativePath);
        }
        return false;
    }

    private static async Task CopyAsync(string sourcePath, string destinationPath, CancellationToken cancellationToken)
    {
        await using FileStream source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        await using FileStream destination = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await source.CopyToAsync(destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await destination.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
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
}
