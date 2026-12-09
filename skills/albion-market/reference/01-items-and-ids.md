# Items and identifiers

**Rule: build every id from the dumps. Never hand-construct one.** Status marks: **V** verified by 2+ independent sources or by official data, **S** single source, **U** unverified. `VL-nnn` points to `docs/verification-log.md`.

## Ids

| Fact | Status |
|---|---|
| Item ids look like `T5_MAIN_SWORD`. The tier is the `T<n>_` prefix, T1–T8 | V |
| Enchantment .0–.4 is a suffix on market ids: `T6_2H_WARBOW@1`. `.0` has no suffix | V (dump `formatted/items.txt`, live NATS and REST) |
| Quality is a separate field, never part of the id: 1 Normal, 2 Good, 3 Outstanding, 4 Excellent, 5 Masterpiece | V |
| **Enchanted resources have their own base id.** The dump entry is `T4_METALBAR_LEVEL1` with `enchantmentlevel="1"`; its market id is `T4_METALBAR_LEVEL1@1`. NATS sends `ItemTypeId` `T4_HIDE_LEVEL1@1` with `ItemGroupTypeId` `T4_HIDE_LEVEL1` | V (dump + live NATS; VL-102) |
| Equipment enchantments are `<enchantment>` children of the base item, so `T6_2H_WARBOW` with enchantment 1 is traded as `T6_2H_WARBOW@1` | V (dump + live NATS) |
| Tools (gathering tools, fishing rods, Avalonian tools) and mounts have **no** enchantment levels | V (dump) |
| `formatted/items.txt` numbers every item: `1063: T7_FIBER_LEVEL1@1 : …`. That number is the NATS history `AlbionId` | V (1,312 of 1,312 messages; VL-814) |

How to build the id set: take every `uniquename` in `items.xml`, then every `@n` variant from `formatted/items.txt`. Check the result against the ids seen on NATS and REST; an unknown id means the dump is older than the data, so re-check the dump.

## Per-item data and where it lives

| Need | Dump source |
|---|---|
| Category / subcategory | `items.xml` `shopcategory`, `shopsubcategory1` |
| Crafting category (decides the location bonus) | `items.xml` `craftingcategory` (e.g. `sword`, `knuckles` = War Gloves). Some craftable gear has none and gets only the base bonus; see 07-city-bonuses.md |
| Tier, enchantment | `tier`, `enchantmentlevel` attributes; the id suffix |
| Weight (kg per unit) | `weight` |
| Travel factor | `fasttravelfactor`; see 06-transport-and-risk.md |
| Recipes | `<craftingrequirements>`: `silver`, `craftingfocus` (base focus), `amountcrafted`. Inside it, `<craftresource uniquename count maxreturnamount enchantmentlevel>`. An item can have several recipe variants |
| Upgrade requirements | `<upgraderequirements>` under each `<enchantment>`; see 05-upgrades-and-rerolls.md |
| English name | `localization.xml` key `@ITEMS_<UNIQUENAME>`, or the third column of `formatted/items.txt` |
| BM eligibility | Derived: the item appears in `loot.xml` (mobs can drop it), confirmed by observed BM buy orders. Phase 1 |
| Journal capacity and fame | `maxfame` on journals; `famevalue` chain; see 04-production.md |

## Item value (IV)

Item value is a fixed game number, not a market price. It drives the station fee (nutrition), reroll cost, repair cost and journal fame.

| Fact | Status |
|---|---|
| Simple items carry `itemvalue` in the dump. Refined resources: 16 × 2^(tier + enchant − 4), so T4.0 = 16, T4.1 = 32 and T5.0 = 32 | V (dump) |
| Equipment has no `itemvalue`. IV = Σ (ingredient IV × count) / `amountcrafted`, artifacts included. Example: T4.0 Broadsword = 16 × 16 + 8 × 16 = **384** | V (the formula is consistent with the dump and published by Albion Free Market; VL-105) |
| Validation against ≥ 5 values seen in-game or in a community calculator | **Open:** 1 published example checked so far (Broadsword 384). Plan: Phase 1 `item_info` prints IV for 5 items, compared by hand with the in-game reroll or repair window (ASK USER 5d) |

## AODP location ids

See 02-markets-and-fees.md. The short version: AODP reports the "<city> Market" zones (Thetford = `7`), plus `3003` for the Black Market.
