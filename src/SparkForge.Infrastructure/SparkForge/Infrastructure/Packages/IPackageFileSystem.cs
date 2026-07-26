using System.Collections.Generic;
using System.IO;

namespace SparkForge.Infrastructure.Packages;

public interface IPackageFileSystem
{
    string GetFullPath(string path);

    bool FileExists(string path);

    bool DirectoryExists(string path);

    FileAttributes GetAttributes(string path);

    IReadOnlyList<string> EnumerateFileSystemEntries(string path);

    IReadOnlyList<string> EnumerateFiles(string path, string pattern, bool recursive);

    byte[] ReadAllBytes(string path);

    void CreateDirectory(string path);

    void MoveDirectory(string sourcePath, string destinationPath);

    void DeleteDirectory(string path, bool recursive);

    void MoveFile(string sourcePath, string destinationPath);

    void DeleteFile(string path);
}
