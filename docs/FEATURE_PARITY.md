# rc.2 feature-parity baseline

The recovered source contains the complete native rc.2 user-facing surface:

- project creation, open, save, save-as, recovery, and external-change handling;
- package routing, template selection, `mod.json`, JSON registration, and mirror workflows;
- native character catalog, search, portrait lookup, and optional DP editor integration;
- Quick Build tasks for clone, rename, customize character, aura/visuals, transformations, transformation chains, fusion, additional blasts, personalized attacks, costume/UI, audio, and advanced schema actions;
- visual transformation graph import, editing, revert footnotes, undo, arrange, fit, conflict scanning, and export;
- diagnostics, JSON reference indexing, snapshots, document maintenance, and upload preparation;
- resources/templates, field guidance, tutorial/FAQ content, and dependency settings;
- simple/advanced modes and light/dark themes.

## Recovery discrepancies

- The original test sources and most repository documentation are missing from the GitHub repository and compiled release.
- Recovered C# source is behavior-oriented decompilation, not the original authored source.
- BAML is regenerated from semantically equivalent XAML.
- The previously compiled rc.2 release remains the authoritative behavioral fixture until replacement tests are complete.

## Approved post-recovery work

The next implementation batch should address the already reported usability defects without broadening into unrelated redesign:

- pin and clearly display the chain root/source;
- separate “new route” state from “selected route” editing;
- show explicit apply/save/donor feedback;
- improve branch visualization with character portraits;
- make panel/slot conflicts proactive and recommend only slots 0–3;
- fix default export-name collision/overwrite behavior;
- expand Customize Character move/animation donor coverage;
- finish dark-theme hover/selection contrast.

