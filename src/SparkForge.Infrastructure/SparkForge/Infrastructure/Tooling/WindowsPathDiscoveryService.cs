using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Text.RegularExpressions.Generated;
using Microsoft.Win32;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Tooling;

public sealed class WindowsPathDiscoveryService : IPathDiscoveryService
{
    private sealed record PathDefinition(PathSettingKind Kind, string Name, bool IsFile, bool Optional, IReadOnlyList<string> LeafNames, IReadOnlyList<string> RelativeCandidates);

    private const string GameFolderName = "DRAGON BALL Sparking! ZERO";

    private static readonly PathSettingKind[] AllKinds = Enum.GetValues<PathSettingKind>();

    private static readonly PathDefinition[] Definitions = new PathDefinition[12]
    {
        new PathDefinition(PathSettingKind.GameRoot, "Game root", IsFile: false, Optional: false, new global::_003C_003Ez__ReadOnlySingleElementList<string>("DRAGON BALL Sparking! ZERO"), Array.Empty<string>()),
        new PathDefinition(PathSettingKind.ZeroSparkJson, "ZeroSpark Json", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlySingleElementList<string>("Json"), new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "SparkingZERO\\Content\\Paks\\~mods\\ZeroSpark\\Json", "ZeroSpark\\Json", "Json" })),
        new PathDefinition(PathSettingKind.JsonFiles, "JsonFiles.json", IsFile: true, Optional: true, new global::_003C_003Ez__ReadOnlySingleElementList<string>("JsonFiles.json"), new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "SparkingZERO\\Content\\Paks\\~mods\\ZeroSpark\\JsonFiles.json", "ZeroSpark\\JsonFiles.json", "JsonFiles.json" })),
        new PathDefinition(PathSettingKind.ZeroSparkPngs, "ZeroSpark PNGs", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "PNGs", "Pngs" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "SparkingZERO\\Content\\Paks\\~mods\\ZeroSpark\\PNGs", "ZeroSpark\\PNGs" })),
        new PathDefinition(PathSettingKind.CssConfig, "CSS config", IsFile: true, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "config.json", "CSSConfig.json" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "CSSOrganizer\\config.json", "CSS Organizer\\config.json" })),
        new PathDefinition(PathSettingKind.CssHiddenConfig, "CSS hidden config", IsFile: true, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "hidden.json", "hidden_config.json" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "CSSOrganizer\\hidden.json", "CSS Organizer\\hidden.json" })),
        new PathDefinition(PathSettingKind.CssChronoConfig, "CSS chrono config", IsFile: true, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "chrono.json", "chrono_config.json" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "CSSOrganizer\\chrono.json", "CSS Organizer\\chrono.json" })),
        new PathDefinition(PathSettingKind.CssImages, "CSS images", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "Images", "images" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "CSSOrganizer\\Images", "CSS Organizer\\Images" })),
        new PathDefinition(PathSettingKind.DpEditorConfig, "DP Editor config", IsFile: true, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "DP.json", "dp_config.json", "config.json" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "DP Editor\\config.json", "Mastaklo DP Editor\\config.json" })),
        new PathDefinition(PathSettingKind.DirectCharacterRendererIcons, "Direct Character Renderer icons", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "Icons", "icons" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[4] { "SparkingZERO\\Mods\\Stages_CharacterRender_Mastaklo\\Icons", "Stages_CharacterRender_Mastaklo\\Icons", "Character Renderer\\Icons", "CharacterRenderer\\Icons" })),
        new PathDefinition(PathSettingKind.UnverumCharacterRendererIcons, "Unverum Character Renderer icons", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "Icons", "icons" }), new global::_003C_003Ez__ReadOnlyArray<string>(new string[3] { "Unverum\\Mods\\Dragon Ball Sparking! ZERO\\Stages_CharacterRender_Mastaklo\\Icons", "Stages_CharacterRender_Mastaklo\\Icons", "Mods\\DRAGON BALL Sparking! ZERO\\Character Renderer\\Icons" })),
        new PathDefinition(PathSettingKind.UnverumModsRoot, "Unverum mods root", IsFile: false, Optional: true, new global::_003C_003Ez__ReadOnlySingleElementList<string>("DRAGON BALL Sparking! ZERO"), new global::_003C_003Ez__ReadOnlyArray<string>(new string[2] { "Mods\\DRAGON BALL Sparking! ZERO", "Unverum\\Mods\\DRAGON BALL Sparking! ZERO" }))
    };

    public PathDetectionResult Detect(PathSettingKind kind, PathDetectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        ArgumentNullException.ThrowIfNull(request.Settings, "request.Settings");
        PathDefinition definition = Definition(kind);
        string text = ConfiguredPath(request.Settings, kind);
        if (!request.ReplaceValidManualPaths && Exists(text, definition.IsFile) && MatchesExpectedContext(kind, text))
        {
            return Result(definition, text, PathDetectionState.PreservedManual, "The valid configured path was preserved. Confirm replacement before auto-detection overwrites it.", Array.Empty<string>(), preserved: true);
        }
        string[] roots = DiscoverRoots(request).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
        string[] array = BuildCandidates(kind, roots, request.Settings).Distinct<string>(StringComparer.OrdinalIgnoreCase).Select(Path.GetFullPath).ToArray();
        string text2 = array.FirstOrDefault((string path) => Exists(path, definition.IsFile));
        if (text2 == null)
        {
            bool flag = !string.IsNullOrWhiteSpace(text);
            return Result(definition, text, flag ? PathDetectionState.Invalid : PathDetectionState.Missing, flag ? "The configured path is invalid and no replacement was detected." : "No matching path was detected; Browse and manual entry remain available.", array, preserved: false);
        }
        bool flag2 = IsLive(text2, kind);
        PathDetectionState state = (flag2 ? PathDetectionState.LivePath : PathDetectionState.DetectedAutomatically);
        try
        {
            FileAttributes attributes = File.GetAttributes(text2);
            if (attributes.HasFlag(FileAttributes.ReadOnly) || (definition.IsFile && new FileInfo(text2).IsReadOnly))
            {
                state = PathDetectionState.ReadOnly;
            }
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            return Result(definition, text2, PathDetectionState.Invalid, ex.Message, array, preserved: false);
        }
        return Result(definition, text2, state, flag2 ? "Detected automatically in a live game/tool path. Writes still require explicit confirmation." : "Detected automatically and validated.", array, preserved: false);
    }

    public IReadOnlyList<PathDetectionResult> DetectAll(PathDetectionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request, "request");
        List<PathDetectionResult> list = new List<PathDetectionResult>(AllKinds.Length);
        SparkForgeSettings settings = request.Settings;
        PathSettingKind[] allKinds = AllKinds;
        foreach (PathSettingKind kind in allKinds)
        {
            PathDetectionResult pathDetectionResult = Detect(kind, request with
            {
                Settings = settings
            });
            list.Add(pathDetectionResult);
            settings = WithPath(settings, kind, pathDetectionResult.Path);
        }
        return list;
    }

    private static IEnumerable<string> DiscoverRoots(PathDetectionRequest request)
    {
        if (request.SteamRoots != null)
        {
            foreach (string root in request.SteamRoots)
            {
                yield return root;
                foreach (string item in SteamLibraries(root))
                {
                    yield return item;
                }
            }
        }
        else
        {
            foreach (string root in RegistrySteamRoots())
            {
                yield return root;
                foreach (string item2 in SteamLibraries(root))
                {
                    yield return item2;
                }
            }
            yield return "C:\\Program Files (x86)\\Steam";
            yield return "C:\\Program Files\\Steam";
        }
        if (request.FallbackRoots != null)
        {
            foreach (string fallbackRoot in request.FallbackRoots)
            {
                yield return fallbackRoot;
            }
        }
        if (!string.IsNullOrWhiteSpace(request.Settings.GameRoot))
        {
            yield return request.Settings.GameRoot;
        }
        if (!string.IsNullOrWhiteSpace(request.Settings.UnverumModsRoot))
        {
            yield return request.Settings.UnverumModsRoot;
        }
    }

    private static IEnumerable<string> RegistrySteamRoots()
    {
        if (!OperatingSystem.IsWindows())
        {
            yield break;
        }
        (RegistryKey, string, string)[] array = new (RegistryKey, string, string)[3]
        {
            (Registry.CurrentUser, "Software\\Valve\\Steam", "SteamPath"),
            (Registry.LocalMachine, "SOFTWARE\\WOW6432Node\\Valve\\Steam", "InstallPath"),
            (Registry.LocalMachine, "SOFTWARE\\Valve\\Steam", "InstallPath")
        };
        (RegistryKey, string, string)[] array2 = array;
        for (int i = 0; i < array2.Length; i++)
        {
            (RegistryKey, string, string) tuple = array2[i];
            RegistryKey item = tuple.Item1;
            string item2 = tuple.Item2;
            string item3 = tuple.Item3;
            string text = null;
            try
            {
                using RegistryKey registryKey = item.OpenSubKey(item2);
                text = registryKey?.GetValue(item3) as string;
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
            }
            if (!string.IsNullOrWhiteSpace(text))
            {
                yield return text;
            }
        }
    }

    private static IEnumerable<string> SteamLibraries(string steamRoot)
    {
        if (string.IsNullOrWhiteSpace(steamRoot))
        {
            yield break;
        }
        yield return steamRoot;
        string path = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
        if (!File.Exists(path))
        {
            yield break;
        }
        string input;
        try
        {
            input = File.ReadAllText(path);
        }
        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
        {
            yield break;
        }
        foreach (Match item in LibraryPathRegex().Matches(input))
        {
            yield return item.Groups[1].Value.Replace("\\\\", "\\", StringComparison.Ordinal);
        }
    }

    private static IEnumerable<string> BuildCandidates(PathSettingKind kind, IReadOnlyList<string> roots, SparkForgeSettings settings)
    {
        string[] array = (from item in roots.SelectMany(GameCandidates).Append<string>(settings.GameRoot ?? string.Empty)
                          where !string.IsNullOrWhiteSpace(item)
                          select item).Distinct<string>(StringComparer.OrdinalIgnoreCase).ToArray();
        if (kind == PathSettingKind.GameRoot)
        {
            return array;
        }
        IReadOnlyList<string> relative = Definition(kind).RelativeCandidates;
        List<string> list = array.SelectMany((string path) => relative.Select((string path2) => Path.Combine(path, path2))).ToList();
        PathDefinition definition = Definition(kind);
        if (list.Any((string path) => Exists(path, definition.IsFile)))
        {
            return list;
        }
        foreach (string root in roots.Where((string item) => !string.IsNullOrWhiteSpace(item)))
        {
            list.AddRange(relative.Select((string path) => Path.Combine(root, path)));
            list.AddRange(FindByLeaf(root, definition, kind));
        }
        return list;
    }

    private static IEnumerable<string> GameCandidates(string root)
    {
        if (!string.IsNullOrWhiteSpace(root))
        {
            string full = Path.GetFullPath(root);
            if (Path.GetFileName(full).Equals("DRAGON BALL Sparking! ZERO", StringComparison.OrdinalIgnoreCase))
            {
                yield return full;
            }
            yield return Path.Combine(full, "steamapps", "common", "DRAGON BALL Sparking! ZERO");
            yield return Path.Combine(full, "common", "DRAGON BALL Sparking! ZERO");
            yield return Path.Combine(full, "DRAGON BALL Sparking! ZERO");
        }
    }

    private static IEnumerable<string> FindByLeaf(string root, PathDefinition definition, PathSettingKind kind)
    {
        if (!Directory.Exists(root))
        {
            yield break;
        }
        Queue<(string Path, int Depth)> pending = new Queue<(string, int)>();
        pending.Enqueue((Path.GetFullPath(root), 0));
        int visited = 0;
        while (pending.Count > 0 && visited < 4000)
        {
            (string Path, int Depth) current = pending.Dequeue();
            visited++;
            IEnumerable<string> enumerable;
            try
            {
                enumerable = (definition.IsFile ? Directory.EnumerateFiles(current.Path) : Directory.EnumerateDirectories(current.Path));
            }
            catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
                continue;
            }
            foreach (string item in enumerable)
            {
                if (definition.LeafNames.Contains<string>(Path.GetFileName(item), StringComparer.OrdinalIgnoreCase) && MatchesExpectedContext(kind, item))
                {
                    yield return item;
                }
            }
            if (current.Depth >= 7)
            {
                continue;
            }
            try
            {
                foreach (string item2 in Directory.EnumerateDirectories(current.Path))
                {
                    pending.Enqueue((item2, current.Depth + 1));
                }
            }
            catch (Exception ex2) when (((ex2 is IOException || ex2 is UnauthorizedAccessException) ? 1 : 0) != 0)
            {
            }
        }
    }

    private static bool MatchesExpectedContext(PathSettingKind kind, string path)
    {
        if ((uint)(kind - 9) > 1u)
        {
            return true;
        }
        if (!path.Contains("Stages_CharacterRender_Mastaklo", StringComparison.OrdinalIgnoreCase) && !path.Contains("Character Renderer", StringComparison.OrdinalIgnoreCase) && !path.Contains("CharacterRenderer", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }
        if (kind != PathSettingKind.UnverumCharacterRendererIcons)
        {
            return !path.Contains($"{Path.DirectorySeparatorChar}Unverum{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
        }
        return path.Contains($"{Path.DirectorySeparatorChar}Unverum{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase);
    }

    private static PathDetectionResult Result(PathDefinition definition, string? path, PathDetectionState state, string detail, IReadOnlyList<string> candidates, bool preserved)
    {
        return new PathDetectionResult(definition.Kind, definition.Name, string.IsNullOrWhiteSpace(path) ? null : Path.GetFullPath(path), state, definition.IsFile, definition.Optional, IsLive(path, definition.Kind), preserved, detail, candidates);
    }

    private static bool Exists(string? path, bool file)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            if (!file)
            {
                return Directory.Exists(path);
            }
            return File.Exists(path);
        }
        return false;
    }

    private static bool IsLive(string? path, PathSettingKind kind)
    {
        if (!string.IsNullOrWhiteSpace(path))
        {
            if (kind != PathSettingKind.UnverumModsRoot)
            {
                if (!path.Contains("steamapps", StringComparison.OrdinalIgnoreCase) && !path.Contains("SparkingZERO", StringComparison.OrdinalIgnoreCase))
                {
                    return path.Contains("DRAGON BALL Sparking! ZERO", StringComparison.OrdinalIgnoreCase);
                }
                return true;
            }
            return false;
        }
        return false;
    }

    private static string? ConfiguredPath(SparkForgeSettings settings, PathSettingKind kind)
    {
        return kind switch
        {
            PathSettingKind.GameRoot => settings.GameRoot,
            PathSettingKind.ZeroSparkJson => settings.ZeroSparkJsonFolder,
            PathSettingKind.JsonFiles => settings.JsonFilesPath,
            PathSettingKind.ZeroSparkPngs => settings.ZeroSparkPngsFolder,
            PathSettingKind.CssConfig => settings.CssConfigPath,
            PathSettingKind.CssHiddenConfig => settings.CssHiddenPath,
            PathSettingKind.CssChronoConfig => settings.CssChronoPath,
            PathSettingKind.CssImages => settings.CssImagesFolder,
            PathSettingKind.DpEditorConfig => settings.DpEditorConfigPath,
            PathSettingKind.DirectCharacterRendererIcons => settings.DirectCharacterRendererIconsFolder,
            PathSettingKind.UnverumCharacterRendererIcons => settings.UnverumCharacterRendererIconsFolder,
            PathSettingKind.UnverumModsRoot => settings.UnverumModsRoot,
            _ => throw new ArgumentOutOfRangeException("kind", kind, null),
        };
    }

    private static SparkForgeSettings WithPath(SparkForgeSettings settings, PathSettingKind kind, string? path)
    {
        return kind switch
        {
            PathSettingKind.GameRoot => settings with
            {
                GameRoot = path
            },
            PathSettingKind.ZeroSparkJson => settings with
            {
                ZeroSparkJsonFolder = path
            },
            PathSettingKind.JsonFiles => settings with
            {
                JsonFilesPath = path
            },
            PathSettingKind.ZeroSparkPngs => settings with
            {
                ZeroSparkPngsFolder = path
            },
            PathSettingKind.CssConfig => settings with
            {
                CssConfigPath = path
            },
            PathSettingKind.CssHiddenConfig => settings with
            {
                CssHiddenPath = path
            },
            PathSettingKind.CssChronoConfig => settings with
            {
                CssChronoPath = path
            },
            PathSettingKind.CssImages => settings with
            {
                CssImagesFolder = path
            },
            PathSettingKind.DpEditorConfig => settings with
            {
                DpEditorConfigPath = path
            },
            PathSettingKind.DirectCharacterRendererIcons => settings with
            {
                DirectCharacterRendererIconsFolder = path
            },
            PathSettingKind.UnverumCharacterRendererIcons => settings with
            {
                UnverumCharacterRendererIconsFolder = path
            },
            PathSettingKind.UnverumModsRoot => settings with
            {
                UnverumModsRoot = path
            },
            _ => throw new ArgumentOutOfRangeException("kind", kind, null),
        };
    }

    private static PathDefinition Definition(PathSettingKind kind)
    {
        return Definitions.Single((PathDefinition item) => item.Kind == kind);
    }

    [GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
    private static Regex LibraryPathRegex()
    {
        return _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__LibraryPathRegex_6.Instance;
    }
}
