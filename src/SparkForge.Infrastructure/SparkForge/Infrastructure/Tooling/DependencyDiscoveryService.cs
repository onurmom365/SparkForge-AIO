using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Win32;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Tooling;

public sealed class DependencyDiscoveryService : IDependencyDiscoveryService
{
    public IReadOnlyList<DependencyStatus> Inspect(SparkForgeSettings settings, string? selectedFeature = null)
    {
        ArgumentNullException.ThrowIfNull(settings, "settings");
        return new global::_003C_003Ez__ReadOnlyArray<DependencyStatus>(new DependencyStatus[12]
        {
            Folder("Game root", settings.GameRoot, optional: true, selectedFeature, "Package routing"),
            Folder("ZeroSpark JSON", settings.ZeroSparkJsonFolder, optional: true, selectedFeature, "Direct package routing"),
            File("JsonFiles.json", settings.JsonFilesPath, optional: true, selectedFeature, "Direct registration"),
            Folder("ZeroSpark PNGs", settings.ZeroSparkPngsFolder, optional: true, selectedFeature, "Icon manager"),
            File("CSS Organizer config", settings.CssConfigPath, optional: true, selectedFeature, "Character catalog"),
            File("CSS hidden config", settings.CssHiddenPath, optional: true, selectedFeature, "Character catalog"),
            File("CSS chrono config", settings.CssChronoPath, optional: true, selectedFeature, "Character catalog"),
            Folder("CSS images", settings.CssImagesFolder, optional: true, selectedFeature, "Portraits"),
            File("Mastaklo DP config", settings.DpEditorConfigPath, optional: true, selectedFeature, "DP Editor"),
            Folder("Character Renderer Direct icons", settings.DirectCharacterRendererIconsFolder, optional: true, selectedFeature, "Icon manager"),
            Folder("Character Renderer Unverum icons", settings.UnverumCharacterRendererIconsFolder, optional: true, selectedFeature, "Icon manager"),
            Folder("Unverum mods", settings.UnverumModsRoot, optional: true, selectedFeature, "Unverum routing")
        });
    }

    public string? DiscoverGameRoot()
    {
        List<string> list = new List<string>();
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Valve\\Steam");
                if (registryKey?.GetValue("SteamPath") is string path)
                {
                    list.Add(Path.Combine(path, "steamapps", "common", "DRAGON BALL Sparking! ZERO"));
                }
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
        }
        list.Add("C:\\Program Files (x86)\\Steam\\steamapps\\common\\DRAGON BALL Sparking! ZERO");
        list.Add("C:\\Program Files\\Steam\\steamapps\\common\\DRAGON BALL Sparking! ZERO");
        return list.FirstOrDefault(Directory.Exists);
    }

    private static DependencyStatus Folder(string name, string? path, bool optional, string? selected, string requiredFor)
    {
        return InspectPath(name, path, optional, selected, requiredFor, Directory.Exists, isFile: false);
    }

    private static DependencyStatus File(string name, string? path, bool optional, string? selected, string requiredFor)
    {
        return InspectPath(name, path, optional, selected, requiredFor, System.IO.File.Exists, isFile: true);
    }

    private static DependencyStatus InspectPath(string name, string? path, bool optional, string? selected, string requiredFor, Func<string, bool> exists, bool isFile)
    {
        bool requiredForSelectedFeature = requiredFor.Equals(selected, StringComparison.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(path))
        {
            return new DependencyStatus(name, null, DependencyState.Missing, optional, requiredForSelectedFeature, IsLivePath: false, "Not configured.");
        }
        string fullPath = Path.GetFullPath(path);
        bool flag = fullPath.Contains("SparkingZERO", StringComparison.OrdinalIgnoreCase) || fullPath.Contains("steamapps", StringComparison.OrdinalIgnoreCase);
        if (!exists(fullPath))
        {
            return new DependencyStatus(name, fullPath, DependencyState.Invalid, optional, requiredForSelectedFeature, flag, "Configured path does not exist.");
        }
        try
        {
            FileAttributes attributes = System.IO.File.GetAttributes(fullPath);
            return (attributes.HasFlag(FileAttributes.ReadOnly) || (isFile && new FileInfo(fullPath).IsReadOnly)) ? new DependencyStatus(name, fullPath, DependencyState.ReadOnly, optional, requiredForSelectedFeature, flag, "Found, but marked read-only. Read-only features remain available.") : new DependencyStatus(name, fullPath, DependencyState.Found, optional, requiredForSelectedFeature, flag, flag ? "Found in a live game/tool path." : "Found.");
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return new DependencyStatus(name, fullPath, DependencyState.Invalid, optional, requiredForSelectedFeature, flag, "Path exists but could not be inspected: " + ex.Message);
        }
    }
}
