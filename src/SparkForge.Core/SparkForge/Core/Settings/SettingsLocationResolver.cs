using System;
using System.IO;

namespace SparkForge.Core.Settings;

public static class SettingsLocationResolver
{
    public const string ApplicationFolderName = "SparkForge AIO";

    public const string PortableMarkerFileName = "SparkForge.portable";

    public static SettingsLocation Resolve(string executableDirectory, bool portableMode, string? localApplicationData = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(executableDirectory, "executableDirectory");
        string text;
        if (portableMode)
        {
            text = Path.Combine(Path.GetFullPath(executableDirectory), "Data");
        }
        else
        {
            string? obj = localApplicationData ?? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(obj))
            {
                throw new InvalidOperationException("The LocalApplicationData directory is unavailable.");
            }
            text = Path.Combine(obj, "SparkForge AIO");
        }
        return new SettingsLocation(text, Path.Combine(text, "settings.json"), Path.Combine(text, "Cache"), Path.Combine(text, "Workspace"), Path.Combine(text, "Logs"), portableMode);
    }
}
