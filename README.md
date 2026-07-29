# SparkForge AIO

SparkForge AIO is a visual Windows toolkit for creating, editing, diagnosing, and packaging ZeroSpark JSON mods for Dragon Ball: Sparking! ZERO.

## Native public preview

The native C#/.NET version is ready for public preview testing. It runs without Python while retaining guarded previews, backups, and explicit confirmation for live-write workflows.

## Download

Open the repository's **Releases** page and download:

`SparkForge-AIO-Native-Public-Preview-win-x64.zip`

Do not download the automatically generated “Source code” archives. Those contain repository contents, not the compiled Windows application.

## Installation

1. Download the complete ZIP from Releases.
2. Extract the entire folder.
3. Keep all included files and folders together.
4. Run `SparkForge.App.exe`.

Python and a separate .NET installation are not required for the self-contained Windows x64 build.

## Requirements

For generated changes to work in game, users need:

- Dragon Ball: Sparking! ZERO
- A compatible current ZeroSpark / Sparking ZERO Mod Loader setup

Optional tools such as CSS Organizer, DP Editor, Character Renderer, and Unverum provide additional functionality but are not required for every SparkForge workflow.

## Experimental warning

This release can create valid ZeroSpark JSON, but valid JSON does not guarantee that the game has every required model, animation, audio file, DLC character, dependency, or custom mod asset.

Back up existing files and test generated changes in game.

## Project status

Confirmed working during current testing includes:

- additional attack capsules;
- character-select animation borrowing;
- battle-intro animation borrowing;
- character cloning and customization;
- transformations and reciprocal fusions;
- existing JSON editing;
- Unverum and Direct ZeroSpark output; and
- conflict and diagnostic tools.

Quick Build can compose several selected changes into one sparse JSON before export. Fusion and Clone use a short guided flow, then offer optional result-character customization without saving and reopening an intermediate file.

Opened JSON files can also continue through **Edit loaded JSON**. SparkForge routes unambiguous clone, transformation, and fusion recipes to the matching wizard and asks only when a file is mixed; the source remains unchanged in memory until an explicitly approved export.

Some advanced combinations remain dependent on the installed mods, assets, donors, and loader version.

## Help and interface guidance

- [`docs/USER_GUIDE.md`](docs/USER_GUIDE.md) explains setup, character customization, branching transformation chains, panels, slots, reverts, conflicts, and export.
- [`docs/UX_EVALUATION.md`](docs/UX_EVALUATION.md) records the native interface rules, completed usability fixes, and prioritized release-polish work.
- [`docs/ROSTER_CLASSIFICATION.md`](docs/ROSTER_CLASSIFICATION.md) records the Vanilla/DLC/Mod tagging rule and the explicit DLC update process.
- The application includes searchable Field Guide, Tutorial, and FAQ articles under **Resources > Guides & FAQ**.

## Source provenance

The current source tree was reconstructed from the published `1.0.0-rc.2` native preview. Recovery evidence, limitations, and the immutable release manifest are documented under [`docs/recovery`](docs/recovery).

The published rc.2 binary and immutable manifest remain behavioral references for release verification.

## Development build

Requirements:

- Windows
- .NET SDK 10.0.302 or a compatible .NET 10 patch SDK

```powershell
dotnet restore SparkForge.sln
dotnet build SparkForge.sln -c Release --no-restore
dotnet run --project tests/SparkForge.RecoveryTests/SparkForge.RecoveryTests.csproj -c Release --no-restore
```

The application project is `src/SparkForge.App/SparkForge.App.csproj`.

Build output, private settings, logs, temporary files, test results, and recovery tooling are not versioned. Development and tests must not write to a live game installation or installed mod unless the user selects and explicitly confirms that workflow.
