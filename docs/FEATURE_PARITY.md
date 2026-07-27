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
- the character catalog can sort by name, ID, or Vanilla/DLC/Mod roster classification;
- imported connection packs can be extended while unrelated groups, unknown actions, and unknown fields remain preserved.

Portraits inside every Advanced graph node remain a separate follow-up; the default wizard uses a compact route map and explicit terminal-result selection instead.
