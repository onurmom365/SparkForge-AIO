# Native UX evaluation and improvement plan

## Objective

SparkForge should make common ZeroSpark work feel smaller than the underlying schema. The interface should expose the next useful action, keep related choices together, show which object is being edited, and reserve raw fields for users who intentionally enter Advanced mode.

This evaluation is based on the recovered native source, the current Quick Build workflows, and observed interaction problems reported during release-candidate testing.

## Design rules

1. **Keep the master choice and its modifiers together.** A donor substitution belongs inside the donor card it modifies.
2. **Prefer visible common actions over hidden menus.** Expanders are for uncommon or risky details, not the normal completion path.
3. **Use progressive disclosure, not a wall of fields.** Simple mode shows supported defaults; Advanced mode exposes raw and experimental overrides.
4. **Make selection state unmistakable.** Every editor must name the character, node, route, file, or package it will change.
5. **Report every action.** Apply, import, recommend, validate, and export must produce visible success or failure status.
6. **Prevent errors near the field.** Conflict, range, and required-field guidance belongs beside the affected choice.
7. **Keep high-frequency work inside one viewport where practical.** Group compatible fields in columns and avoid repeated explanatory paragraphs.
8. **Support hover and keyboard discovery.** Concise tooltips supplement visible labels; keyboard focus must remain obvious in both themes.
9. **Do not make safety expensive.** Preview, undo, recovery, and validation should stay close to the action they protect.
10. **Keep language user-centered.** Use “character to customize,” “route,” “return to base,” and controller-button names before internal JSON terminology.

## Implemented in this pass

- Replaced the Windows-default tab-header rendering with a theme-owned template. Normal, hovered, selected, focused, and disabled tab text now uses explicit SparkForge colors in both themes.
- Moved every Customize Character move-slot substitution into the donor card it affects. No normal substitution requires opening a secondary menu.
- Reorganized chain route fields into compact pairs: panel/slot, animation/overwrite, and blast cost/HP recovery.
- Added contextual hover help to ambiguous chain fields and donor actions.
- Constrained the route editor to the graph viewport and captured its mouse wheel so route scrolling no longer moves the surrounding Quick Build page.
- Replaced the Quick Build task rail with a large, compact workflow launcher.
- Added four-screen Fusion and Clone guidance with one decision group per screen.
- Replaced the default free-form transformation canvas with a five-step Chain Wizard for start/import, chain shape, one route, route options, and review/continuation.
- Added a compact route map, immediate indexed/draft conflict state, explicit terminal-result selection, and follow-up customization for any ending character.
- Kept the free-form canvas as an Advanced view backed by the same graph document.
- Added indexed matching-file discovery and one-click, read-only Chain Wizard loading from the character catalog.
- Made the configured CSS catalogs authoritative for mod roster names and visibility; normal mods remain visible, the CSS-hidden preference persists, and JSON-only utility IDs no longer create catalog noise.
- Made Chain Wizard reset clear both its combined session and graph, and made new branches begin at the next clockwise supported slot.
- Put precise indexed-conflict feedback, a smart fix, manual editing, and explicit acknowledgement beside the route being configured.
- Added a single-file Diagnostics repair flow with exact preview, guarded approval, automatic backup, and adjacent restore. Bulk repair remains intentionally unavailable.
- Added character sorting by name, ID, and Vanilla/DLC/Mod roster.
- Replaced duplicated ascending/descending sort entries with one field selector and one direction button in the catalog and reusable picker; added adjacent clear controls to high-value searches.
- Expanded Clone step 3 into base-copy or customized-copy modes. Both produce the complete known-good clone baseline in the initial flow; customized mode overlays selected donors without dropping the base character's unaltered fields or requiring a follow-up section.
- Grouped Diagnostics conflicts by source character card, then kept the exact reason, affected files, proposed fix, backup, and restore controls in the selected-character review.
- Made aura and clone donors explicitly searchable, expanded always-aura choices to the complete 31-key reference with exact keys and effect descriptions, removed the unsupported level-5 choice, placed move substitution flags on their parent donor rows, and removed the Clone Wizard’s nested scrollbar.
- Added a searchable Field Guide reference for all eight known accessory IDs with development-only warnings; withheld automatic accessory, stage, and BGM generation where the current action schema and fixtures do not prove a safe writer.
- Reworked Duplicates and Transform Map into master/detail diagnostic views with plain-language purpose, selected-file evidence, and route-specific visual feedback.
- Added a composable build session: completed sections can flow into optional aura, attack, animation, costume/UI, audio, or transformation work and export as one JSON, using sparse edits for existing characters and a complete recipe for new clones.
- Added **Edit loaded JSON** routing: clone, transformation, and fusion recipes enter the matching wizard automatically, while mixed files present two clear choices and retain the source as an unchanged in-memory working copy.
- Prefilled existing clone recipes in the Clone Wizard without renaming entries, duplicating companion actions, or dropping unknown fields; modded move donors now carry a nearby runtime-compatibility warning.
- Carried a loaded JSON's existing stem into the export package/build name, placed clone intro and character-select animation choices together, and added controller-button hints anywhere ordinary move slots are chosen.
- Tightened the move-donor warning to reflect observed DLC/mod runtime fallback without claiming that every custom combination fails.
- Removed the duplicate export dialog from the completed-workflow path. The final wizard step now validates and exports directly, while the package-name field appears only for package output.
- Added Vanilla, DLC, and Mod tags to catalog results, character cards, and the picker.
- Split the redundant transformation example into a two-link forward chain and a separate transformation-with-revert starter.
- Added this evaluation and a task-oriented user guide.

## Priority findings

### P0 — release blockers

| Area | Finding | Acceptance condition | Status |
|---|---|---|---|
| Theme | System tab rendering could produce unreadable top-level and nested tab labels in dark mode. | Every tab state has explicit foreground/background contrast and keyboard focus. | Implemented |
| Chain editor | Nested wheel input escaped the route editor and moved the surrounding page. | Wheel input over route fields scrolls only that field pane until its boundary. | Implemented |
| Customize | Move substitutions were separated from their donor fields behind an Expander. | A donor and every modifier that changes its source slot are adjacent. | Implemented |
| Feedback | The edited graph route could be confused with the next source/result pair. | The route pane names the selected line and says that edits apply immediately. | Implemented |

### P1 — next focused usability milestone

| Area | Current friction | Recommended change |
|---|---|---|
| First run | Optional dependency paths are discoverable but newcomers must know to visit Settings. | Offer a dismissible first-run setup wizard: detect paths, explain optional integrations, test selected locations, finish with Refresh Catalog. Keep a **Run setup again** action in Settings. |
| Quick Build entry | A long flat task list made the product look larger than the next task. | **Implemented:** large workflow cards replace the rail and carry visible task categories. The current combined-build count stays visible. |
| Main window help | Static audit found 143 button/input declarations in `MainWindow.xaml` but only 16 explicit tooltips. | Add field-specific help to destructive, path, template, diagnostics, and package actions first. Do not add tooltips that merely repeat a button label. |
| Character picker | Filters, results, preview, and manual IDs compete for space. | Put search and source filters in one compact header; keep manual ID as an always-visible fallback row; add a right-click action menu for common destinations. |
| Character page | Eleven actions compete equally after selecting a character. | Group into **Create**, **Change**, and **Connect**; make the last-used or recommended action primary while keeping every action one click away. |
| Validation | Some findings are summarized away from their fields. | Add inline error text and focus the first invalid field when validation fails. Preserve the full finding list for advanced review. |
| Export | Users must mentally track what will be written. | **Partially implemented:** the final wizard step exports directly and hides package-only fields for non-package output. Add a compact persistent “Will export” summary with destination, JSON name, action count, and overwrite behavior. |
| Resources | Search works, but the guide body is plain text. | Add related-article links and task launch buttons such as **Open Transformation Chain**. Keep examples separate from personal templates. |

### P2 — depth without clutter

- Add route and node context menus:
  - node: **Use as source**, **Use as result**, **Pin as chain start**, **Add revert**, **Replace character**;
  - line: **Edit route**, **Use suggested free slot**, **Duplicate**, **Add reverse route**, **Delete**.
- Draw small portraits inside graph nodes when a reliable image is available; preserve names and IDs so the graph remains useful without images.
- Persist splitter positions and the last task while providing **Reset layout**.
- Add keyboard shortcuts for preview, validate, undo, fit graph, search, and export.
- Add an optional first-chain tour that points to source, result, selected line, route editor, conflict check, and export. It must be dismissible and never reappear unless requested.
- Add accessibility automation names to custom graph actions and verify navigation with keyboard-only and high-DPI layouts.

## Wizard guidance

A Windows-style wizard helps when steps have real prerequisites or a safe order. It is now used for Clone, Fusion, and Transformation Chains, and remains appropriate for:

- first-run dependency discovery;
- the first package/export setup;
- an optional beginner transformation walkthrough.

It does not replace the normal Quick Build workspace. Repeat users can enter any focused tool from the launcher. The Chain Wizard keeps the free-form canvas available as an Advanced view, and every guided path ends in the same combined-build review and export surface.

## Documentation model

Every documented workflow should answer the same questions:

1. What does this change?
2. Which character or file is the target?
3. Which fields are required?
4. What is omitted when left blank?
5. What JSON fields are generated?
6. What compatibility or dependency can still make it fail in game?
7. How do I undo or recover?
8. What visible status proves the action succeeded?

The in-app article should give the short answer. `docs/USER_GUIDE.md` provides the task walkthrough. Schema and architecture documents remain the source for implementation-level detail.

## Screen-specific target state

- **Home:** recent project/package, one recommended next action, and first-run setup status.
- **Characters:** search-first catalog, compact selected-character summary, grouped one-click actions.
- **Quick Build:** grouped task entry, one clear target, common fields visible, advanced fields collapsed, persistent status and preview/export.
- **Files & Package:** destination and overwrite behavior visible before the action; recovery kept nearby.
- **Diagnostics:** finding severity, affected item, recommended correction, and safe action in one row.
- **Resources:** searchable articles, related tasks, clean templates, and no user-specific source paths.
- **Settings:** optional integrations grouped by purpose with detected/configured/unavailable states and a setup wizard entry point.

## Verification checklist

- Tab text remains readable in Light and Dark themes in normal, hover, selected, disabled, and keyboard-focus states.
- A common Customize Character donor/substitution edit requires no Expander.
- A selected wizard route can be identified and edited without reconnecting it.
- Straight and branching chains can be built without opening the Advanced graph.
- Every indexed character reference shows its filename and transformation files can be loaded without a disk write.
- Route-pane wheel input does not scroll the outer page.
- Simple mode never offers unsupported SlotNumber values.
- Every command that changes state reports success, refusal, or a concrete next step.
- Common work fits at 100%, 125%, and 150% Windows scaling without horizontal clipping.
- Keyboard-only navigation reaches every primary action with a visible focus state.
