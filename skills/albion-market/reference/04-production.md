# Production: crafting and refining

Status marks as in 00-overview.md; `VL-nnn` points to `docs/verification-log.md`. Per-location numbers are generated in 07-city-bonuses.md; constants in 09-game-constants.md.

## Resource return rate (V, VL-401)

```
B   = locationBase + categoryBonus + focusBonus + dailyBonus
RRR = B / (1 + B)
```

| Term | Value | Source |
|---|---|---|
| `locationBase` | `refiningbonus` or `craftingbonus` of the location: 0.18 in all seven cities. Other locations below | `craftingmodifiers.xml` |
| `categoryBonus` | The location's modifier for the item's `craftingcategory`: +0.40 refining specialty, +0.15 crafting specialty, +0.10 butcher meat | `craftingmodifiers.xml`, `items.xml` |
| `focusBonus` | +0.59 when crafting with focus | `gamedata.xml` `CraftingEfficiency` |
| `dailyBonus` | +0.10 or +0.20 when the category is one of the day's two bonus events | `festivities.xml`, AODP festivities endpoint |

**Test oracles**, reproduced exactly by the formula:

| Case | B | RRR |
|---|---|---|
| Royal city, no specialty | 0.18 | 15.3% |
| Crafting specialty | 0.33 | 24.8% |
| Refining specialty | 0.58 | 36.7% |
| Royal city + focus | 0.77 | 43.5% |
| Crafting specialty + focus | 0.92 | 47.9% |
| Refining specialty + focus | 1.17 | 53.9% |

Some sites print 15.2% for the first case because they truncate 15.25%.

### Bases outside the royal cities (VL-402)

| Location | Refining base | Crafting base | Status |
|---|---|---|---|
| Caerleon, Brecilien | 0.18 | 0.18 | V (dump). Their specialties are in 07; the HANDOFF seed's "Caerleon: Potions" is wrong (Potion is Brecilien's) |
| Arthur's, Merlyn's and Morgana's Rest | 0.15 | 0.18 | V (dump + Albion Free Market) |
| Personal islands | 0 (`islandvalue`) | 0 | V. The island's home-city specialties still apply: crafting specialty alone gives 13.0%, refining specialty 28.6% |
| Guild islands | assumed as personal islands | | **U.** No source covers them. Not used in v1 |
| Outlands hideouts | 0.15 flat | none; biome Q1–Q6 +0.01…+0.26 on 5 categories, plus power-level bonuses | Data V; how the bonuses stack is S (one reading). Out of v1 scope |
| Roads of Avalon | 0.10 (+0.10 on the zone's resource) | none; +0.01 on a few categories | V (dump + Albion Free Market). Out of v1 scope |
| Smuggler's Dens, territories, castles | none in the data | none in the data | No production bonus entries exist |

## Daily production bonus (V, VL-403)

- Each server gets **two** bonus categories per day, drawn from 38 categories: every weapon line (War Gloves and Shapeshifter Staffs included), nine armor slots, off-hands, the five refining lines, tools, gathering gear, potions, food, bags and capes.
- Each event is **+0.10** (`COMMON_*`, weight 9) or **+0.20** (`RARE_*`, weight 1), added to `B` like any other bonus.
- The events reset at downtime: 10:00 UTC on Europe and Americas, 23:00 UTC on Asia.
- `festivities.xml`: `<dailyevents starttime="DOWNTIME"><eventcategory uniquename="GENERAL" quantity="2">` with 76 `craftbonusevent` entries such as `<craftbonusevent uniquename="COMMON_POTION" category="potion" value="0.10" weight="9" />`.

**It can be read automatically.** HANDOFF.md planned to ask the owner for the day's bonus; AODP's `GET /api/v2/stats/festivities` publishes it instead.
1. Take the `Kind 2`, `Category "GENERAL"` events (see 08-data-sources.md).
2. Map each `UniqueName` through `festivities.xml` to its category and value.

On 2026-12-09 the endpoint returned:

| Server | Events | Valid (UTC) |
|---|---|---|
| Europe | `COMMON_CLOTH_ARMOR`, `COMMON_POTION` | 12-09 10:00 → 12-10 10:00 |
| Americas | `COMMON_FIRESTAFF`, `COMMON_SWORD` | 12-09 10:00 → 12-10 10:00 |
| Asia | `COMMON_PLATE_ARMOR`, `RARE_GATHERERGEAR` (+0.20) | 12-08 23:00 → 12-09 23:00 |

The profile's `dailyBonus` stays as a manual override for when the endpoint is unavailable.

## Which inputs are returned (VL-404)

- A `<craftresource>` with **`maxreturnamount="0"` is never returned**; every other input is subject to RRR. All 9,963 occurrences of the attribute in `items.xml` are "0".
- Never returned:
  - every artifact (rune, soul, relic, Avalonian, Crystal, Mist and Fey, shards);
  - cape crests and the base capes used for faction capes;
  - hearts in ordinary crafting recipes;
  - royal sigils, Avalonian Energy, tomes of insight, tokens;
  - base armor used as an input, farm animals used for mounts, rare alchemy ingredients;
  - raw resources in transmutation recipes.
- **Refining returns both inputs.** Example: T5.1 planks = 3 × T5.1 logs + 1 × T4.1 planks, both subject to RRR. The lower-tier input always has the same enchantment.
- Status: the attribute values are V (dump). The meaning "0 = never returned" rests on the attribute name and calculator code, so it is S. Confirm it with the craft window's return preview (ASK 5a).
- **Watch:** each refining line has an alternative recipe that uses one heart, e.g. 2 × T5 logs + 1 Treeheart + 1 T4 planks. The heart there has no `maxreturnamount`, so by the data it is returned. That is unconfirmed (U). v1 evaluates only the standard refining recipe.

Expected consumption per craft (derived):

```
Σ returnable inputs:     count × (1 − RRR)
Σ non-returnable inputs: count
```

## Focus (V, VL-405 and VL-406)

| Fact | Value | Source |
|---|---|---|
| Cap | 30,000 | `characters.xml` `craftingfocusmax`, Albion Free Market, heaven-guardian |
| Regeneration with premium | 10,000 per day | `premiumcraftingfocusregenerationperday` + 2 guides |
| Regeneration without premium | **0** | `craftingfocusregenerationperday="0"`. Focus only regenerates while premium is active |
| Production bonus | +0.59 to `B` | `gamedata.xml` |
| Quality bonus | +50 quality points | `gamedata.xml` |

**Focus cost per craft:**

```
focus = baseFocus × 0.5 ^ (FCE / 10000)
```

- `baseFocus` is the `craftingfocus` attribute of the recipe's `<craftingrequirements>`. It differs per enchantment: T4 Broadsword is 1,286 at .0, then 2,251, 3,939, 6,893 and 12,064.
- The halving per 10,000 FCE comes from `gamedata.xml` `costreductionconstant` = 1.00695555…, which is exactly 2^(1/100). Albion Free Market and albionutil give the same formula.
- **FCE comes from specs.** For weapons and bags: +30 per mastery level for every item in the tree, plus +250 per level of the item's own spec, plus +30 per level of each spec in the same tree. Some lines share only +15.
- Armor trees differ, and patches change them. Dragonfire (2026-08-31) cut Leather Armor/Head/Shoes FCE from 15 to 12.5 per level and the quality bonus from 0.375 to 0.3125. **Specs are data, not constants** (V).
- v1 takes the owner's FCE per category from the profile. Computing FCE from spec levels is v2. The per-level armor values are unresolved (U).

## Station usage fee (V, VL-407)

```
nutrition = itemValue × 0.1125
fee       = nutrition × stationRate / 100        (per item crafted)
```

- `stationRate` is the station owner's setting, in **silver per 100 nutrition**. The official Lands Awakened post (2021-11-24) says: "Usage Fees are now set as an amount of Silver per 100 Nutrition consumed". The 0.1125 factor is in `gamedata.xml`.
- It applies to refining as well. A refined item's `itemvalue` equals the sum of its inputs' values, so both ways of computing IV agree.
- Example: T4 Broadsword, IV 384 → 43.2 nutrition → 216 silver at a rate of 500.
- `gamedata.xml` has `maxuseagefee="1000"`, probably the highest rate a station can set (S).
- The rates are per city and station; the owner reads them in-game (ASK 5b) and stores them in the profile.

## Journals (VL-408)

- **Fame per craft:** add up the fame of the item's non-artifact ingredients, then double it for each enchantment level. Fame per refined unit, T2–T8: 1.5, 7.5, 22.5, 90, 270, 645, 1,395. These come from `famevalue` in `items.xml`, summed down the refining chain. Examples: T4.0 one-hander (16 + 8 units) = 540; T8.0 one-hander = 33,480. Status V (dump + Albion Free Market + albiononlinegrind).
- **Capacity** (`maxfame`), T2–T8, crafting journals: 900, 1,800, 3,600, 7,200, 14,400, 28,380, 58,590 (V).
- **Which journal:** `items.xml` `<famefillingmissions>` lists the exact items per journal. A journal fills only from items of its own tier.
  - Blacksmith (warrior): Warrior's Forge items, plate armor, shields.
  - Fletcher (hunter): Hunter's Lodge items, leather armor, torches and horns.
  - Imbuer (mage): Mage's Tower items, cloth armor, tomes and orbs.
  - Tinker (toolmaker): tools, gathering gear, bags, capes and furniture.
  - Refining, potions and food fill no journal.
- **Credit per craft** (derived): `fame / capacity × (fullJournalPrice − emptyJournalPrice)`.
- **Open (U):**
  - 761 items carry `destinyandjournalcraftfamefactor` 1.1–1.4 (artifact gear). It is unknown whether this multiplies journal fame; a forum post says artifacts no longer affect fame.
  - Premium gives +50% fame, and one forum post says that bonus does not fill journals.
  
  v1 applies neither, which is conservative, and shows the credit as a separate line.

## Crafted quality (V for the base table, VL-409)

- Base chances from `gamedata.xml` `CraftingQualityChances`: Normal 68.9%, Good 25%, Outstanding 5%, Excellent 1%, Masterpiece 0.1%.
- **Quality points** come from specs and focus:
  - mastery +0.75 per level;
  - the item's own spec +6 per level;
  - other specs in the tree +0.75 per level (less for armor);
  - focus +50.
- **How points become odds:** you get 1 roll plus 1 per full 100 points; the remainder is the percent chance of one more roll. The best result is kept. Example: 750 points gives P(Excellent or better) = 8.97% and P(Masterpiece) = 0.85%. These reproduce Albion Free Market's published numbers.
- HANDOFF §10 keeps quality priors per category, calibrated from the ledger. Seed them from this model, not from a flat guess.
