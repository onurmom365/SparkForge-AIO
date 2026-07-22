# SparkForge AIO

SparkForge AIO is a visual Windows toolkit for creating, editing,
diagnosing, and packaging ZeroSpark JSON mods for
DRAGON BALL: Sparking! ZERO.

## Native experimental release

The native C#/.NET version is currently an experimental public preview.

The established Python version remains available on GameBanana while the
native version receives additional public testing and interface refinement.

## Download

Open the repository's **Releases** page and download:

`SparkForge-AIO-Native-Experimental-win-x64.zip`

Do not download the automatically generated “Source code” archives.
Those contain repository contents, not the compiled Windows application.

## Installation

1. Download the complete ZIP from Releases.
2. Extract the entire folder.
3. Keep all included files and folders together.
4. Run `SparkForge.App.exe`.

Python and a separate .NET installation are not required for the
self-contained Windows x64 build.

## Requirements

For generated changes to work in game, users need:

- DRAGON BALL: Sparking! ZERO
- A compatible current ZeroSpark / Sparking ZERO Mod Loader setup

Optional tools such as CSS Organizer, DP Editor, Character Renderer, and
Unverum provide additional functionality but are not required for every
SparkForge workflow.

## Experimental warning

This release can create valid ZeroSpark JSON, but valid JSON does not
guarantee that the game has every required model, animation, audio file,
DLC character, dependency, or custom mod asset.

Back up existing files and test generated changes in game.

## Project status

Confirmed working during current testing includes:

- Additional attack capsules
- Character-select animation borrowing
- Battle-intro animation borrowing
- Character cloning and customization
- Transformations and reciprocal fusions
- Existing JSON editing
- Unverum and Direct ZeroSpark output
- Conflict and diagnostic tools

Some advanced combinations remain dependent on the installed mods,
assets, donors, and loader version.
