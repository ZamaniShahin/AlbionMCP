# Black Market

Status marks as in 00-overview.md; `VL-nnn` points to `docs/verification-log.md`.

## What it is (V, VL-301)

- There is one Black Market (BM) per server, inside Caerleon. AODP calls it location **3003**, the Caerleon city zone where the BM NPC stands; the Caerleon market is 3005.
- The BM turns player-made gear into mob loot and chest rewards. When a mob is due to drop an item the BM holds, the item comes from that stock.
- **Players cannot buy from the BM.** Selling to it is an instant sell: sales tax only, no setup fee (see 02-markets-and-fees.md).
- It accepts the **requested quality or better** (VL-206).

## What it buys (V, VL-302)

| Buys | Does not buy |
|---|---|
| Weapons, including artifact weapons, War Gloves and Shapeshifter Staffs | Crystal weapons and off-hands |
| Off-hands | Gatherer gear sets and gathering backpacks |
| Cloth, leather and plate armor, helmets and shoes | Avalonian tools and fishing rods |
| Bags, including Satchels of Insight | T1 gear |
| Capes | Anything that is not equipment: mounts, food, potions, resources, artifacts, journals, furniture |
| Gathering tools, at .0 only (tools have no enchantments) | |

- One source counts 1,257 BM items, T2–T8, from the loot tables at data version 1.32.050.
- **Items that cannot drop as loot cannot be sold to the BM.** An official fix of 2025-03-26 (Rogue Frontier Patch 4) stopped such items being listed there.
- **Per-item eligibility is derived, not hard-coded.** Phase 1 marks an item BM-eligible when the dump's `loot.xml` can drop it, and checks that against the items seen in BM buy orders. An item in BM buy orders but not in `loot.xml`, or the reverse, is logged for review.

## How its buy orders appear and vanish

- **Creation (V, VL-303):** mob kills have a chance to create a BM buy order. Once enough orders for an item are open, the BM raises its price, and the price drops again when players deliver. The orders are funded from part of mob silver drops. No official refill timing exists.
- **They vanish fast.** Other players, including bots on Europe according to one 2026 report, fill profitable BM orders within minutes.
- **AODP sees a BM order only when a Data Client user opens the BM screen.** In a 15-minute capture of all three servers on 2026-12-09, **no BM buy order arrived on NATS at all**. In the REST order book fetched at 15:05 UTC the same day, the newest BM bids for the sampled items were 4–22 hours old.

So BM bids are usually the oldest and least reliable price in any opportunity. That is why the default freshness window for BM bids is short (below), and why the plugin tells the owner to open the BM with the Data Client running before acting.

## BM sell orders (V, VL-304)

Players can list **sell orders at the BM NPC** at their own price, paying the normal 2.5% setup fee. The BM does not buy them at once: it fills a listing only when its own price for that item and quality rises to the ask. Players cannot buy these listings.

- AODP reports them as `offer` rows at location 3003; the REST order book shows them as the `sell` side of "Black Market".
- **Never treat a 3003 offer as stock you can buy.** Treat it as a competing ask: new BM demand at or above its price fills that listing first, and may never appear as an order you can fill.
- **Some 3003 rows are mislabelled.** The Data Client tags an order with the zone it believes the player is in; if it misses the move into the Caerleon market (3005), Caerleon orders are tagged 3003. Evidence:
  - The REST order book showed a "Black Market" sell order for 352 `T4_RUNE`, which the BM cannot trade.
  - All 33 offers at 3003 in the 15-minute NATS capture were BM-tradable gear, so the error is uncommon.
  
  Rule: at 3003, ignore every row, bid or offer, for an item that is not BM-eligible.

## Community defaults (S, configurable)

| Setting | Default | Source and status |
|---|---|---|
| Freshness: city sell orders | 180 min | Albion Free Market's data-retention setting, not a game rule (S, VL-305) |
| Freshness: BM buy orders | 45 min | Same source (S, VL-305) |
| Minimum profit per flip | 15,000 silver (premium) | Albion Free Market's inclusion threshold (S, VL-306) |
| Time to sell | Expensive high-enchant items can take weeks; cheap low-tier orders go fast | S |

All of these live in the owner's profile (`freshness`, `thresholds`) and are tuned in Phase 6 from observed BM-bid persistence.
