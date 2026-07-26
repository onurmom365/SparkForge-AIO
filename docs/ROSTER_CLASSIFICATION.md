# Character roster classification

SparkForge shows one of three catalog tags:

- **Vanilla** — an ID in the embedded base-game roster that is not in the explicit DLC set.
- **DLC** — an ID in the embedded authoritative roster and the explicit known-DLC set.
- **Mod** — every discovered, imported, or manually entered ID that is not explicitly known as Vanilla or DLC.

The classification is intentionally conservative. A numeric ID pattern is not evidence that a character is official. Unknown future characters remain tagged Mod until the embedded roster data and DLC ID set are reviewed and updated.

## Current DLC data

The embedded DLC set was reviewed on 2026-07-26 against Bandai Namco's official fighter and DLC announcements:

- [Official fighter roster](https://en.bandainamcoent.eu/dragon-ball/dragon-ball-sparking-zero/fighters)
- [HERO OF JUSTICE Pack character list](https://en.bandainamcoent.eu/dragon-ball/news/dragon-ball-sparking-zero-dlc-adds-11-characters-from-dragon-ball-super-super-hero)
- [DAIMA Character Pack 1 announcement](https://en.bandainamcoent.eu/dragon-ball/news/first-dragon-ball-daima-characters-now-available-dragon-ball-sparking-zero)
- [DAIMA Character Pack 2 announcement](https://en.bandainamcoent.eu/dragon-ball/news/dragon-ball-daima-character-pack-2-adds-six-iconic-new-fighters-dragon-ball)

`SparkForge.Data.KnownDlcCharacterIds.json` is the executable source of truth. A future game update should change classification only after its official characters are mapped to exact ZeroSpark IDs and covered by roster tests.

## Update checklist

1. Confirm the released character names from an official source.
2. Map each released character to an exact ID in the authoritative catalog.
3. Add only those IDs to the embedded known-DLC set.
4. Add or update a test that distinguishes base-game, DLC, and unknown/mod IDs.
5. Verify the Vanilla, DLC, and Mod picker filters independently.
