# Recovered native architecture

SparkForge is a three-project .NET 10 WPF application.

## `SparkForge.Core`

The dependency-free domain layer contains:

- ZeroSpark contracts and character/donor records,
- the composable Quick Build session and completed-section model,
- JSON parsing, semantic comparison, and document models,
- action schemas and field definitions,
- project lifecycle and persistence contracts,
- package-routing and manifest contracts, and
- application settings models.

Core does not depend on WPF or the filesystem implementation.

## `SparkForge.Infrastructure`

Infrastructure implements Core contracts for:

- schema-driven action and transformation-graph builders,
- character catalogs, portraits, and built-in donors,
- JSON indexing and diagnostics,
- atomic persistence and recovery,
- package creation, routing, templates, and `mod.json`,
- project lifecycle and settings stores, and
- Windows dependency/path discovery, logs, DP editing, icon scanning, snapshots, and upload preparation.

The built-in templates, authoritative character catalog, explicit known-DLC ID set, and donor catalog are embedded resources. Unknown catalog IDs are classified as Mod until a future roster-data update explicitly promotes them.

## `SparkForge.App`

The WPF application contains:

- command and view-model orchestration,
- reusable character selection and portrait cards,
- the launcher, guided Fusion/Clone/Transformation Chain steps, and combined-build continuation surface,
- a route-summary Chain Wizard backed by the same transformation graph document and an optional Advanced free-form canvas,
- project, diagnostics, resources, settings, and Quick Build workspaces,
- export and package dialogs, and
- light/dark theme resources.

`App` composes Core and Infrastructure services at startup. The layer direction is:

`SparkForge.App` → `SparkForge.Infrastructure` → `SparkForge.Core`

## Safety boundaries

- Normal project writes go through the JSON write pipeline.
- Atomic writes and backups are infrastructure responsibilities.
- Live-tool or game-path writes require explicit workflow confirmation.
- Portable mode confines mutable SparkForge data to the application directory.
- Tests and smoke runs must use isolated temporary or portable directories.
- Indexed or associated JSON files are imported as in-memory working copies. Loading never writes to the source path; overwrite and live-path checks remain part of the final export pipeline.
