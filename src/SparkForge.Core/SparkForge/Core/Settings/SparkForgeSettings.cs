using System;
using System.Collections.Generic;

namespace SparkForge.Core.Settings;

public sealed record SparkForgeSettings
{
    public int Version { get; init; } = 2;

    public string? GameRoot { get; init; }

    public string? ZeroSparkJsonFolder { get; init; }

    public string? JsonFilesPath { get; init; }

    public string? ZeroSparkPngsFolder { get; init; }

    public string? CssConfigPath { get; init; }

    public string? CssHiddenPath { get; init; }

    public string? CssChronoPath { get; init; }

    public string? CssImagesFolder { get; init; }

    public string? DpEditorConfigPath { get; init; }

    public string? DirectCharacterRendererIconsFolder { get; init; }

    public string? UnverumCharacterRendererIconsFolder { get; init; }

    public string? UnverumModsRoot { get; init; }

    public IReadOnlyList<string> CustomScanRoots { get; init; } = Array.Empty<string>();

    public IReadOnlyList<string> CustomPortraitFolders { get; init; } = Array.Empty<string>();

    public string? CustomCatalogPath { get; init; }

    public IReadOnlyList<PreviewSource> PreviewSourcePriority { get; init; } = new _003C_003Ez__ReadOnlyArray<PreviewSource>(new PreviewSource[5]
    {
        PreviewSource.ZeroSparkPng,
        PreviewSource.DirectCharacterRenderer,
        PreviewSource.UnverumCharacterRenderer,
        PreviewSource.CssOrganizer,
        PreviewSource.Legacy
    });

    public PngIconType SelectedPngIconType { get; init; }

    public SparkForgeMode Mode { get; init; }

    public BuilderDefaults BuilderDefaults { get; init; } = new BuilderDefaults();

    public string? DonorLibraryPath { get; init; }

    public bool PortableMode { get; init; }

    public bool ScanOnStartup { get; init; } = true;

    public bool CacheIndexes { get; init; } = true;

    public bool ShowHiddenCharacters { get; init; }

    public string Theme { get; init; } = "System";

    public IReadOnlyList<RecentProject> RecentProjects { get; init; } = Array.Empty<RecentProject>();

    public string? LastOpenFolder { get; init; }

    public string? LastSaveFolder { get; init; }

    public WindowPlacementSettings WindowPlacement { get; init; } = new WindowPlacementSettings();
}
