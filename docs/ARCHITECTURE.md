# Recovered native architecture

SparkForge is a three-project .NET 10 WPF application.

## `SparkForge.Core`

The dependency-free domain layer contains:

- ZeroSpark contracts and character/donor records,
- the composable Quick Build session and completed-section model,
- JSON parsing, semantic comparison, and document models,
- action schemas and field definitions,
- loader-reference catalogs for known aura keys and accessory IDs,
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

The built-in templates, authoritative character catalog, explicit known-DLC ID set, donor catalog, and compact loader-reference catalogs are shipped with the application. Normal, hidden, and chrono CSS Organizer catalogs plus an optional explicit custom catalog extend that roster. Unknown IDs from those catalog sources are classified as Mod until a future roster-data update explicitly promotes them; IDs found only in arbitrary JSON indexes do not become roster rows.

## `SparkForge.App`

The WPF application contains:

- command and view-model orchestration,
- reusable character selection and portrait cards,
- exact-ID portrait resolution across CSS, renderer, and ZeroSpark icon conventions,
- the launcher, guided Fusion/Clone/Transformation Chain steps, and combined-build continuation surface,
- a route-summary Chain Wizard backed by the same transformation graph document and an optional Advanced free-form canvas,
- source/support-aware occupancy and mirror filtering shared by transformation-chain and fusion-connection review,
- clockwise supported-slot recommendations and explicit per-route indexed-conflict acknowledgement,
- one-file diagnostic conflict repair with in-memory preview, guarded atomic write, backup, and restore,
- character-grouped diagnostic presentation layered over source/support/panel/slot conflict records,
- master/detail duplicate and transformation-route diagnostics layered over immutable index records,
- complete clone orchestration that keeps identity, full donor-backed customization, costume, UI, and audio entries in one schema-legal group, then overlays any selected donor changes; official roster IDs derive predictable model/UI/audio paths while mod bases require explicit paths,
- project, diagnostics, resources, settings, and Quick Build workspaces,
- export and package dialogs, and
- light/dark theme resources.

`App` composes Core and Infrastructure services at startup. The layer direction is:

`SparkForge.App` → `SparkForge.Infrastructure` → `SparkForge.Core`

## Safety boundaries

- Normal project writes go through the JSON write pipeline.
- Atomic writes and backups are infrastructure responsibilities.
- Diagnostic repair is intentionally single-file and single-route: preview is read-only, apply requires approval, and restore creates another recovery point.
- Live-tool or game-path writes require explicit workflow confirmation.
- Portable mode confines mutable SparkForge data to the application directory.
- Tests and smoke runs must use isolated temporary or portable directories.
- Indexed or associated JSON files are imported as in-memory working copies. Loading never writes to the source path; overwrite and live-path checks remain part of the final export pipeline.
