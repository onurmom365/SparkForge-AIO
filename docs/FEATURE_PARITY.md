# rc.2 feature-parity baseline

The recovered source contains the complete native rc.2 user-facing surface:

- project creation, open, save, save-as, recovery, and external-change handling;
- package routing, template selection, `mod.json`, JSON registration, and mirror workflows;
- native character catalog, search, portrait lookup, and optional DP editor integration;
- Quick Build tasks for clone, rename, customize character, aura/visuals, transformations, transformation chains, fusion, additional blasts, personalized attacks, costume/UI, audio, and advanced schema actions;
- guided straight/branching transformation-chain import, editing, terminal-result continuation, revert footnotes, live conflict feedback, and export, with the free-form graph retained as an Advanced view;
- diagnostics, JSON reference indexing, snapshots, document maintenance, and upload preparation;
- resources/templates, field guidance, tutorial/FAQ content, and dependency settings;
- simple/advanced modes and light/dark themes.

## Recovery discrepancies

- The original test sources and most repository documentation are missing from the GitHub repository and compiled release.
- Recovered C# source is behavior-oriented decompilation, not the original authored source.
- BAML is regenerated from semantically equivalent XAML.
- The previously compiled rc.2 release remains the authoritative behavioral fixture until replacement tests are complete.

## Approved post-recovery work

The first post-recovery release-polish batch now addresses these reported usability defects:

- the chain start is pinned and displayed independently from the source of the next route;
- creating a new route, opening an existing route, continuing from a result, and starting a new branch are explicit states;
- node and edge selection synchronize the route controls, while duplicate connections open the existing route instead of adding another;
- route edits and donor application report visible status in the route editor;
- a compact portrait strip identifies every character in the chain;
- duplicate branch panel/slot coordinates are blocking errors, and recommendations combine indexed and in-draft occupancy while remaining limited to slots 0–3;
- existing package JSON replacement is offered only after explicit confirmation and preserves `mod.json` and all other package files;
- Customize Character exposes the documented intro/select animation, Skill 1/2, Blast 1/2, Ultimate, and cross-slot substitution fields as sparse choices;
- text now inherits selected/hovered control foregrounds, and button, combo item, and tab states use theme-aware contrast.
- associated character references now show source filenames and can load complete transformation JSON documents directly into the Chain Wizard without writing to disk;
- portrait resolution now requires a complete character-ID match, preventing mod IDs such as `S_0000_11_...` from overriding vanilla `0000_11`;
- imported support-character connections are labeled as fusion connections while retaining the graph-backed editor needed to preserve reciprocal entries and unrelated JSON;
- conflict occupancy is keyed by exact source character, support/partner context, panel, and slot; exact Direct/Unverum mirrors are excluded while editing their source route;
- diagnostics ignore non-ZeroSpark JSON, collapse mirror copies and repeated coordinate rows, and distinguish same-file errors from potential cross-file findings;
- CSS Organizer fields are read case-insensitively, normal CSS mod characters retain their configured name/order and remain visible, the CSS-hidden preference persists, and JSON-only utility IDs cannot manufacture roster rows;
- the previous combined hidden/unidentified preference migrates once to the new CSS-hidden-off default so existing preview settings do not keep hidden CSS characters visible accidentally;
- Chain Wizard **Start new** clears both the combined session and graph, branches begin at the next clockwise slot, and indexed collisions offer an inline smart fix, manual choice, or explicit acknowledgement;
- Diagnostics can preview and approve one exact conflict repair at a time, create a backup before overwrite, and restore the last backup; no bulk or implicit write is performed;
- the character catalog can sort by name, ID, or Vanilla/DLC/Mod roster classification;
- catalog and picker sorting now use one field choice plus an ascending/descending toggle, and high-value searches have one-click clear controls;
- Clone asks whether to keep the complete base copy or customize selected donors; both modes write the complete known-good clone baseline in one group, official-character model/UI/audio paths are generated from the base ID, and mod-base clones require explicit manual asset paths;
- Diagnostics groups slot collisions by exact source character ID, with portrait/initials, per-character counts, reasons, and the existing guarded one-file repair;
- aura and clone donor fields expose type-to-search choices plus the filtered character picker; always-aura choices now contain the complete 31-key reference with exact Japanese keys, English effect descriptions, uncertainty notes, and no unsupported level-5 entry; clone modifier flags sit beside their parent move, and clone customization has one page scrollbar;
- the eight known accessory IDs are searchable in the Field Guide with development-only entries clearly marked, while automatic `SetAccesory` filling remains disabled until a known-good fixture proves whether the IDs belong in `ItemID` or `AccesoryCall`; stage and BGM lists remain reference-only because the documented action schema exposes no supported writer for them;
- Duplicates and Transform Map diagnostics now explain their scope and show selected-entry files, reasons, route direction, coordinates, costs, and donor/support details;
- imported connection packs can be extended while unrelated groups, unknown actions, and unknown fields remain preserved.
- loaded JSON now has a guided continuation entry point: unambiguous clone, transformation, and fusion recipes route automatically; mixed files present explicit clone-versus-connections choices; clone entry names and unknown fields remain intact during in-memory editing; the loaded filename also seeds the package/build name for overwrite export;
- clone intro and character-select animations are adjacent in the initial clone process and emit to `CustomizeCharacter` and `SetUIData` respectively; common move fields show their PlayStation/Xbox button mappings;
- DLC and modded move donors are labeled experimental and hit or miss because JSON can express the donor ID but cannot prove runtime asset compatibility or prevent fallback to the clone source or another move.

Portraits inside every Advanced graph node remain a separate follow-up; the default wizard uses a compact route map and explicit terminal-result selection instead.
