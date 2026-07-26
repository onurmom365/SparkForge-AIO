using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;

namespace SparkForge.Infrastructure.Projects;

public sealed class ProjectSnapshotService : IProjectSnapshotService
{
    private static readonly JsonSerializerOptions SerializerOptions = new JsonSerializerOptions
    {
        WriteIndented = true
    };

    public async Task<ProjectSnapshot> CaptureAsync(string name, string packageRoot, string snapshotRoot, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name, "name");
        string sourceRoot = Path.GetFullPath(packageRoot);
        string fullPath = Path.GetFullPath(snapshotRoot);
        if (!Directory.Exists(sourceRoot))
        {
            throw new DirectoryNotFoundException("Package root does not exist: " + sourceRoot);
        }
        if (IsInside(fullPath, sourceRoot))
        {
            throw new InvalidOperationException("The snapshot root cannot be inside the source package.");
        }
        string value = string.Concat(from character in name.Trim()
                                     select (!Path.GetInvalidFileNameChars().Contains(character)) ? character : '_');
        string directory = Path.Combine(fullPath, $"{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss_fff}_{value}");
        Directory.CreateDirectory(directory);
        List<SnapshotFile> files = new List<SnapshotFile>();
        try
        {
            foreach (string source in Directory.EnumerateFiles(sourceRoot, "*", SearchOption.AllDirectories))
            {
                cancellationToken.ThrowIfCancellationRequested();
                string relative = Path.GetRelativePath(sourceRoot, source);
                if (!IsTransient(relative))
                {
                    string destination = Path.Combine(directory, "files", relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(destination));
                    await CopyAsync(source, destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                    byte[] sourceHash = await HashAsync(source, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                    byte[] array = await HashAsync(destination, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                    if (!CryptographicOperations.FixedTimeEquals(sourceHash, array))
                    {
                        throw new IOException("Snapshot verification failed for " + relative + ".");
                    }
                    files.Add(new SnapshotFile(source, relative, Convert.ToHexString(sourceHash), new FileInfo(source).Length));
                }
            }
            string text = Path.Combine(directory, "snapshot.json");
            ProjectSnapshot snapshot = new ProjectSnapshot(name.Trim(), directory, DateTimeOffset.UtcNow, files, text);
            await File.WriteAllTextAsync(text, JsonSerializer.Serialize(snapshot, SerializerOptions), cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            return snapshot;
        }
        catch
        {
            if (Directory.Exists(directory))
            {
                Directory.Delete(directory, recursive: true);
            }
            throw;
        }
    }

    public async Task<IReadOnlyList<ProjectSnapshot>> ListAsync(string snapshotRoot, CancellationToken cancellationToken = default(CancellationToken))
    {
        string fullPath = Path.GetFullPath(snapshotRoot);
        if (!Directory.Exists(fullPath))
        {
            return Array.Empty<ProjectSnapshot>();
        }
        List<ProjectSnapshot> output = new List<ProjectSnapshot>();
        foreach (string item in Directory.EnumerateFiles(fullPath, "snapshot.json", SearchOption.AllDirectories))
        {
            try
            {
                await using FileStream stream = new FileStream(item, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, useAsync: true);
                ProjectSnapshot projectSnapshot = await JsonSerializer.DeserializeAsync<ProjectSnapshot>((Stream)stream, (JsonSerializerOptions?)null, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
                if ((object)projectSnapshot != null)
                {
                    output.Add(projectSnapshot);
                }
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException || ex is JsonException) ? 1 : 0) != 0)
            {
            }
        }
        return output.OrderByDescending((ProjectSnapshot item) => item.CreatedUtc).ToArray();
    }

    public async Task<int> RestoreAsync(ProjectSnapshot snapshot, string destinationRoot, bool confirmedOverwrite, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(snapshot, "snapshot");
        string destination = Path.GetFullPath(destinationRoot);
        string sourceFilesRoot = Path.Combine(snapshot.Directory, "files");
        if (snapshot.Files.Select((SnapshotFile snapshotFile) => Path.Combine(destination, snapshotFile.RelativePath)).Where(File.Exists).ToArray()
            .Length != 0 && !confirmedOverwrite)
        {
            throw new InvalidOperationException("Snapshot restore would overwrite existing files and requires explicit confirmation.");
        }
        int restored = 0;
        foreach (SnapshotFile file in snapshot.Files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string source = Path.Combine(sourceFilesRoot, file.RelativePath);
            string target = Path.Combine(destination, file.RelativePath);
            bool flag = !File.Exists(source);
            if (!flag)
            {
                flag = !string.Equals(Convert.ToHexString(await HashAsync(source, cancellationToken).ConfigureAwait(continueOnCapturedContext: false)), file.Sha256, StringComparison.OrdinalIgnoreCase);
            }
            if (flag)
            {
                throw new IOException("Snapshot source verification failed for " + file.RelativePath + ".");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if (File.Exists(target))
            {
                File.Copy(target, $"{target}.backup_{DateTimeOffset.UtcNow:yyyyMMdd_HHmmss_fff}", overwrite: false);
            }
            string temporary = target + $".{Guid.NewGuid():N}.tmp";
            await CopyAsync(source, temporary, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
            File.Move(temporary, target, overwrite: true);
            restored++;
        }
        return restored;
    }

    private static bool IsTransient(string relative)
    {
        InlineArray2<char> buffer = default(InlineArray2<char>);
        buffer[0] = Path.DirectorySeparatorChar;
        buffer[1] = Path.AltDirectorySeparatorChar;
        return relative.Split(buffer).Any((string part) => part.Equals("logs", StringComparison.OrdinalIgnoreCase) || part.Equals("cache", StringComparison.OrdinalIgnoreCase) || part.Equals("temp", StringComparison.OrdinalIgnoreCase) || part.Equals("TestResults", StringComparison.OrdinalIgnoreCase));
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

    private static async Task CopyAsync(string source, string destination, CancellationToken cancellationToken)
    {
        await using FileStream input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        await using FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, useAsync: true);
        await input.CopyToAsync(output, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await output.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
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
