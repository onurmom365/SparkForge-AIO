using System;
using System.IO;
using System.Linq;
using SparkForge.Core.Projects;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Projects;

public sealed class ProjectClassificationService : IProjectClassificationService
{
    private readonly SparkForgeSettings settings;

    public ProjectClassificationService(SparkForgeSettings settings)
    {
        this.settings = settings ?? throw new ArgumentNullException("settings");
    }

    public ProjectClassification Classify(string jsonPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jsonPath, "jsonPath");
        string fullPath = Path.GetFullPath(jsonPath);
        bool isInsideLiveGameTree = IsUnder(fullPath, settings.GameRoot);
        if (IsUnder(fullPath, settings.UnverumModsRoot) || HasUnverumModsSegments(fullPath))
        {
            string text = FindNearbyModJson(fullPath, settings.UnverumModsRoot);
            return new ProjectClassification(ProjectSourceMode.Unverum, (text == null) ? null : Path.GetDirectoryName(text), text, isInsideLiveGameTree);
        }
        if (IsUnder(fullPath, settings.ZeroSparkJsonFolder))
        {
            return new ProjectClassification(ProjectSourceMode.DirectZeroSpark, (settings.ZeroSparkJsonFolder == null) ? null : Path.GetFullPath(settings.ZeroSparkJsonFolder), null, isInsideLiveGameTree);
        }
        string text2 = settings.CustomScanRoots.FirstOrDefault((string root) => IsUnder(fullPath, root));
        if (text2 != null)
        {
            string text3 = FindNearbyModJson(fullPath, text2);
            return new ProjectClassification(ProjectSourceMode.Custom, (text3 == null) ? Path.GetFullPath(text2) : Path.GetDirectoryName(text3), text3, isInsideLiveGameTree);
        }
        string text4 = FindNearbyModJson(fullPath, null);
        return new ProjectClassification(ProjectSourceMode.Unknown, (text4 == null) ? null : Path.GetDirectoryName(text4), text4, isInsideLiveGameTree);
    }

    private static bool IsUnder(string path, string? root)
    {
        if (string.IsNullOrWhiteSpace(root))
        {
            return false;
        }
        try
        {
            string fullPath = Path.GetFullPath(path);
            string relativePath = Path.GetRelativePath(Path.GetFullPath(root), fullPath);
            return !Path.IsPathRooted(relativePath) && !string.Equals(relativePath, "..", StringComparison.Ordinal) && !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal);
        }
        catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
        {
            return false;
        }
    }

    private static bool HasUnverumModsSegments(string path)
    {
        string[] array = path.Split(new char[2]
        {
            Path.DirectorySeparatorChar,
            Path.AltDirectorySeparatorChar
        }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < array.Length - 1; i++)
        {
            if (string.Equals(array[i], "Unverum", StringComparison.OrdinalIgnoreCase) && string.Equals(array[i + 1], "Mods", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static string? FindNearbyModJson(string jsonPath, string? boundary)
    {
        DirectoryInfo directoryInfo = new DirectoryInfo(Path.GetDirectoryName(Path.GetFullPath(jsonPath)));
        string text = null;
        if (!string.IsNullOrWhiteSpace(boundary))
        {
            try
            {
                text = Path.GetFullPath(boundary);
            }
            catch (Exception ex) when (((ex is ArgumentException || ex is NotSupportedException) ? 1 : 0) != 0)
            {
                text = null;
            }
        }
        int num = 0;
        while (directoryInfo != null && num < 12)
        {
            string text2 = Path.Combine(directoryInfo.FullName, "mod.json");
            if (File.Exists(text2))
            {
                return text2;
            }
            if (text != null && string.Equals(directoryInfo.FullName, text, StringComparison.OrdinalIgnoreCase))
            {
                break;
            }
            num++;
            directoryInfo = directoryInfo.Parent;
        }
        return null;
    }
}
