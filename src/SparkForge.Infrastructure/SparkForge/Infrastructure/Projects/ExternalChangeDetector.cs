using System;
using System.IO;
using System.Security.Cryptography;
using SparkForge.Core.Projects;

namespace SparkForge.Infrastructure.Projects;

public sealed class ExternalChangeDetector : IExternalChangeDetector
{
    public FileFingerprint Capture(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException("The project JSON no longer exists.", fullPath);
        }
        byte[] array = ReadShared(fullPath);
        FileInfo fileInfo = new FileInfo(fullPath);
        fileInfo.Refresh();
        return new FileFingerprint(array.LongLength, fileInfo.LastWriteTimeUtc, fileInfo.CreationTimeUtc, Convert.ToHexStringLower(SHA256.HashData(array)));
    }

    public ExternalChangeResult Detect(string path, FileFingerprint baseline, bool wasPreviouslyMissing, ReadOnlySpan<byte> inMemoryDocumentBytes)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, "path");
        ArgumentNullException.ThrowIfNull(baseline, "baseline");
        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            return new ExternalChangeResult(ExternalChangeKind.Deleted, null, ContentMatchesBaseline: false, ContentMatchesInMemoryDocument: false, "The active JSON file was deleted or moved after it was loaded.");
        }
        FileFingerprint fileFingerprint = Capture(fullPath);
        string b = Convert.ToHexStringLower(SHA256.HashData(inMemoryDocumentBytes));
        bool flag = string.Equals(fileFingerprint.Sha256, baseline.Sha256, StringComparison.Ordinal);
        bool contentMatchesInMemoryDocument = string.Equals(fileFingerprint.Sha256, b, StringComparison.Ordinal);
        if (wasPreviouslyMissing)
        {
            return new ExternalChangeResult(ExternalChangeKind.Recreated, fileFingerprint, flag, contentMatchesInMemoryDocument, "The active path was recreated after the loaded file disappeared.");
        }
        if (flag)
        {
            if (fileFingerprint.Size != baseline.Size || !(fileFingerprint.LastWriteTimeUtc == baseline.LastWriteTimeUtc) || !(fileFingerprint.CreationTimeUtc == baseline.CreationTimeUtc))
            {
                return new ExternalChangeResult(ExternalChangeKind.TimestampOnly, fileFingerprint, ContentMatchesBaseline: true, contentMatchesInMemoryDocument, "File metadata changed, but the content hash is unchanged.");
            }
            return new ExternalChangeResult(ExternalChangeKind.None, fileFingerprint, ContentMatchesBaseline: true, contentMatchesInMemoryDocument, "The disk file still matches the loaded baseline.");
        }
        ExternalChangeKind externalChangeKind = ((fileFingerprint.CreationTimeUtc != baseline.CreationTimeUtc) ? ExternalChangeKind.Replaced : ExternalChangeKind.ContentChanged);
        return new ExternalChangeResult(externalChangeKind, fileFingerprint, ContentMatchesBaseline: false, contentMatchesInMemoryDocument, (externalChangeKind == ExternalChangeKind.Replaced) ? "Another file appears to have replaced the loaded JSON." : "The JSON contents changed on disk after the document was loaded.");
    }

    private static byte[] ReadShared(string path)
    {
        using FileStream fileStream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using MemoryStream memoryStream = new MemoryStream();
        fileStream.CopyTo(memoryStream);
        return memoryStream.ToArray();
    }
}
