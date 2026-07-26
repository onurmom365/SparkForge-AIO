using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Persistence;

namespace SparkForge.Infrastructure.Persistence;

public sealed class PhysicalJsonFileOperations : IJsonFileOperations
{
    public string GetFullPath(string path)
    {
        return Path.GetFullPath(path);
    }

    public bool FileExists(string path)
    {
        return File.Exists(path);
    }

    public void CreateDirectory(string path)
    {
        Directory.CreateDirectory(path);
    }

    public byte[] ReadAllBytes(string path)
    {
        return File.ReadAllBytes(path);
    }

    public async Task WriteAllBytesAndFlushAsync(string path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken)
    {
        FileStreamOptions options = new FileStreamOptions
        {
            Mode = FileMode.CreateNew,
            Access = FileAccess.Write,
            Share = FileShare.None,
            Options = (FileOptions.WriteThrough | FileOptions.Asynchronous)
        };
        await using FileStream stream = new FileStream(path, options);
        await stream.WriteAsync(content, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        await stream.FlushAsync(cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        stream.Flush(flushToDisk: true);
    }

    public void CopyFile(string sourcePath, string destinationPath, bool overwrite)
    {
        File.Copy(sourcePath, destinationPath, overwrite);
    }

    public void MoveFile(string sourcePath, string destinationPath)
    {
        File.Move(sourcePath, destinationPath);
    }

    public void ReplaceFile(string sourcePath, string destinationPath)
    {
        File.Replace(sourcePath, destinationPath, null, ignoreMetadataErrors: true);
    }

    public void DeleteFile(string path)
    {
        File.Delete(path);
    }
}
