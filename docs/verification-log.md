# Verification log

Every game and data fact that Albion Trader relies on, starting with the facts in HANDOFF.md §4–§5, together with how it was checked and the result. The reference docs in `skills/albion-market/reference/` cite these ids.

- **Ids:** `VL-1xx` items, `2xx` markets and fees, `3xx` Black Market, `4xx` production, `5xx` upgrades and rerolls, `6xx` transport, `7xx` patches, `8xx` data sources, `9xx` tooling (HANDOFF §2–§3, §6.4).
- **Status:**
  - **V**: verified by official data (game dumps, AODP source code or live payloads, official patch notes) or by 2+ independent sources.
  - **S**: single source; used only as a configurable default.
  - **U**: unverified; the row gives the plan.
  - **derived**: follows from V facts.
  - **Corrected**: HANDOFF.md was wrong; the row gives the right fact.
  - **ASK**: needs an in-game check by the owner (numbered as in HANDOFF §14).
- **Date:** every check below was made on **2026-12-09** unless the row says otherwise.
- **Source keys** such as `[dump]` and `[afm-reroll]` are listed with their URLs and dates at the end.
- **Access limits:** wiki.albiononline.com, forum.albiononline.com and steamdb.info refuse automated fetches (HTTP 403). Quotes from them come from search-engine extracts and are marked *(via search)*. They never count as the only source of a V.

## Summary

| Status | Facts |
|---|---|
| V | 55 |
| Corrected: HANDOFF.md was wrong; the right fact is V, except VL-207, which waits for ASK 5f | 9 |
| derived from V facts | 2 |
| S, kept only as configurable defaults | 4 |
| V, with one part still open (the row gives the plan) | 6 |
| U (the row gives the plan) | 2 |
| **Total** | **78** |

Every open item has a plan; most of them close with the owner's in-game checks (ASK 5a–5f). The two U facts are the upgrade fee and place (VL-504, ASK 5e) and the Travel Planner multiplier G (VL-605, ASK 5c).

### Corrections to HANDOFF.md

| Id | HANDOFF said | The fact |
|---|---|---|
| VL-806 | REST allows 180 requests per minute | **100 per minute** and 300 per 5 minutes; 180 was the old website's figure |
| VL-807 | Continuous consumers should use gzip | **Every** request must accept compression, or it is limited to 1 request per 5 minutes |
| VL-803 | REST prices: "No depth" | The **`/api/v2/stats/orderbook`** endpoint (added 2026-09-29) returns depth per price level |
| VL-813 | NATS orders carry an initial amount | **There is no initial-amount field**; only the remaining `Amount` |
| VL-816 | An upload might be a full snapshot | An upload is **one in-game page of at most 50 orders**, never a snapshot, so page reconciliation is impossible |
| VL-207 | City buy orders accept the exact quality only | Wiki and the 2024-01-08 patch notes: city buy orders accept the **selected quality or higher**. ASK 5f to confirm |
| VL-410 | Caerleon crafting bonus includes Potions | Potion is **Brecilien's** (with Cape and Bag). Caerleon has Gathering Gear, Tools, Food, **War Gloves, Shapeshifter Staff** |
| VL-403 | The owner reports the day's bonus | AODP **`/api/v2/stats/festivities`** publishes it; map through `festivities.xml` |
| VL-801 | Swagger docs at `/api-docs` | `/api-docs` is the HTML viewer; the Swagger JSON is at **`/api/v2/swagger_doc`** |
| VL-405 | "[VERIFY] non-premium behaviour" | Without premium, focus regenerates **0 per day**; the cap is 30,000 |

## §4.1 Items and identifiers

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-101 | Ids look like `T5_MAIN_SWORD`; enchantment is a `@1`…`@4` suffix; quality is a separate field (1 Normal … 5 Masterpiece) | [dump], [nats], [rest] | Read `formatted/items.txt`; checked every one of 9,885 NATS orders: `EnchantmentLevel` equals the `@n` suffix and `QualityLevel` is 1–5 | Confirmed | V |
| VL-102 | Enchanted resources use their own id pattern | [dump], [nats], [rest] | `items.xml`: `T4_METALBAR_LEVEL1` with `enchantmentlevel="1"`; `formatted/items.txt` lists `T8_METALBAR_LEVEL4@4`; NATS sends `ItemTypeId` `T4_HIDE_LEVEL1@1` with `ItemGroupTypeId` `T4_HIDE_LEVEL1`; REST served `T4_ROCK_LEVEL1@1` and `T7_FIBER_LEVEL1@1` | Confirmed: base id `T<t>_<RES>_LEVEL<e>` plus `@<e>`. Rule kept: build every id from the dumps | V |
| VL-103 | Tiers T1–T8; enchantment .0–.4 | [dump] | `tier` 1–8 in `items.xml`; `<enchantment enchantmentlevel>` 1–4 | Confirmed. Tools and mounts have no enchantments | V |
| VL-104 | All per-item data is in the dumps | [dump] | Located each field: `shopcategory` and `shopsubcategory1`; `tier`; `enchantmentlevel`; `weight`; `itemvalue` (simple items); `craftingrequirements` and `craftresource` (artifacts included); `upgraderequirements`; names in `localization.xml` and `formatted/items.txt`; stations in `buildings.xml` `<craftingitemlist><craftitem>` (9,198 entries); droppable items in `loot.xml` | All located. BM eligibility is derived (VL-302) | V |
| VL-105 | Item value: read it from the dump if present, otherwise derive it | [dump], [afm-repair], [afm-reroll] | `itemvalue` is on 2,407 simple items (resources, artifacts). Refined resources follow 16 × 2^(tier + enchant − 4) in the dump. For equipment, IV = Σ(ingredient IV × count) / `amountcrafted`, artifacts included; verified on every T4 artifact (Rune ×4, Soul ×12, Relic ×28, Avalonian ×60 per non-artifact resource). Example: T4 Broadsword = 16×16 + 8×16 = 384, as in [afm-reroll] | Formula confirmed. **Open:** validation against ≥ 5 in-game values. Plan: Phase 1 `item_info` prints IV; the owner checks 2 items in the reroll window (ASK 5d) and 3 more in the repair window | V (formula) / U (validation) |

## §4.2 Markets and fees

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-201 | Every city has its own market | [nats], [rest], [aodp-server] | Orders arrive per location; REST returns one row per city | Confirmed | V |
| VL-202 | AODP location ids: BM 3003, Caerleon 3005, Bridgewatch 2004, Fort Sterling 4002, Lymhurst 1002, Martlock 3008, Thetford 7, Brecilien 5003 | [aodp-api], [aodp-server] `lib/location.rb`, [dump] `formatted/world.txt`, [nats], [rest] | Read the API page and server code; matched zone names in `world.txt` (each is a marketplace interior zone, e.g. 3005 = `Auction_House_Caerleon`); saw these ids in NATS and REST | Confirmed. Also: portals (301 …) merge into cities; `3013-Auction2` maps to 3005; the Rests (8, 1012, 4300) are Smuggler's Network markets | V |
| VL-203 | Setup fee 2.5%, paid up front on buy and sell orders | [dump] `gamedata.xml` `setupfee`, [wiki] Marketplace *(via search)*, [ata-trading], [snipe-orders], [grind-flip], [afm-flipper] | Read the constant; compared 5 guides | 0.025 in the dump; guides agree. It is charged again when an order is edited and not refunded on cancel | V |
| VL-204 | Sales tax 4% with premium, 8% without, paid by the seller | [dump] `transactiontax` 0.08 and `minimumtax` 1, [wiki] Premium *(via search)*, [ata-trading], [snipe-orders], [afm-flipper] | Read the constants; compared guides; fee history: [itf-p6] (2022-09-14) raised both rates by one point | 8% and the 1-silver minimum are in the dump; the premium halving is a server rule that 4 sources confirm. No change through client 1.32.050 | V |
| VL-205 | An instant sell (including every BM sale) pays sales tax only; an instant buy pays nothing; a round trip in one city costs ≈ 9% with premium | [afm-flipper], [afm-bmcraft], [ata-trading] + VL-203, VL-204 | Derived from the fee rules; guides state the instant-sell rule directly | Confirmed | derived (V inputs) |
| VL-206 | BM buy orders accept the requested quality or better | [wiki] Black Market *(via search)*, [afm-flipper], [afm-bmcraft], [snipe-bm] | Compared 4 sources; [nerdlodge] (2019) says "exact" and is outdated | Confirmed | V |
| VL-207 | City buy orders accept the exact quality only | [wiki] Marketplace *(via search)*, [cr-2024] *(via search)*, [ata-trading]; against: [afm-flipper] | The wiki says "Buy Orders accept items of the selected quality or higher"; the Crystal Raiders notes (Version 24.000.1, 2024-01-08) say "Quick Sell now sells to same or lower-quality Buy Orders" | **Contradicted**: city buy orders most likely accept higher quality too. Engine flag `cityBuyOrdersAcceptHigherQuality` (default true) until ASK 5f confirms | Corrected / ASK |
| VL-208 | Smuggler's Network: 1.5% setup fee, +4% per zone, capped at 40% (v2 scope) | [dump] `smugglersetupfee`, `distancefeefactor`, `maxdistance`; [afm-smuggler]; [rf-2025] | Read the constants; compared | 1.5%, 4% per zone, at most 10 zones (40%), 8% tax. The distance fee is paid by whoever completes the trade and is not discounted by premium | V |
| VL-209 | Order limits | [dump] `OrderDurations`; [ad-p4] | Read | Durations 12 h, 1 d, 7 d, 30 d. A buy order holds at most 9,990 units (since 2025-08-26) | V |

## §4.3 Black Market

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-301 | One BM per server, inside Caerleon; it only buys | [aodp-server] `lib/location.rb`, [dump] `templates/DEAD/3003_CTY_HL_T7_NON.template.xml` (fetched on its own at `d277a5c`; not among the 33 downloaded files), [gol-2017], [afm-flipper] | Read the server code; found `<criticaltile name="BLACKMARKET" type="actionbuilding">` in the Caerleon map template | Confirmed. AODP 3003 = the Caerleon city zone where the BM NPC stands | V |
| VL-302 | It buys equipment (weapons, off-hands, armor, bags, capes, gathering tools); items that cannot drop as loot cannot be sold to it | [afm-bmcraft], [ata-trading] (1,257 items, T2–T8, from loot tables at 1.32.050), [rf-p4] official fix 2025-03-26 | Compared lists; counts agree (e.g. 35 tools = 5 types × T2–T8 at .0) | Confirmed. Not bought: crystal weapons and off-hands, gatherer sets and backpacks, Avalonian tools, fishing rods, T1 gear, non-equipment. **Plan:** Phase 1 derives `bm_eligible` from `loot.xml` and checks it against items seen in BM buy orders | V |
| VL-303 | BM buy orders are generated by PvE; prices rise while undersupplied; no order means no sale | [gol-2017] (developer video), [nerdlodge], [snipe-bm], official tuning notes 2019-10-09 and 2021-01-13 | Compared | Confirmed in outline; no refill timing is published | V |
| VL-304 | *(new)* Players can list sell orders at the BM; the BM fills them when its price reaches the ask, so they compete with flips. Some 3003 rows are mislabelled Caerleon orders | [wiki] Black Market *(via search)*, [ata-trading], [gol-2017], [afm-flipper], [rf-p4]; [aodp-client] location logic; [rest]; [nats] | Read sources and client code. REST order book: a "Black Market" sell order for 352 `T4_RUNE`, which the BM cannot trade. NATS: all 33 offers at 3003 in Europe were BM-tradable gear | Confirmed. Rules: never buy from a 3003 offer; treat it as a competing ask; ignore 3003 rows for items that are not BM-eligible | V |
| VL-305 | Freshness: city sell orders stale after 180 min, BM buy orders after 45 min | [afm-flipper] | Read | These are Albion Free Market's data-retention settings, not game rules | S (configurable) |
| VL-306 | Minimum profit 15,000 silver (premium) | [afm-flipper] | Read | It is Albion Free Market's inclusion threshold, not a filter default | S (configurable) |
| VL-307 | Expensive high-enchant items can take weeks to sell; cheap low-tier orders fill fast | [afm-bmcraft] | Read | Plausible; Phase 6 measures BM-bid persistence from NATS | S |
| VL-308 | *(new)* AODP sees BM buy orders only when a Data Client user opens the BM | [nats], [rest], [aodp-client] | 15-minute capture of 3 servers: **0** BM buy orders. REST order book at 15:05 UTC: the newest BM bids for the 6 sampled items were 4.1–22.2 hours old | Confirmed. BM bids are the stalest input; the plugin must ask the owner to open the BM with the Data Client running | V |

## §4.4 Production

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-401 | RRR = B / (1 + B); royal base 0.18; crafting +0.15; refining +0.40; focus +0.59; oracles 15.3 / 24.8 / 36.7 / 43.5 / 47.9 / 53.9% | [dump] `craftingmodifiers.xml`, `gamedata.xml`; [amgg-refining]; [afm-cities]; [albion-tools]; [heaven]; [wiki] *(via search)* | Read the constants; computed the six oracles; they are unit tests in `CityBonusReportTests` | All six reproduce (15.25 / 24.81 / 36.71 / 43.50 / 47.92 / 53.92%). The multiplicative-focus model on one site is wrong | V |
| VL-402 | Base B for Caerleon, Brecilien, hideouts, islands | [dump] `craftingmodifiers.xml`, `hideouts.xml`; [afm-cities]; [afm-hideouts]; [8l9] | Generated 07-city-bonuses.md from the dump; compared with guides | Caerleon and Brecilien 0.18/0.18 (V). Rests: refining 0.15, crafting 0.18 (V). Personal islands: base 0 plus the city's specialties (V). Outlands hideouts: refining 0.15, crafting from biome and power level (data V, stacking S). Roads: refining 0.10, +0.10 for the zone's resource (V). **Guild islands U**: no source; not used in v1 | V / U |
| VL-403 | Daily bonus: +0.10 or +0.20 on the categories highlighted that day | [dump] `festivities.xml`; [afm-daily]; [amgg-refining]; [rest] festivities endpoint on all 3 servers | Read 76 `craftbonusevent` entries (38 categories; `COMMON_*` 0.10 weight 9, `RARE_*` 0.20 weight 1; `quantity="2"` per day). Fetched today's events, e.g. Europe `COMMON_CLOTH_ARMOR` and `COMMON_POTION`, Asia `RARE_GATHERERGEAR` | Confirmed, additive to B. **Correction:** readable automatically through AODP instead of asking the owner | V / Corrected |
| VL-404 | Which inputs are returned; is the lower-tier refined input returned? | [dump] `items.xml`; [tleytek] (code reading the same attribute) | Counted `maxreturnamount`: 9,963 occurrences, all "0", on artifacts, crests, hearts in crafting recipes, tokens, sigils and similar; read the refining recipes | Inputs with `maxreturnamount="0"` are never returned. Refining returns both the raw and the lower-tier refined input. The meaning of the attribute rests on its name and calculator code, so it is S. **Plan:** confirm with the craft window's return preview (ASK 5a). The hearts in the alternative refining recipes lack the attribute (U); v1 evaluates only the standard recipe | V (data) / S (meaning) / ASK |
| VL-405 | Focus: premium regenerates 10,000 per day; cap and non-premium? | [dump] `characters.xml`; [afm-focus]; [heaven] | Read `craftingfocusmax="30000"`, `premiumcraftingfocusregenerationperday="10000"`, `craftingfocusregenerationperday="0"` | Cap 30,000; premium 10,000 per day; **non-premium 0** | V |
| VL-406 | Focus per craft = baseFocus × 0.5^(FCE / 10000) | [dump] `gamedata.xml` `costreductionconstant` = 1.00695555005672 = 2^(1/100); [afm-fce]; [albionutil] | Checked the constant; reproduced T4 Broadsword 1,286 at FCE 31,000 → 149.99 ([afm-fce]) | Formula confirmed. `baseFocus` = `craftingfocus` on each enchantment's recipe. FCE per spec level: weapons and bags V; armor masteries U. v1 takes FCE per category from the profile | V |
| VL-407 | Station fee: nutrition = IV × 0.1125; fee = nutrition × rate / 100, rate in silver per 100 nutrition | [la-2021] official post; [dump] `ItemValueToNutrition` 0.1125; [amgg-refining] | Read | Formula and unit confirmed; applies to refining too. `maxuseagefee="1000"` is probably the rate cap (S). The owner reads actual rates in-game (ASK 5b) | V |
| VL-408 | Journal credit = fame / capacity × (full − empty); where fame per craft comes from | [dump] `items.xml` (`famevalue`, `maxfame`, `famefillingmissions`); [afm-beginner]; [afm-journals]; [grind-fame] | Rebuilt fame per refined unit from raw `famevalue` (T2–T8: 1.5, 7.5, 22.5, 90, 270, 645, 1,395); checked examples 540 / 33,480 / 44,640 | Fame, capacity and journal mapping confirmed. **Open (U):** artifact factor `destinyandjournalcraftfamefactor` 1.1–1.4 on 761 items, and whether premium's +50% fame fills journals. v1 applies neither (conservative) and shows the credit separately | V / U |
| VL-409 | Crafted quality distribution | [dump] `CraftingQualityChances` 689/250/50/10/1 and `CraftingQuality bonus="50"`; [afm-quality]; [wiki] *(via search)* | Reproduced Albion Free Market's 750-point example (Excellent or better 8.97%, Masterpiece 0.85%) with the roll model | Base table V; roll model V (2 sources + reproduction). HANDOFF assumed no table exists: one does. Priors are seeded from it and calibrated from the ledger (§10) | V |
| VL-410 | City bonus table (seed) | [dump] `craftingmodifiers.xml` mapped through `formatted/world.json`; generated by `Albion.Trader.Research city-bonuses` | Generated 07-city-bonuses.md; the tool compares it with the seed | All five royal cities match the seed. **Caerleon differs:** no Potion bonus (Potion is Brecilien's), plus War Gloves and Shapeshifter Staff. Brecilien: Cape, Bag, Potion. One popular database showing rotated city names is wrong ([albiondatabase-thetford]) | V / Corrected |
| VL-411 | Spec values change with patches | [df-notes] (2026-08-31) | Read | Leather armor FCE 15 → 12.5 and quality 0.375 → 0.3125 per level. Specs are profile data | V |
| VL-412 | Expected consumption = Σ count × (1 − RRR) over returnable inputs + full count of the rest | VL-401, VL-404 | Derived | — | derived |

## §4.5 Upgrades and rerolls

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-501 | Runes (.0→.1), souls (.1→.2), relics (.2→.3) of the item's tier; counts from the dump | [dump] `upgraderequirements`; [afm-enchant]; [grind-enchant]; [all4albion] | Read every item's upgrade requirements | Confirmed. Per step: 1H 288, 2H 384, chest and bags 192, head, shoes, off-hand and cape 96 (T6 city cape 96, as HANDOFF said) | V |
| VL-502 | .4 cannot be reached by upgrading | [dump]; [wiki] Enchanting *(via search)*; [grind-enchant] | Checked all 4,706 level-4 enchantments: none has `upgraderequirements` | Confirmed | V |
| VL-503 | Quality is kept when upgrading | [afm-enchant]; [all4albion]; [grind-enchant] | Compared | Confirmed | V |
| VL-504 | Silver cost of upgrading, if any; where it is done | [dump]; [wiki] *(via search)*; [grind-enchant]; [all4albion]; [afm-enchant] | No silver field in the data and no source mentions a fee. Place: Artifact Foundry (3 sources) or the crafting station (1 source) | **Unresolved.** Plan: ASK 5e. Until then the engine adds no fee and flags upgrade paths "fee unconfirmed" | U / ASK |
| VL-505 | Where rerolls are done | [wiki] Repair Station *(via search)*; [all4albion] | Compared | The Repair Station, "Reroll Quality" tab | V |
| VL-506 | Reroll cost = IV × m(q); the m(q) table | [dump] `RerollQuality/Items/CostModifier`; [afm-reroll]; [wiki] *(via search)* | Read the table (generated in 09-game-constants.md) | m = 4.4 / 5.5 / 6.6 / 27.5 by current quality (V). The cost also carries a server multiplier G that is not in the dumps; [afm-reroll] uses 1.156 (Americas, 2026-09-19). **Plan:** derive G from one quote and confirm the m ratio with a second (ASK 5d) | V (m) / U (G) / ASK |
| VL-507 | Outcome distribution; can quality drop? | [dump] `RerollQualityChances`; [afm-reroll]; [wiki] *(via search)* | Read the table; checked that no row gives a lower quality | Odds in 05-upgrades-and-rerolls.md. **Quality never drops**; every attempt costs silver | V |
| VL-508 | Reroll at the lowest enchantment, then upgrade | [afm-upgrade]; [profitforge-reroll]; VL-503, VL-105 | Compared; follows from quality being kept and IV doubling per enchantment | Confirmed | V |

## §4.6 Transport and risk

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-601 | Zone rules; Caerleon is ringed by red zones; Caerleon market → BM needs no travel | [wiki] *(via search)*; [afm-flipper]; VL-301 | Compared | Confirmed | V |
| VL-602 | Travel Planner: per stack `ceil(150 × W × F × Q × G) × D` | [wiki] Travel Planner *(via search)*; [afm-teleport] | Compared | Core formula V (2 sources). The per-stack `ceil` is in [afm-teleport] only (S). **Plan:** one in-game quote with two stacks (ASK 5c) | V / S / ASK |
| VL-603 | D = 1 for ring neighbours, 2 otherwise; Brecilien always 2 | [wiki] *(via search)*; official Beyond the Veil Patch 2 (2022-12-14, luggage to Brecilien "at the cost of travel between two non-adjacent Royal Cities"); [afm-teleport] | Compared | Confirmed | V |
| VL-604 | Travel factors (gear 1; resources by tier and enchantment; journals; luxury goods; Avalonian Energy; hearts) | [dump] `fasttravelfactor`; [afm-teleport] | Compared the whole table with the dump | Identical. T8.4 is capped at 256 | V |
| VL-605 | G, a per-server multiplier that changes over time | [wiki] *(via search)* ("Gold Market Stabilization", "Global Discount"); [afm-teleport] | Searched the dumps (`gamedata*.xml` and the per-server patch files): no such value | Not in the data. **Plan:** derive it from one single-stack quote: `G = cost / (150 × W × F × Q × D)` (ASK 5c); stored as `teleportMultiplier` | U / ASK |
| VL-606 | Can you teleport into Caerleon with luggage? | [wiki] Travel Planner and Trading *(via search)*; [ata-trading]; [afm-teleport] | Compared | **No**: the Travel Planner never carries tradable items into or out of Caerleon. Caerleon routes are hauls | V |
| VL-607 | Royal city → BM flips pay more but risk ganks; Brecilien is the most profitable and most dangerous source | [afm-flipper] | Read | Plausible; captured by `pLoss` per route class, which the owner sets (ASK 3) | S |

## §4.7 Patches

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-701 | Radiant Wilds (2026-04-13): no crafting or refining economy change | [amgg-radiant]; [steam-news] | Read | Confirmed | V |
| VL-702 | Dragonfire (2026-08-31): new content; leather armor spec nerf | [df-notes] (two mirrors of the official notes) | Read | Confirmed; Patches 1–4 (09-08, 09-23, 10-12, 11-02) change no crafting, refining, focus or fees | V |
| VL-703 | Latest patch | [steam-news]; [steam-p5]; [patched-p5]; [jeu-video]; [ata-patches] | Listed Steam announcements after 2026-11-02 | **Dragonfire Patch 5, 2026-11-26** (client 1.32.050). No hotfix found. Next major update "early next year" ([steam-devtalk]) | V |
| VL-704 | The pinned dump matches the live game | [dump] commit list; diff of 3452b69 against the previous dump | Read the commit dates and the diff | `d277a5c` (2026-11-26) contains Patch 5 content (cloth armor 0.15 penetration, Victory Emote craft time, Season 35 rewards) | V |

## §5 Data sources

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-801 | Hosts west / east / europe; Swagger at `/api-docs` | [aodp-swagger]; [aodp-api] | Fetched all three Swagger documents | Hosts confirmed. `/api-docs` is the HTML viewer; the JSON is `/api/v2/swagger_doc`. The old `/api-site/api.html` returns 404 | Corrected |
| VL-802 | `prices` returns min/max sell and buy prices with dates | [aodp-swagger]; [aodp-server] `market_data_service.rb`; [rest] | Called it; read the code | Confirmed: `sell_price_min/max`, `buy_price_min/max`, each with a `_date`. Only the last 24 h are considered; each value comes from the latest 5-minute bin | V |
| VL-803 | REST has no depth | [aodp-server] commit 5f8fb43 (2026-09-29); [aodp-swagger]; [rest] | Called `/api/v2/stats/orderbook` | **Corrected:** per-price-level depth for both sides, sell cheapest first, buy richest first | Corrected |
| VL-804 | `history`: sell side only; `time-scale` 1, 6, 24 | [aodp-swagger] ("Based on sell orders only"); [aodp-server]; [rest] | Called 1 h, 6 h and 24 h | Confirmed. 24 h is summed from 6 h rows; any other `time-scale` silently becomes 1; hourly rows are purged after 7 days | V |
| VL-805 | `charts` and `gold` endpoints | [aodp-swagger]; [aodp-server]; [rest] | Called both | Confirmed. `gold` is hourly silver per gold; with `count`, most recent first | V |
| VL-806 | Rate limits 180 per minute and 300 per 5 minutes | [aodp-swagger] (all 3 hosts); [aodp-server] `rack_attack.rb`; [aodp-website-2025] (the old 180) | Read | **100 per minute** and 300 per 5 minutes per IP; 429 responses carry `RateLimit-*` headers; repeat offenders are banned. The limits come from deployment settings and can change | Corrected |
| VL-807 | URL ≤ 4,096 characters; continuous consumers must use gzip | [aodp-swagger]; [aodp-server] PR #132 (2026-10-18) | Read | URL limit confirmed. **Every** request must accept gzip, deflate, br or zstd, or it is limited to 1 per 5 minutes | Corrected |
| VL-808 | Price 0 and minimum dates mean "no data" | [rest]; [aodp-server] | Counted: 151 of 240 price rows were empty, with `0001-01-01T00:00:00` dates | Confirmed | V |
| VL-809 | *(new)* `locations=` accepts names or ids | [aodp-api]; [aodp-server] `lib/location.rb`; live call | Called with `locations=3005,Black%20Market,fortsterling,8` | Names (spaces, apostrophes and case ignored) and ids both work. **An unknown name silently becomes location 0**, so the client must send ids. A portal id returns only blank rows | V |
| VL-810 | NATS hosts, ports, public credentials; `*.deduped` topics; `*.ingest` carry duplicates | [aodp-dev]; [nats] | Connected to all three servers and recorded | Confirmed. Also published: `festivities.deduped`, `marketorders.deduped.bulk` | V |
| VL-811 | The JSON shape of a market order; is the location numeric? | [nats] (9,885 orders, 3 servers); [aodp-client] `lib/market.go`; [aodp-server] dedupe service | Parsed every message | All 9,885 orders have exactly the same 10 keys (08-data-sources.md). Every `Id` is above 2^31, so it needs a 64-bit integer; **`LocationId` is a number** (`7`, not `"0007"`); `Expires` is ISO without a zone, up to 60 days ahead | V |
| VL-812 | Are prices scaled ×10,000? | [nats]; [rest]; [aodp-server] (`UnitPriceSilver /= 10000`) | Cross-checked: all 269 captured orders for the sampled items appeared at exactly the same price in the REST order book | **Whole silver** on the deduped stream | V |
| VL-813 | Orders carry an initial amount | [nats]; [aodp-client] | Parsed; read the struct | **Corrected:** no such field. `Amount` is what remains, and the same `Id` re-arrives with a smaller `Amount` as it fills | Corrected |
| VL-814 | History messages reference items by numeric `AlbionId` | [nats]; [dump] `formatted/items.txt`; [aodp-server] | Checked every history message, 1,312 of 1,312 (217 in the 15-minute run, 1,095 in the 60-minute run): `AlbionId` = the index in `items.txt`, and `AlbionIdString` (added by the deduped stream) = the name at that index | Confirmed. Use `AlbionIdString`; keep `AlbionId` to detect index drift after a patch | V |
| VL-815 | History timestamps are .NET ticks | [aodp-dev]; [nats] | Decoded every timestamp | Confirmed; all decode to whole UTC hours. `Timescale` 0 = hourly buckets, 1 and 2 = 6-hour buckets | V |
| VL-816 | Is one upload a full snapshot of a page? | [aodp-client] (one upload per game response page); [aodp-server] (more than 50 orders is rejected); [nats] | Read the code; observed | **Corrected:** an upload is whatever page, sort and filter the player viewed, never a snapshot. No page reconciliation: track `last_seen` and expire | Corrected |
| VL-817 | Coverage is whatever Data Client users open | [nats]; VL-308 | Counted: Europe produced orders for 248 items in 6 markets in 15 minutes; no BM bids anywhere | Confirmed; gaps are normal and are surfaced | V |
| VL-818 | *(new)* Daily bonus events are published by AODP | [rest] `/api/v2/stats/festivities` on all 3 hosts; [aodp-dev] (`festivities.deduped`) | Called; mapped names through `festivities.xml` | `Kind 2`, `Category "GENERAL"` events = the day's 2 production bonuses; `ExpiresAt` = next downtime (10:00 UTC Europe and Americas, 23:00 UTC Asia) | V |
| VL-819 | Gold prices on NATS | [nats]; [rest] `gold.json`; [aodp-server] | Recorded `goldprices.deduped` for 75 minutes in total; compared every hour that NATS and REST share | 6 messages, all in the 60-minute run (Europe 4, Americas 1, Asia 1). Shape `{"Prices":[…],"Timestamps":[…]}`, newest first, 25, 169 or 673 hourly points. Prices are **raw ×10,000**, timestamps are ticks. REST = price / 10,000, truncated (e.g. 102,016,028 → 10,201), matching on all three servers. Gold uploads are rare, so REST `gold.json` stays the gold source | V |
| VL-820 | The Data Client uploads the markets the player opens | [aodp-client] | Read `operation_auction_get_offers.go`, `operation_join.go`, `albion_state.go` | Confirmed. Orders are tagged with the zone the client tracks, which explains the mislabelled 3003 rows (VL-304) | V |
| VL-821 | Dumps: `items`, `world`, `craftingmodifiers`, localization, plus newer files; pin by sha | [dump] | Downloaded 33 files (localization included) at `d277a5c` with `scripts/fetch-dumps.ps1` and parsed them with `Albion.Trader.Research` | Confirmed; the files used are listed in 08-data-sources.md | V |

## Tooling (HANDOFF §2, §3, §6.4)

| Id | Fact | Sources | Method | Result | Status |
|---|---|---|---|---|---|
| VL-901 | D2: `net10.0` is still the current LTS | [dotnet-releases] | Read the release index; ran `dotnet --list-sdks` | .NET 10 is the active LTS (end of support 2028-11-14); .NET 11 shipped as STS with the same end date. SDK 10.0.300 is installed. D2 holds | V |
| VL-902 | Plugin dev loop: `claude --plugin-dir .`, `/reload-plugins`, `claude plugin validate .`; a root `CLAUDE.md` is not loaded; tool names `mcp__plugin_<plugin>_<server>__<tool>` | [cc-plugins]; `claude --help` | Read the docs and the CLI help | All confirmed. `plugin.json` itself is optional (only `name` is required when present) | V |
| VL-903 | The MCP host sketch in HANDOFF §6.4 | [mcp-sdk] v2.4.1 | Read the getting-started doc and the source at the release tag | Shape confirmed (`AddMcpServer().WithStdioServerTransport()`, `[McpServerToolType]`, `[McpServerTool]`). Needs `Microsoft.Extensions.Hosting`. `WithToolsFromAssembly` is not trim/AOT-safe: Phase 1 uses `WithTools<T>()` | V |
| VL-904 | D8: xUnit + Shouldly; avoid FluentAssertions 8 | [xunit-v3]; [fa-licence]; [shouldly] | Read the release notes and licences | FluentAssertions 8 needs a paid licence for commercial use; Shouldly 4.3.0 is BSD-3. xUnit v3 4.x on the .NET 10 SDK needs Microsoft Testing Platform mode; see ADR 0001 | V |

## Sources

Game data and live data:
- `[dump]` ao-bin-dumps at `d277a5cf8a76535f1dccadbf35b36350ae2665aa` (2026-11-26): https://github.com/ao-data/ao-bin-dumps. Downloaded with `scripts/fetch-dumps.ps1` into the local data directory.
- `[nats]` NATS recordings made on 2026-12-09 with `Albion.Trader.Research nats-record`: all topics on all three servers 14:28–14:43 UTC; gold and history 14:31–15:31 UTC. Excerpts are in `server/tests/fixtures/nats/`.
- `[rest]` REST samples made on 2026-12-09 15:05 UTC with `scripts/fetch-rest-samples.ps1`; in `server/tests/fixtures/rest/`.

AODP:
- `[aodp-swagger]` https://europe.albion-online-data.com/api/v2/swagger_doc (also `west.`, `east.`); viewer at https://europe.albion-online-data.com/api-docs
- `[aodp-api]` https://www.albion-online-data.com/api/
- `[aodp-dev]` https://europe.albion-online-data.com/developer
- `[aodp-server]` https://github.com/ao-data/albiondata-server-rails at `67037eb4e6f7cd9b2305e0d1d15244d73078c779` (2026-11-28)
- `[aodp-client]` https://github.com/ao-data/albiondata-client at `c6edd9456bec4657755c25f173e8ebc7a31a17f7` (2026-10-12); issues #35, #110, #199
- `[aodp-website-2025]` https://github.com/ao-data/albion-data-website/blob/d48ec1e865/api-info/api-info.md (archived, 2025-02-23)

Official notes:
- `[steam-news]` https://api.steampowered.com/ISteamNews/GetNewsForApp/v2/?appid=761890&count=40&maxlength=300&format=json
- `[steam-p5]` Changelog: Dragonfire Patch 5 (2026-11-26): https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1850460852984814
- `[steam-devtalk]` Dev Talk: Development Update October 2026 (2026-10-16): https://steamstore-a.akamaihd.net/news/externalpost/steam_community_announcements/1846651706680832
- `[df-notes]` Dragonfire (2026-08-31): https://patchbot.io/games/albion-online/articles/1275-dragonfire-update and https://patched.gg/games/albion-online/changelog-dragonfire-update; Patches 1–4: https://patchbot.io/games/albion-online/articles/1350-dragonfire-patch-1, …/1533-dragonfire-patch-2, …/1751-dragonfire-patch-3, …/2045-dragonfire-patch-4
- `[rf-p4]` Rogue Frontier Patch 4 (2025-03-26): https://devtrackers.gg/albion/p/ede353bf-rogue-frontier-patch-4
- `[rf-2025]` Rogue Frontier Update (2025-02-03), mirror: https://www.tuxdb.com/game/8545&gamenews=1&bdate=1738588547
- `[ad-p4]` Abyssal Depths Patch 4 (2025-08-26): https://devtrackers.gg/albion/p/7d7d3d4f-abyssal-depths-patch-4
- `[itf-p6]` Into the Fray Patch 6 (2022-09-14): https://devtrackers.gg/albion/p/4f4fe5e9-14-september-2022-into-the-fray-patch-6
- `[la-2021]` Usage fee and crafting changes, Lands Awakened (2021-11-24): https://devtrackers.gg/albion/p/510446ae-usage-fee-and-crafting-changes-lands-awakened-update
- `[cr-2024]` Crystal Raiders Update (2024-01-08), *(via search)*: https://forum.albiononline.com/index.php/Thread/190378-8-January-2024-Crystal-Raiders-Update/
- `[wiki]` https://wiki.albiononline.com/wiki/ pages Marketplace, Premium, Black_Market, Quality, Repair_Station, Enchanting, Travel_Planner, Trading, Resource_return_rate, Crafting, Specializations, Version_24.000.1, *(via search)*

Community (publication date, last update):
- `[afm-flipper]` https://albionfreemarket.com/articles/view/albion-online-black-market-flipper-tutorial (2024-07-19, 2026-11-29)
- `[afm-bmcraft]` https://albionfreemarket.com/articles/view/albion-online-black-market-crafting-guide (2026-11-03, 2026-11-13)
- `[afm-teleport]` https://albionfreemarket.com/articles/view/how-albion-online-teleport-costs-are-calculated (2026-07-14, 2026-11-03)
- `[afm-smuggler]` https://www.albionfreemarket.com/articles/view/albion-online-smuggler-s-dens-and-smuggler-s-network-tutorial (2025-01-15, 2026-12-08)
- `[afm-enchant]` https://albionfreemarket.com/articles/view/how-to-enchant-gear-in-albion-online-with-runes-souls-and-relics (2026-11-03)
- `[afm-reroll]` https://albionfreemarket.com/articles/view/quality-reroll-costs-and-chances-in-albion-online (2026-09-19)
- `[afm-upgrade]` https://albionfreemarket.com/upgrade-calculator
- `[afm-cities]` https://albionfreemarket.com/articles/view/albion-online-crafting-and-refining-city-bonuses (2026-11-03, 2026-11-27)
- `[afm-hideouts]` https://albionfreemarket.com/articles/view/albion-online-hideouts-guide (2026-11-29)
- `[afm-daily]` https://albionfreemarket.com/articles/view/albion-online-daily-production-bonus-chances (2026-11-13)
- `[afm-focus]` https://albionfreemarket.com/articles/view/focus-in-albion-online-how-to-get-it-how-much-per-day-and-where-to-spend-it (2026-11-03)
- `[afm-fce]` https://albionfreemarket.com/articles/view/how-crafting-specialization-reduces-focus-costs-in-albion-online (2026-07-21, 2026-09-19)
- `[afm-quality]` https://albionfreemarket.com/articles/view/how-crafting-quality-chances-work-in-albion-online (2026-08-14, 2026-09-19)
- `[afm-repair]` https://albionfreemarket.com/articles/view/how-albion-online-repair-costs-are-calculated (2026-07-14, 2026-11-03)
- `[afm-beginner]` https://albionfreemarket.com/articles/view/albion-online-crafting-guide-for-beginners (2026-11-03)
- `[afm-journals]` https://albionfreemarket.com/articles/view/albion-online-laborers-and-journals-guide (2026-11-03, 2026-11-21)
- `[ata-trading]` https://allthingsalbion.com/en/activities/trading/ (data 1.32.050)
- `[ata-patches]` https://allthingsalbion.com/en/patchnotes/
- `[snipe-bm]` https://albionsnipe.com/guides/black-market-flipping (2026-07-30)
- `[snipe-orders]` https://albionsnipe.com/guides/buy-order-or-sell-order (2026-07-31)
- `[grind-flip]` https://albiononlinegrind.com/guides/market-flipping-guide (2024-03-18, 2026-08-26)
- `[grind-enchant]` https://albiononlinegrind.com/guides/item-enchanting-guide (2026-11-04)
- `[grind-fame]` https://albiononlinegrind.com/table/item-crafting-fame
- `[all4albion]` https://all4albion.com/guides/albion-online-item-enchanting-guide/
- `[profitforge-reroll]` https://albionprofitforge.com/guides/quality-reroll
- `[amgg-refining]` https://albionmarket.gg/guides/best-refining-city-setup (2026-07-09)
- `[amgg-radiant]` https://albionmarket.gg/guides/radiant-wilds-update
- `[heaven]` https://heaven-guardian.com/albion-online-refining-guide/ (2026-11-23)
- `[8l9]` https://albion-8l9.pages.dev/posts/albion-online-what-is-focus (2023)
- `[albionutil]` https://albionutil.com/en/guide
- `[albion-tools]` https://albion-tools.com/en/guias/refinamiento-albion-online (2026-11-10)
- `[tleytek]` https://github.com/tleytek/Albion-Tools-Alternate
- `[patched-p5]` https://patched.gg/games/albion-online/changelog-dragonfire-patch-5
- `[jeu-video]` https://jeu.video/en/article/albion-online-dragonfire-patch-5-crystal-league (2026-11-26)
- `[nerdlodge]` https://nerdlodge.com/albion-online-black-market (2019-05-01; outdated)
- `[gol-2017]` https://gamingonlinux.com/2017/06/albion-onlines-new-black-market-feature-is-sounding-really-interesting (2017-06-02)
- `[albiondatabase-thetford]` https://www.albiondatabase.com/crafting-locations/thetford (cautionary example; 403 to automated fetches)

Tooling:
- `[dotnet-releases]` https://dotnetcli.blob.core.windows.net/dotnet/release-metadata/releases-index.json
- `[cc-plugins]` https://code.claude.com/docs/en/plugins/components, …/plugins/manifest-reference, …/plugins/cli-reference, …/skills, …/mcp
- `[mcp-sdk]` https://github.com/modelcontextprotocol/csharp-sdk/blob/v2.4.1/docs/concepts/getting-started.md and …/src/ModelContextProtocol/McpServerBuilderExtensions.cs
- `[xunit-v3]` https://xunit.net/releases/v3/4.0.0 and https://xunit.net/docs/getting-started/v3/microsoft-testing-platform
- `[fa-licence]` https://www.nuget.org/packages/FluentAssertions/8.11.0
- `[shouldly]` https://www.nuget.org/packages/Shouldly/4.3.0
