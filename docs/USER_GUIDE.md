# SparkForge native user guide

This guide describes the native SparkForge interface and the choices that most often need explanation. It complements the searchable Field Guide, Tutorials, and FAQ under **Resources > Guides & FAQ**.

## Read the interface

- **Simple mode** keeps normal, supported choices visible. Use it for routine work.
- **Advanced mode** exposes raw or experimental fields. An advanced option is not automatically safer or more compatible.
- Hover an **ⓘ**, field label, or control with a tooltip for a short explanation at the point of use.
- The status card near the current workflow reports what SparkForge changed, rejected, or recommends. Actions should not require guessing whether they worked.
- A blank optional field is normally omitted from generated JSON. Required fields are labeled or validated before export.

## First setup

Open **Settings** and review discovered paths. ZeroSpark-compatible JSON work does not require every optional integration.

- CSS Organizer and Character Renderer paths enrich names and portraits.
- Portrait filenames must match the complete character ID, either directly (`0000_11.png`) or after a supported icon prefix (`CSSIconP1_0000_11.png`). A mod ID that merely contains a vanilla ID is never used as that vanilla character's portrait.
- DP Editor enables the guarded DP workflow.
- Unverum enables its package destination.
- Exact manual character IDs remain available when an optional catalog or image source is absent.

Configure only integrations you use, then refresh the character catalog and JSON index.

## Browse the character catalog

SparkForge builds the selectable roster from the embedded Vanilla/DLC catalog, the configured normal/hidden/chrono CSS Organizer catalogs, and an optional explicit custom catalog. CSS field names are matched case-insensitively, including the normal `characterId`, `name`, and `sortId` spelling.

Normal CSS mod characters are always available when the Mod filter is enabled. **Show CSS hidden characters** controls only entries from the configured CSS hidden catalog, defaults off, and is remembered. IDs found only while indexing transformation or utility JSON do not become fake roster rows; use **Manual / custom ID** when an exact ID is intentionally absent from the configured catalogs.

Use the sort field and adjacent direction arrow to order the same list by name, character ID, or roster type in either direction. The reusable character picker has the same controls. Search boxes in the catalog, picker, donor library, and guides have an adjacent clear button.

## Build one combined JSON

Open **Quick Build** and choose a large workflow button. The old task rail is not part of the completion path.

To continue an existing file, open it and choose **Edit loaded JSON** or **Edit in Quick Build**. SparkForge detects a single clone from `CreateCharacter`, a transformation/chain from ordinary `SetTransformation` routes, and a fusion from support-character/reciprocal routes. A mixed file shows separate **Edit clone recipe** and **Edit connections** choices instead of guessing. The source is cloned into memory; its original entry names, unknown fields, and unrelated groups stay preserved. The existing filename (without `.json`) is also carried into the export package/build name so overwriting does not require retyping it. Nothing is written until explicit export, and overwriting the source requires approval and a recoverable backup.

Fusion and Clone use four short screens:

1. choose the required character or characters;
2. choose the result or new identity;
3. review the relevant options;
4. add the section, then either finish or choose **Customize more?**

The Clone Wizard always creates a complete clone recipe. **Keep the complete base copy** points every required donor-backed `CustomizeCharacter` field at the base character. **Choose what to customize** exposes intro/start-battle and character-select animation donors together, followed by documented behavior, move, aura, stat, and flag fields in three compact tabs. Intro animation is written to `CustomizeCharacter`; character-select animation is written to `SetUIData`. Selected values override the complete baseline while unselected fields keep the base character. Donor rows provide a type-to-search list plus **Search donor** for the fully filtered catalog. Related move switches such as “Use donor Blast 2” stay on the Blast 1 row, and the clone step uses the wizard’s single page scrollbar. For official vanilla and DLC bases, SparkForge fills the predictable costume icon, BPCHR, both players' face chips and character-select portraits, transformation icon, character-select animation, English/Japanese battle voices, and battle SFX paths. Mod asset names are not predictable: the wizard shows a prominent warning and requires every model, image, and audio object path before it will add a mod-base clone. Sparse output is reserved for customizing an existing character.

A ZeroSpark clone is one recipe containing several action entries. `CreateCharacter` establishes the new ID, while `CustomizeCharacter`, `SetCostume`, `SetUIData`, and `SetAudioFiles` carry fields that are not legal inside `CreateCharacter`. SparkForge keeps these entries in one clone section and one JSON group; choosing donor overrides modifies that complete `CustomizeCharacter` entry rather than adding a second sparse entry.

DLC and modded move donors are **experimental and hit or miss**. The JSON can request the donor ID, but it cannot prove that the donor's move assets are available in the receiving slot or compatible at runtime. Some combinations work; incompatible ones may fall back to the clone source's move or another move, especially when putting an Ultimate into Blast 1/2. SparkForge preserves the requested value but never labels that runtime behavior as verified. Always test DLC and modded move donors in game.

Controller hints appear beside move choices: **Blast 1** is Square on PlayStation / X on Xbox; **Blast 2** is Triangle / Y; **Skill 1** is D-pad Up or Down; and **Skill 2** is D-pad Left or Right.

Follow-up changes are added to the same in-memory document. A fusion follow-up targets the fusion result, and a clone follow-up targets the newly created clone; recipe characters are not changed. Common follow-ups include aura, attacks, intro/select animations, costume/UI, audio, and transformations.

Use **Undo last section** to remove the most recently added in-memory section. **Start new** clears both the combined build and the transformation graph; reopening Chain Wizard begins cleanly. Opening another Quick Build tool without choosing **Start new** does not discard completed sections.

A blank optional field is omitted. For example, choosing only Blast 1 does not add an empty Blast 2 or Ultimate field. Required fields and fields with established mandatory defaults are still emitted and validated.

## Customize a character

**Quick Build > Customize Character** edits the selected target; it does not create a result character.

1. Choose the character to customize.
2. Optionally choose an **Intro / battle entrance animation** donor.
3. Optionally choose a **Character-select screen animation** donor.
4. In **Move donors**, choose a donor only for each move you want to replace.
5. If the desired move is stored in another slot on that donor, use the checkbox inside the same move card.

Examples:

- Under **Skill 1**, **Use this donor's Skill 2** keeps the chosen Skill 1 donor but copies that donor's second skill.
- Under **Blast 1**, **Use this donor's Ultimate** keeps the chosen Blast 1 donor but copies the donor's ultimate into the target's first blast slot.

Every substitution requires the donor in the same card. Unselected donor fields and unchecked substitution flags are omitted.

## Choose aura data

**Quick Build > Aura / Visuals** keeps character donors and persistent aura keys separate:

- **Regular aura donor** and **Kaioken aura donor** are character IDs. Type a character name or ID in the combo, or open the searchable character picker.
- **Battle always-aura key** and **General always-aura key** are exact loader strings. Their lists contain all 31 entries in the built-in reference, each with a plain-English effect summary and its exact Japanese key.
- Type English wording or the exact key to jump through an always-aura list. Hover a choice for its complete description.
- Some translated reference descriptions are tentative or intentionally blank. SparkForge labels that uncertainty instead of inventing behavior. Final visual and sound behavior still requires an in-game test.
- A key imported from an existing JSON remains preserved even when it is not in the built-in list; it is labeled unverified rather than silently replaced.

The searchable Field Guide also lists eight known accessory IDs and marks the three development-only entries. SparkForge does not autofill `SetAccesory`: the available action reference names both `ItemID` and `AccesoryCall`, and no independent known-good fixture currently proves which field consumes those IDs. The stage and BGM lists are not Quick Build controls because the documented action schema contains no supported stage- or BGM-editing action.

## Build a transformation chain

The Chain Wizard is the default chain experience:

1. Choose the starting character or import an existing working JSON.
2. Tell SparkForge whether the chain is a straight line or has branching paths.
3. Choose one exact source and result, then create that route.
4. Review panel, slot, animation, donor, cost, and recovery for only that route. Conflict feedback updates immediately.
5. Review the route map. Continue from the selected result, add a branch, edit any route, or finish.

The starting character stays pinned while later routes are created. Importing does not write to disk. SparkForge keeps the complete source document in memory, maps recognized transformations, and preserves unrelated groups, unrecognized actions, and unknown fields.

When the chain has more than one ending character, choose the desired ending character in the final step before adding aura, attack, animation, costume/UI, or other follow-up customization. All completed sections can remain in the same combined JSON.

### Continue an existing connection pack

The character catalog lists every indexed JSON reference with its filename, role, action, entry, and source bucket.

1. Search for a character by name or ID.
2. Select a `SetTransformation` reference.
3. Choose **Open selected transformation in Chain Wizard**.
4. Edit or append routes in memory.
5. Review the complete preview, then explicitly approve the export destination and any overwrite.

Quick Build also lists matching transformation files in the first Chain Wizard step. A match reports whether the character starts routes, ends routes, appears in reverts, or participates in fusion-style routes.

### Panels and slots

Panels are numbered **0, 1, and 2**. Any transformation or fusion route may use any supported panel; fusion commonly uses Panel 2.

Normal slots are exactly:

| Slot | PlayStation | Xbox |
|---:|---|---|
| 0 | Square | X |
| 1 | Triangle | Y |
| 2 | Circle | B |
| 3 | Cross | A |

SparkForge never recommends Slot 4 or higher. An imported out-of-range slot is preserved and labeled unsupported until the user explicitly corrects it. Advanced mode can retain an experimental value only after confirmation.

For a new branch from the same source, SparkForge starts with the next clockwise slot on the same panel: 0 → 1 → 2 → 3 → 0. **Check again** inspects the selected panel/slot. **Apply smart fix** chooses the least-conflicted supported coordinate, preferring the same panel and the next clockwise slot. A branching source cannot safely use the same panel and slot for two competing results.

Conflict checks cover the current in-memory chain and configured/indexed JSON folders. Occupancy is scoped to the exact source character and, for fusion-style routes, the exact support/partner character. Different source IDs may use the same panel and slot. A known indexed collision appears beside the route before it is accepted; choose the smart fix, edit manually, or explicitly acknowledge only that indexed warning. A same-chain collision remains blocking. SparkForge cannot prove every slot occupied by the unmodified base game, so popular characters and all final output still require an in-game test.

### Revert footnotes

A revert is attached to one transformed character; it is not another level in the forward hierarchy.

1. Click the transformed character that should be able to return.
2. Choose the earlier or base character to return to.
3. Add the revert footnote.

The compact footnote appears under that transformed node. Revert blast-stock cost is always 0. Use **Undo** for the last graph change or **Restore import/start state** to return to the most recent import or clean starting point.

### Advanced graph

Choose **Open advanced graph** only when free-form placement or direct graph manipulation is useful. The same chain document backs both views; switching views does not discard wizard work.

## Preview, validate, and export

1. Review the generated JSON.
2. Validate the current workflow or graph.
3. Resolve any required-field, unsupported-slot, or conflict finding.
4. Choose the destination type. Package folder name appears only for an Unverum package because other export types do not use it.
5. Select **Export**. Validation, overwrite confirmation, live-write confirmation, and backup handling run directly from this final step without a duplicate export window.

Quick Build package output includes the package metadata required for the selected package kind. Temporary files, test results, source files, and development build folders are not package content.

Saving over an existing working document uses the guarded persistence path. Backups belong to recovery workflows and must not be added as loader-visible Quick Build JSON content.

## Where to find help

- **Templates & JSON examples** contains clean starting structures and template actions.
- **Transformation Chain** is a two-link forward chain starter. **Transformation + Revert** is the separate forward-and-return example.
- **Guides & FAQ** is searchable by field name, task, error text, or concept.
- **Donor Library** explains built-in donor pairs and compatibility notes.
- **Diagnostics** checks conflicts, duplicates, transform maps, readiness, and icon paths. It reports one finding per occupied source/support/panel/slot coordinate, collapses exact Direct/Unverum mirrors, separates same-file errors from potential cross-file collisions, and ignores unrelated JSON databases that do not declare `ZeroSparkVersion`.
- **Diagnostics > Conflicts** groups findings by exact source character ID. Each character card shows its portrait or initials and confirmed/potential count; selecting it reveals why each panel/slot coordinate conflicts. Select one finding and one affected file, preview the exact route and proposed supported slot, then explicitly approve the write. SparkForge creates a non-loader-visible backup before overwriting and keeps **Restore last conflict backup** beside the repair. There is no bulk repair.
- **Diagnostics > Duplicates** explains why semantically identical actions were grouped, lists every matching file and entry, and limits removal preview to an exact duplicate in the currently open working copy. Cross-file matches remain inspect-only.
- **Diagnostics > Transform Map** is a read-only route inventory for the character currently selected on the Characters tab. Selecting a route reveals its source file, direction, panel/slot, cost, HP recovery, support character, animation, and classification.

If a workflow still feels ambiguous, first check the selected target/source/result cards and the status card. Those two areas identify what SparkForge will change and whether the most recent action was accepted.
