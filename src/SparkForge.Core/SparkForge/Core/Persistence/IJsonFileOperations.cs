using System;
using System.Threading;
using System.Threading.Tasks;

namespace SparkForge.Core.Persistence;

public interface IJsonFileOperations
{
    string GetFullPath(string path);

    bool FileExists(string path);

    void CreateDirectory(string path);

    byte[] ReadAllBytes(string path);

    Task WriteAllBytesAndFlushAsync(string path, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);

    void CopyFile(string sourcePath, string destinationPath, bool overwrite);

    void MoveFile(string sourcePath, string destinationPath);

    void ReplaceFile(string sourcePath, string destinationPath);

    void DeleteFile(string path);
}
