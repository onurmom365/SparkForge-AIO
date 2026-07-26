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
- DP Editor enables the guarded DP workflow.
- Unverum enables its package destination.
- Exact manual character IDs remain available when an optional catalog or image source is absent.

Configure only integrations you use, then refresh the character catalog and JSON index.

## Build one combined JSON

Open **Quick Build** and choose a large workflow button. The old task rail is not part of the completion path.

Fusion and Clone use four short screens:

1. choose the required character or characters;
2. choose the result or new identity;
3. review the relevant options;
4. add the section, then either finish or choose **Customize more?**

Follow-up changes are added to the same in-memory document. A fusion follow-up targets the fusion result, and a clone follow-up targets the newly created clone; recipe characters are not changed. Common follow-ups include aura, attacks, intro/select animations, costume/UI, audio, and transformations.

Use **Undo last section** to remove the most recently added in-memory section. **Start new** clears the combined build only after the user chooses it; opening another Quick Build tool does not discard completed sections.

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

## Build a transformation chain

The graph separates character selection from route editing:

1. Add the characters that belong in the chain.
2. Pin or select the starting character.
3. Choose a **Source character** and **Result character**, then connect them.
4. Click the resulting line. The right-hand route editor now describes that exact source-to-result line.
5. Change panel, slot, animation, donor, cost, or recovery in the route editor. These changes apply immediately; do not reconnect the route.

To make a branch:

1. Click the character where the branch begins.
2. Choose **Use as source**.
3. Choose the next result character.
4. Connect source to result.
5. Click the new line before editing its route settings.

The selected route title and entry name identify which line is being edited. The starting-character marker is independent of the currently selected route, so building one branch does not replace the chain start.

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

Use **Check conflict** to inspect the selected panel/slot. **Use suggested free slot** applies a supported free value from 0–3. A branching source cannot safely use the same panel and slot for two competing results.

### Revert footnotes

A revert is attached to one transformed character; it is not another level in the forward hierarchy.

1. Click the transformed character that should be able to return.
2. Choose the earlier or base character to return to.
3. Add the revert footnote.

The compact footnote appears under that transformed node. Revert blast-stock cost is always 0. Use **Undo** for the last graph change or **Restore import/start state** to return to the most recent import or clean starting point.

### Graph navigation

- Drag empty graph space to pan.
- Use the mouse wheel over the graph to zoom.
- Use **Arrange graph** for automatic placement and **Fit graph** to frame all nodes.
- Scroll over the right-hand route editor to move through route fields without moving the surrounding Quick Build page.

## Preview, validate, and export

1. Review the generated JSON.
2. Validate the current workflow or graph.
3. Resolve any required-field, unsupported-slot, or conflict finding.
4. Export to a new package or selected JSON destination.

Quick Build package output includes the package metadata required for the selected package kind. Temporary files, test results, source files, and development build folders are not package content.

Saving over an existing working document uses the guarded persistence path. Backups belong to recovery workflows and must not be added as loader-visible Quick Build JSON content.

## Where to find help

- **Templates & JSON examples** contains clean starting structures and template actions.
- **Transformation Chain** is a two-link forward chain starter. **Transformation + Revert** is the separate forward-and-return example.
- **Guides & FAQ** is searchable by field name, task, error text, or concept.
- **Donor Library** explains built-in donor pairs and compatibility notes.
- **Diagnostics** checks conflicts, duplicates, transform maps, readiness, and icon paths.

If a workflow still feels ambiguous, first check the selected target/source/result cards and the status card. Those two areas identify what SparkForge will change and whether the most recent action was accepted.
