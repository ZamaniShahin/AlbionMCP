# Patch watch

What changed in each game patch that matters for trading, and the procedure to follow when a new dump lands.

## Current state

| | |
|---|---|
| Game data pin | ao-bin-dumps `d277a5cf8a76535f1dccadbf35b36350ae2665aa`, committed 2026-11-26 11:59 UTC |
| Matching patch | **Dragonfire Patch 5** (2026-11-26, client 1.32.050) |
| Last checked | 2026-12-09: no patch or hotfix after Patch 5 on Steam, patched.gg, allthingsalbion or ao-bin-dumps |
| Next known change | "The next major content update, planned for early next year" (Dev Talk, 2026-10-16): an overhaul of seasons and challenges. No name or date yet |

Dumps have landed on the same day as each patch: 2026-10-12 (Patch 3), 2026-11-02 (Patch 4) and 2026-11-26 (Patch 5).

## Patch log

| Date | Patch | Trading-relevant changes | Effect on Albion Trader |
|---|---|---|---|
| 2026-11-26 | Dragonfire Patch 5 | Conqueror's Chest rewards about +50%; Azaryon chest loot value doubled; Crystal League reward changes; faster artifact melding; cloth armor gains 15% resilience penetration; many weapon balance changes. No change to recipes, focus, fees, the BM, item values, specs or travel (the `items.json` diff shows none) | None on formulas. Weapon and armor balance can shift BM demand |
| 2026-09-08 to 2026-11-02 | Dragonfire Patches 1–4 | No crafting, refining, focus or fee changes | None |
| 2026-08-31 | Dragonfire | Ancient Lands, Dragon Sanctuary raid, new gear and consumables, Firewing Drake mount. **Leather armor specs: FCE 15 → 12.5 and quality bonus 0.375 → 0.3125 per level.** Potion spec group bonuses changed | Specs are profile data; this is why |
| 2026-04-13 | Radiant Wilds | Visual and PvP update; no economy change | None |
| 2025-08-26 | Abyssal Depths Patch 4 | A buy order holds at most 9,990 units | Cap order quantities |
| 2025-03-26 | Rogue Frontier Patch 4 | Items that cannot drop as loot can no longer be listed at the Black Market | BM eligibility = droppable items |
| 2025-02-03 | Rogue Frontier | Smuggler's Network: 1.5% setup fee plus a distance fee | v2 scope |
| 2024-01-08 | Crystal Raiders (24.000.1) | "Quick Sell now sells to same or lower-quality Buy Orders" | City buy orders accept higher quality (02-markets-and-fees.md) |
| 2022-09-14 | Into the Fray Patch 6 (20.060.1) | Setup fee and sales tax +1 point (+2 without premium): today's 2.5% / 4% / 8% | Current fees |
| 2021-11-24 | Lands Awakened | Station fees set in silver per 100 nutrition; nutrition = IV × 0.1125 | Station fee formula |

## When a new dump commit appears

1. Download it: `./scripts/fetch-dumps.ps1` (no `-Sha` resolves the newest commit), plus `-IncludeLocalization` when names matter.
2. Regenerate the generated references from the repository root. Both commands read the newest dump in the data directory:
   ```
   dotnet run --project server/tools/Albion.Trader.Research -c Release -- city-bonuses --out skills/albion-market/reference/07-city-bonuses.md
   dotnet run --project server/tools/Albion.Trader.Research -c Release -- game-constants --out skills/albion-market/reference/09-game-constants.md
   ```
3. `git diff` the two files. Any change to fees, focus, quality, reroll or production bonuses also needs a verification-log entry and a look at the formulas that use it.
4. From Phase 1 on, the importer diffs recipes, item values and upgrade requirements between the old and new sha and prints a summary; paste the summary here.
5. Read the patch notes (Steam "Changelog" posts, or forum board 114) for rules that are not in the data, such as fees, quality matching and Travel Planner rules.
6. Add a row to the patch log above, with the date, the patch, what changed and the effect on Albion Trader.
