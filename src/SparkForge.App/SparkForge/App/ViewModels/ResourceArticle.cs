using System.Collections.Generic;
using System.Linq;
using SparkForge.Core.ReferenceData;

namespace SparkForge.App.ViewModels;

public sealed record ResourceArticle(string Category, string Title, string Body)
{
    public string SearchText => $"{Category} {Title} {Body}";

    public static IReadOnlyList<ResourceArticle> CreateBuiltIns()
    {
        return new global::_003C_003Ez__ReadOnlyArray<ResourceArticle>(new ResourceArticle[45]
        {
            new ResourceArticle("Field Guide", "Field types and enums", "Text, whole numbers, decimal numbers, booleans, arrays, character IDs, and Unreal paths are validated by the action schema. Enum fields accept only the documented choices; Advanced keeps uncertain fields explicitly labeled."),
            new ResourceArticle("Field Guide", "Character and donor IDs", "Character IDs identify roster records. Donor IDs point at vanilla or dependency-provided source behavior; they do not create missing animations or assets. Search the catalog or enter an exact manual ID."),
            new ResourceArticle("Field Guide", "Character roles", "Target is edited, Result is produced, Support participates, and donor IDs provide compatible source data. Manual IDs always remain available."),
            new ResourceArticle("Field Guide", "Panels and slots", "Audited working chains use Panels 0 and 1; working fusion and Potara entries commonly use Panel 2. Supported SlotNumber values are exactly 0–3: Square/X, Triangle/Y, Circle/B, and Cross/A. Isolated Slot 4 source data is malformed or unverified: SparkForge preserves it, excludes it from occupancy, labels it unsupported, and recommends a correction from 0–3."),
            new ResourceArticle("Field Guide", "Animation selection", "The available field guide names SelectAnimationToCopy values 0–7 and overwrite values 0–4. Audited working JSON also uses overwrite value 7, while other working transformations and fusions omit the overwrite field entirely. Powering Down/revert is value 3."),
            new ResourceArticle("Field Guide", "Unreal paths", "Use loader-compatible /Game object paths. JSON cannot create missing models, animations, audio, effects, or blueprints."),
            new ResourceArticle("Field Guide", "Package routing and mirrors", "Unverum packages contain mod.json plus JSON content; Direct JSON can be optionally registered in JsonFiles.json. Mirrors are classified by byte hash, semantic content, or action signature before any directional sync."),
            new ResourceArticle("Field Guide", "Source buckets", "Direct, Unverum, custom, and unknown buckets explain where indexed entries came from. Exact mirrors should be interpreted as one logical edit present in two approved locations."),
            new ResourceArticle("Field Guide", "Apply, save, and recovery", "Apply changes the in-memory document. Save writes through the verified atomic pipeline and creates a backup when replacing a file. Named snapshots are separate package-wide recovery points."),
            new ResourceArticle("Field Guide", "Dependencies", "ZeroSpark JSON is central to native document work. CSS Organizer data, Mastaklo DP Editor, Character Renderer, and Unverum are optional and only enable their corresponding workflows."),
            new ResourceArticle(
                "Field Guide",
                "Known accessory IDs",
                "The reference list contains eight accessory IDs: "
                + string.Join(
                    "; ",
                    KnownAccessories.All.Select(
                        item => $"{item.Name} = {item.Id}{(item.IsDevelopmentOnly ? " (development-only)" : string.Empty)}"))
                + ". SparkForge does not autofill SetAccesory because no known-good JSON fixture proves whether these IDs belong in ItemID or AccesoryCall. Use Advanced Action Builder only after confirming the field mapping in a working file."),
            new ResourceArticle(
                "Field Guide",
                "Stage and BGM reference scope",
                "The available ID reference includes stage and BGM lists, but the current documented ZeroSpark action schema has no supported stage- or BGM-editing action. SparkForge therefore keeps those lists out of Quick Build rather than presenting controls that cannot produce evidenced JSON."),
            new ResourceArticle("Tutorial", "First setup", "Open Settings, review discovery status, configure only the paths you use, choose portrait priority, then refresh the catalog and JSON index. Missing optional tools do not block manual IDs or isolated projects."),
            new ResourceArticle("Tutorial", "One combined Quick Build JSON", "Choose a large Quick Build workflow button. Fusion and Clone guide you through characters, result or identity, and options. After adding the section, choose Customize more to add aura, attacks, animations, costume/UI, audio, or transformations for the result character. Every section stays in memory and exports as one JSON. Existing-character edits stay sparse; new clones keep their complete required recipe."),
            new ResourceArticle("Tutorial", "Complete package", "Create a package, choose a starter, select characters, preview builder JSON, apply to memory, run readiness, then save through the verified pipeline."),
            new ResourceArticle("Tutorial", "Complete clone", "Choose a base and new ID, then either keep the complete base recipe or customize selected donors. Both choices write the full donor-backed clone baseline; customization replaces selected fields instead of deleting every unselected field. Official vanilla and DLC bases receive predictable costume, BPCHR, face-chip, character-select portrait, transformation-icon, English/Japanese voice, and SFX paths automatically. Mod bases show a warning and require manual model, image, and audio paths. Existing-character customization remains sparse because it edits a character that already exists."),
            new ResourceArticle("Tutorial", "Rename and identity", "Use the vanilla structure for confirmed cases. Modded rename remains variable, so the builder shows an experimental warning and the verified writer preserves a recovery backup."),
            new ResourceArticle("Tutorial", "Focused aura", "Launch Aura / Visuals from a selected character. Aura donors are searchable by character name or ID. The two always-aura controls contain the complete 31-key reference with an English effect description and the exact Japanese key; type either wording to jump to a choice and hover it for the complete description. Imported keys outside that list remain preserved and explicitly unverified. Verify visual and sound behavior in game."),
            new ResourceArticle("Tutorial", "Transformation and chain", "Add characters, choose a source and result, connect them, then edit the selected route. Arrange and Fit Graph are optional. Select one node to add only that node's revert footnote. Undo is available for graph edits; Restore returns to the last import/start state."),
            new ResourceArticle("Tutorial", "Branching transformation chain", "Pin the starting character, connect its first result, then click the character where the next branch begins and choose Use as source. Select the next result and connect it. Click the new line before changing panel, slot, animation, donor, cost, or recovery; the route title identifies the exact line being edited and changes apply immediately."),
            new ResourceArticle("Tutorial", "Customize move donors", "Choose the character to customize, then choose a donor only inside each move card you want to replace. A nearby substitution checkbox copies a different slot from that same donor, such as donor Skill 2 into target Skill 1. Unselected donors and unchecked substitutions are omitted."),
            new ResourceArticle("Tutorial", "Route conflicts and scrolling", "The route editor has its own scroll area beside the graph. Hover field labels for help, use Check conflict for the selected panel and slot, and use the suggested free slot when a branch collides. Normal SlotNumber choices are exactly 0 through 3."),
            new ResourceArticle("Tutorial", "Context help and action status", "Hover an information mark, field label, or explained control for help without leaving the task. After Apply, import, recommendation, validation, or export, read the nearby status card to confirm what changed or why SparkForge refused it."),
            new ResourceArticle("Tutorial", "Reciprocal fusion", "Choose both participants and a result. SparkForge emits two visible reciprocal SetTransformation entries."),
            new ResourceArticle("Tutorial", "Additional Blast", "Choose target, source, slot, and any intentional booleans. Blank optional values are omitted; ambiguous loader behavior remains explicitly warned."),
            new ResourceArticle("Tutorial", "Personalize Attack", "Build through the shared typed schema, inspect the exact JSON, and treat loader behavior as experimental until an independent known-good fixture is available."),
            new ResourceArticle("Tutorial", "Costume, UI, and audio", "Enter exact character IDs and loader-compatible asset paths. Preview sparse blocks and verify that unrelated project content remains unchanged."),
            new ResourceArticle("Tutorial", "Editing existing JSON", "Open a copied JSON, select an entry, edit its raw object, Apply to Document, review diagnostics, and Save. Unapplied text never silently reaches disk."),
            new ResourceArticle("Tutorial", "Direct registration", "Create a Direct package, preview the bare-name JsonFiles.json change, and confirm only against the intended copied or live config. The shared file is backed up and reparsed."),
            new ResourceArticle("Tutorial", "Live conflicts", "Keep the parsed index fresh. Slot-sensitive builders debounce previews and scope occupancy to the exact source character, support/partner, panel, and slot. Diagnostics groups findings by character card so you can review the reason, affected files, proposed one-file fix, backup, and restore together."),
            new ResourceArticle("Tutorial", "Duplicate and down diagnosis", "Use Duplicates and Transform Map together. Exact semantic duplicates may be previewed for selected-entry removal; heuristic down/revert findings remain inspect-only."),
            new ResourceArticle("Tutorial", "Templates", "Browse immutable built-ins or user templates, inspect actions and placeholders, insert into the current document, or create a new package through the package dialog. Transformation Chain contains two forward routes; Transformation + Revert is the separate forward-and-return example."),
            new ResourceArticle("Tutorial", "Prepare Upload", "Preview inclusions and exclusions, review privacy warnings, and create a clean folder without changing the source package."),
            new ResourceArticle("FAQ", "What SparkForge does", "SparkForge creates, edits, validates, diagnoses, and packages ZeroSpark-compatible JSON. It does not replace the game, loader, asset authoring tools, or testing in game."),
            new ResourceArticle("FAQ", "Dependencies", "ZeroSpark-compatible behavior is central. CSS Organizer, DP Editor, Character Renderer, and Unverum are optional and remain the work of their respective creators."),
            new ResourceArticle("FAQ", "Manual ID fallback", "Every builder accepts exact manual IDs when catalogs or optional tools are unavailable. SparkForge never invents a missing character or donor ID."),
            new ResourceArticle("FAQ", "CSS images", "CSS config files enrich roster ordering and names; CSS image folders can supply portraits. Missing or broken images fall back to other configured sources and finally a text explanation."),
            new ResourceArticle("FAQ", "DP integration", "Known Slot Info config shapes support values 1 through 10 with preview, backup, atomic replacement, and verification. Ambiguous shapes are refused unless an advanced workflow is intentionally added later."),
            new ResourceArticle("FAQ", "Modded rename variability", "A valid JSON override cannot guarantee a modded name change because assets or localization may own the visible name. SparkForge labels the workflow experimental."),
            new ResourceArticle("FAQ", "DLC and mod prerequisites", "A donor or resulting character introduced by DLC or another mod can fail when that content is missing. Review preset prerequisites and test the actual load order."),
            new ResourceArticle("FAQ", "Vanilla DLC and Mod tags", "Vanilla and DLC tags come from explicit embedded roster data. Any discovered or manually entered ID not in those known sets is tagged Mod. Future official characters remain Mod until a roster-data update maps their exact IDs."),
            new ResourceArticle("FAQ", "Yajirobe fallback", "Some missing transformation dependencies have historically fallen back to the wrong character, including Yajirobe. A clean preview cannot prove runtime assets are installed."),
            new ResourceArticle("FAQ", "PNG caveat", "Raw PNG consumption by current loader versions may be inconsistent or nonfunctional. SparkForge can organize files but does not guarantee in-game application."),
            new ResourceArticle("FAQ", "Experimental behavior", "Modded rename, absorption, DLC/mod-dependent donors, and actions without known-good fixtures remain explicitly labeled and never silently promoted to confirmed behavior."),
            new ResourceArticle("Credits", "Third-party attribution", "SparkForge is an independent helper. ZeroSpark and its loader ecosystem, Unverum, Mastaklo's CSS Organizer, DP Editor, and Character Renderer remain credited to their respective creators.")
        });
    }
}
