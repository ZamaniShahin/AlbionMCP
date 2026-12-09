# Transport and risk

Status marks as in 00-overview.md; `VL-nnn` points to `docs/verification-log.md`.

## Zones (V, VL-601)

| Zone | Rule |
|---|---|
| Blue and yellow | No full loot |
| Red | Full-loot PvP |
| Black | The Outlands: full loot |

- Caerleon is ringed by red zones, so every haul from another royal city into Caerleon crosses them.
- Caerleon market (3005) → Black Market (3003) needs no travel: both are in Caerleon.
- Flips that buy in a royal city and sell to the BM earn more but risk ganks. Brecilien is usually the most profitable and the most dangerous place to buy (S).

## Travel Planner (teleport with luggage)

For each item stack:

```
stackCost = ceil(150 × W × F × Q × G) × D
total     = Σ stackCost over the stacks carried
```

| Symbol | Meaning | Status |
|---|---|---|
| W | Weight of one unit in kg (`items.xml` `weight`) | V (dump) |
| F | Travel factor (`items.xml` `fasttravelfactor`; 1 when absent) | V: Albion Free Market's table matches the dump exactly (VL-604) |
| Q | Units in the stack | V |
| G | Per-server multiplier that changes over time ("Global Discount", "Gold Market Stabilization") | **U, ASK 5c** (VL-605) |
| D | Distance: 1 between ring neighbours, 2 for any other pair; Brecilien is always 2 | V (wiki + official Beyond the Veil Patch 2 + Albion Free Market; VL-603) |
| `ceil` per stack | Each stack is rounded up separately before × D | S (Albion Free Market only); one in-game quote settles it (ASK 5c, VL-602) |

- The core `150 × weight × factor × distance` is V (wiki + Albion Free Market, VL-602).
- Quality, market value and item power do not count. Non-tradable items cost nothing.
- **Ring:** Thetford – Fort Sterling – Lymhurst – Bridgewatch – Martlock – Thetford.
- **Caerleon: no luggage in or out.** The Travel Planner never carries tradable items into or out of Caerleon (V: wiki Travel Planner and Trading pages, allthingsalbion, Albion Free Market; VL-606). Caerleon routes are therefore always hauls, and hauls carry risk.
- **Derive G from one quote with a single stack:** `G = cost / (150 × W × F × Q × D)`. Phase 1 stores it as `teleportMultiplier` in the profile.

### Travel factors (V)

| Item | .0 | .1 | .2 | .3 | .4 | kg per unit |
|---|---|---|---|---|---|---|
| Gear, bags, capes, mounts, food, potions | 1 | 1 | 1 | 1 | 1 | per item |
| T1–T3 resources | 1 | | | | | |
| T4 resources | 2 | 4 | 8 | 16 | 32 | 0.51 |
| T5 resources | 4 | 8 | 16 | 32 | 64 | 0.76 |
| T6 resources | 8 | 16 | 32 | 64 | 128 | 1.14 |
| T7 resources | 16 | 32 | 64 | 128 | 256 | 1.71 |
| T8 resources | 32 | 64 | 128 | 256 | 256 (capped) | 2.56 |

| Item | Factor |
|---|---|
| Crafting journals, T2–T8 | 58, 35, 51, 51, 68, 115, 211 |
| Gathering journals, T2–T8 | 58, 89, 154, 204, 410, 985, 1966 |
| Luxury goods, rarity 1 / 2 / 3 | 3 / 7 / 27 |
| Avalonian Energy | 16 |
| Faction hearts | 256 |

### Worked examples (for Phase 3 tests)

- 3 × T6 Broadsword (W 11.4, F 1), Martlock → Bridgewatch (ring neighbours, D 1), G = 1.156:
  `ceil(150 × 11.4 × 1 × 3 × 1.156) × 1 = ceil(5,930.28) = 5,931` silver.
- The same 3 swords as three single-unit stacks cost `3 × ceil(1,976.76) = 5,931`. Splitting can only add rounding, never remove it.
- 1,000 × T5.1 planks (W 0.76, F 8), Fort Sterling → Lymhurst (D 1), G = 1: `ceil(912,000) = 912,000` silver. Teleporting enchanted resources is rarely worth it.

## Risk (v1 model)

```
expectedLoss = pLoss(routeClass) × cargoValue
```

| Route class | Example | pLoss |
|---|---|---|
| `safe` | Caerleon market → BM; anything without travel | 0 |
| `royalToCaerleon` | Haul from a royal city through the red zones | Owner's estimate (ASK 3) |
| `brecilienToCaerleon` | Haul from Brecilien | Owner's estimate (ASK 3) |

- `cargoValue` is what the owner would lose: the acquisition cost of everything carried.
- The mount's capacity (ASK 2) caps the units per trip. A path needing more trips is split, and each trip carries its own risk.
- The owner's `riskTolerance` filters route classes. The model is deliberately simple and adjustable, and every result shows its risk class.
