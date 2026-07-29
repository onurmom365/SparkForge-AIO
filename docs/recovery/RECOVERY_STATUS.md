# Native rc.2 recovery status

## Outcome

The published `SparkForge AIO 1.0.0-rc.2` native preview was used as the immutable recovery baseline. The application, core, and infrastructure assemblies were independently decompiled into a new source tree and normalized into project-to-project references.

The recovered source identifies the original source revision in assembly metadata:

`e87cf63fe5032d4d9169792c3168403366ea5a73`

This identifier records provenance; it does not mean the deleted Git working tree or its uncommitted source was recovered byte-for-byte.

## Verified on recovery

- Release build: succeeded with 0 warnings and 0 errors.
- Recovered stable type inventories match rc.2:
  - Core: 173 of 173.
  - Infrastructure: 44 of 44.
  - App: 42 of 42.
- At initial recovery, all 12 rc.2 embedded templates and built-in data catalogs were byte-identical. Subsequent approved development intentionally added the DLC classification resource and separated the chain and transformation-with-revert starters; the immutable rc.2 folder and manifest remain unchanged.
- All eight WPF resource names match rc.2.
- The application XAML resources are semantically identical after XML normalization.
- `App.xaml` and the application icon are byte-identical after resource extraction.
- A self-contained `win-x64` publish produced the same 404-file payload count as rc.2. A hidden, isolated portable-mode launch remained running for the full eight-second recovery smoke window. The current reconstructed tree also returns exit code 0 from the deterministic `--portable --startup-smoke` check.
- The replacement regression harness now passes 41 of 41 recovery, startup-binding, deterministic startup-smoke, sparse existing-character composition, complete clone baseline/override composition, loaded-recipe classification, imported-clone name/unknown-field preservation, official clone asset-path generation, template, complete aura/accessory reference-data guards, case-insensitive CSS roster authority, JSON-noise exclusion, CSS-hidden preference migration, exact-portrait identity, source/support slot identity, clockwise recommendations, mirror filtering, non-ZeroSpark exclusion, diagnostic aggregation, character-grouped conflict presentation, one-file conflict backup/restore, graph-conflict, import-preservation, associated-file, Chain Wizard, and package-overwrite checks.
- No live game files or installed mods were modified.

The complete 404-file SHA-256 inventory of the immutable release is [`rc2-gold-sha256.txt`](rc2-gold-sha256.txt). The manifest SHA-256 is:

`f0e53d19c5253f879cb0902cbf1b1cf3e5883ba933542680cce6775d6bde0155`

Key rc.2 hashes:

| File | SHA-256 |
| --- | --- |
| `SparkForge.App.exe` | `d2bf3841a6d367477e2b03e6ad2d724558b6a0370139b32c2e5de1bca4e9e062` |
| `SparkForge.App.dll` | `2f0fa41a0e17426e585e4b090d4a326de500d63bf2256eb766b718bf099a95ad` |
| `SparkForge.Core.dll` | `89a9adac664cc830b27ae2f6b84cc0c28673b1bcc33ec5d209eae3457c8362f3` |
| `SparkForge.Infrastructure.dll` | `6996352a455390df4b91b47f0cb45457ca7e101205c9d0172f94e9906524c37f` |

## Known recovery limitations

- Original comments, local names optimized away by the compiler, source formatting, and project-file metadata cannot be reconstructed exactly from assemblies.
- Compiler-generated regex and WPF partial artifacts required mechanical source normalization.
- Recompiled assemblies are not byte-identical to rc.2. Their stable type surfaces and embedded behavior data match; runtime behavior remains the acceptance boundary.
- The deleted unit/integration test source and development documentation were not present in the GitHub repository or release archive. A 41-check recovery harness now protects JSON, startup bindings, deterministic startup initialization, sparse existing-character composition, complete clone baseline/override composition, loaded-recipe classification, imported-clone preservation, official clone asset paths, templates, roster classification, complete aura/accessory reference-data guards, case-insensitive CSS roster authority, JSON-noise exclusion, CSS-hidden preference migration, exact portrait identity, schema, graph import/append preservation, mirror-aware clockwise recommendations, associated filenames, guided connection UX, character-grouped diagnostic filtering/aggregation, one-file conflict backup/restore, slot range, draft conflicts, and package overwrite invariants. This is not equivalent to the previously reported 215-test suite; stable-release coverage remains follow-up work, and the public preview therefore retains explicit experimental and in-game-testing guidance.
- Six recompiled BAML streams are not byte-identical because BAML is regenerated. Their decompiled XAML is semantically identical to rc.2.

## Acceptance rule

The published rc.2 folder remains read-only gold. A recovered or changed build is acceptable only after:

1. a clean Release build,
2. tests,
3. formatting verification,
4. a self-contained `win-x64` publish that returns exit code 0 from `--portable --startup-smoke`,
5. resource and release-manifest verification, and
6. focused behavioral comparison against rc.2 for affected workflows.
