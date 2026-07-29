using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SparkForge.Core.Contracts;
using SparkForge.Core.Settings;

namespace SparkForge.Infrastructure.Characters;

public sealed class CharacterPortraitService : ICharacterPortraitService
{
    private sealed record PortraitRoot(PreviewSource Source, string? Path, string Label);

    private static readonly string[] ImageExtensions = new string[5] { ".png", ".jpg", ".jpeg", ".webp", ".bmp" };

    private static readonly string[] PortraitPrefixes = new string[5] { "CSSIconP1", "CSSIconP2", "HUDIconP1", "HUDIconP2", "TransformIcon" };

    private readonly ConcurrentDictionary<string, Task<string[]>> indexCache = new ConcurrentDictionary<string, Task<string[]>>(StringComparer.OrdinalIgnoreCase);

    public async Task<PortraitResolution> ResolveAsync(CharacterRecord character, SparkForgeSettings settings, CancellationToken cancellationToken = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(character, "character");
        ArgumentNullException.ThrowIfNull(settings, "settings");
        List<PortraitRoot> roots = CreateRoots(settings);
        PortraitCandidate[] array = await Task.Run(delegate
        {
            List<PortraitCandidate> list = new List<PortraitCandidate>();
            for (int i = 0; i < settings.PreviewSourcePriority.Count; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                PreviewSource source = settings.PreviewSourcePriority[i];
                PortraitRoot[] array2 = roots.Where((PortraitRoot item) => item.Source == source).ToArray();
                foreach (PortraitRoot root in array2)
                {
                    if (!string.IsNullOrWhiteSpace(root.Path) && Directory.Exists(root.Path))
                    {
                        try
                        {
                            string key = $"{Path.GetFullPath(root.Path)}|{Directory.GetLastWriteTimeUtc(root.Path).Ticks}";
                            string[] result = indexCache.GetOrAdd(key, (string _) => Task.Run(() => (from path2 in Directory.EnumerateFiles(root.Path, "*", SearchOption.AllDirectories)
                                                                                                     where ImageExtensions.Contains<string>(Path.GetExtension(path2), StringComparer.OrdinalIgnoreCase)
                                                                                                     select path2).Select(Path.GetFullPath).ToArray(), CancellationToken.None)).GetAwaiter().GetResult();
                            foreach (string path in result)
                            {
                                cancellationToken.ThrowIfCancellationRequested();
                                string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(path);
                                if (MatchesCharacterId(fileNameWithoutExtension, character.Id))
                                {
                                    string text = DetectIconType(fileNameWithoutExtension);
                                    if (settings.SelectedPngIconType == PngIconType.Any || text.Equals(settings.SelectedPngIconType.ToString(), StringComparison.OrdinalIgnoreCase) || source == PreviewSource.CssOrganizer)
                                    {
                                        list.Add(new PortraitCandidate(character.Id, path, text, root.Label, i, Exists: true));
                                    }
                                }
                            }
                        }
                        catch (Exception ex) when (((ex is IOException || ex is UnauthorizedAccessException) ? 1 : 0) != 0)
                        {
                            list.Add(new PortraitCandidate(character.Id, root.Path, settings.SelectedPngIconType.ToString(), root.Label + ": " + ex.Message, i, Exists: false));
                        }
                    }
                }
            }
            return (from candidate in list
                    orderby candidate.Priority, IconRank(candidate.IconType, settings.SelectedPngIconType)
                    select candidate).ThenBy<PortraitCandidate, string>((PortraitCandidate candidate) => candidate.Path, StringComparer.OrdinalIgnoreCase).ToArray();
        }, cancellationToken).ConfigureAwait(continueOnCapturedContext: false);
        PortraitCandidate portraitCandidate = array.FirstOrDefault((PortraitCandidate candidate) => candidate.Exists);
        if ((object)portraitCandidate == null)
        {
            return new PortraitResolution(character, null, array, "No matching image was found. SparkForge will show a text/initials fallback; manual IDs remain fully usable.", UsedFallback: true);
        }
        bool flag = portraitCandidate.Priority > 0 || !portraitCandidate.IconType.Equals(settings.SelectedPngIconType.ToString(), StringComparison.OrdinalIgnoreCase);
        string explanation = (flag ? $"Selected {portraitCandidate.Source} because higher-priority sources or the requested {settings.SelectedPngIconType} image were unavailable." : $"Selected the preferred {portraitCandidate.IconType} image from {portraitCandidate.Source}.");
        return new PortraitResolution(character, portraitCandidate, array, explanation, flag);
    }

    private static string DetectIconType(string filename)
    {
        foreach (PngIconType item in from type in Enum.GetValues<PngIconType>()
                                     where type != PngIconType.Any
                                     select type)
        {
            if (filename.Contains(item.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return item.ToString();
            }
        }
        return "Any";
    }

    private static int IconRank(string actual, PngIconType requested)
    {
        if (requested != PngIconType.Any && !actual.Equals(requested.ToString(), StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }
        return 0;
    }

    private static List<PortraitRoot> CreateRoots(SparkForgeSettings settings)
    {
        List<PortraitRoot> list = new List<PortraitRoot>();
        list.Add(new PortraitRoot(PreviewSource.ZeroSparkPng, settings.ZeroSparkPngsFolder, "ZeroSpark PNG"));
        list.Add(new PortraitRoot(PreviewSource.DirectCharacterRenderer, settings.DirectCharacterRendererIconsFolder, "Direct Character Renderer"));
        list.Add(new PortraitRoot(PreviewSource.UnverumCharacterRenderer, settings.UnverumCharacterRendererIconsFolder, "Unverum Character Renderer"));
        list.Add(new PortraitRoot(PreviewSource.CssOrganizer, settings.CssImagesFolder, "CSS Organizer"));
        list.AddRange(settings.CustomPortraitFolders.Select((string path, int index) => new PortraitRoot(PreviewSource.Legacy, path, $"Custom portrait folder {index + 1}")));
        return list;
    }

    private static bool MatchesCharacterId(string filename, string id)
    {
        if (filename.Equals(id, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        foreach (string prefix in PortraitPrefixes)
        {
            string expected = prefix + "_" + id;
            if (filename.Equals(expected, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }
}
