# Albion trading knowledge base: overview

This folder is the game knowledge behind Albion Trader. The `albion-market` skill links here for depth. Every fact carries a status, and every non-obvious fact has an entry in `docs/verification-log.md` (`VL-nnn`).

**Snapshot:** game data from ao-bin-dumps `d277a5c` (2026-11-26, Dragonfire Patch 5, client 1.32.050); live data and sources checked 2026-12-09.

## Hard rules

1. **Advisory only.** Never automate game input, read game memory, or capture, modify or inject packets. Market data comes from the Albion Data Client, which only observes.
2. **Numbers come from tools.** Prices, constants and results come from tool output, the dumps or this folder. Never estimate a price or a game constant from memory.
3. **Data has an age.** Always say how old a price is. Black Market orders vanish within minutes, so tell the owner to confirm in-game before spending.

## Status legend

| Mark | Meaning |
|---|---|
| **V** | Verified: official data (game dumps, AODP source or live payloads, official patch notes) or 2+ independent sources |
| **S** | Single source; usable as a configurable default, never as a hard constant |
| **U** | Unverified; the plan to resolve it is in the verification log |
| **derived** | Follows from V facts |
| **ASK** | Needs the owner's in-game check; listed in the Phase 0 report |

## Map

| File | Covers |
|---|---|
| 01-items-and-ids.md | Item, enchantment and quality ids; per-item data; item value |
| 02-markets-and-fees.md | Locations, fees, taxes, order types, quality matching |
| 03-black-market.md | What the BM buys, how its orders appear and vanish, BM sell orders |
| 04-production.md | RRR, production bonuses, daily bonus, focus, station fee, journals, quality |
| 05-upgrades-and-rerolls.md | Enchantment upgrades and quality rerolls |
| 06-transport-and-risk.md | Zones, Travel Planner cost, hauling risk |
| 07-city-bonuses.md | **Generated** production bonuses per location |
| 08-data-sources.md | AODP REST and NATS formats with real payloads, dumps, Data Client |
| 09-game-constants.md | **Generated** constants from `gamedata.xml` |
| patch-watch.md | Patch history and the dump-update procedure |

## The model in one page

- **Item state** = (item id with enchantment, quality 1–5, location). Ids come from the dumps; see 01.
- **Markets.** Every city has its own order book. A **sell order** ("offer") is an ask; a **buy order** ("request") is a bid. Filling an order is "instant". Placing an order costs a 2.5% setup fee; the seller pays a 4% sales tax with premium (8% without); see 02.
- **Black Market** (inside Caerleon) only buys gear. Its buy orders are created by PvE activity. It takes the requested quality or better, and it can also fill player sell orders listed at the BM; see 03.
- **Production.** The return rate is `RRR = B / (1 + B)`, where `B` sums location base, category bonus, focus (+0.59) and the daily bonus. Artifacts and other `maxreturnamount="0"` inputs are never returned; see 04 and 07.
- **Upgrades** (.0→.1→.2→.3 with runes, souls, relics) keep quality. **Rerolls** never lower quality and cost item value × a quality modifier × a server multiplier. So reroll at the lowest enchantment, then upgrade; see 05.
- **Transport.** Caerleon is ringed by red zones (full loot) and the Travel Planner never carries luggage into or out of it; see 06.

## Glossary

| Term | Meaning |
|---|---|
| AODP | Albion Online Data Project: the community market-data service (REST + NATS) |
| Data Client | AODP's uploader that observes the market screens the player opens |
| BM | Black Market, AODP location 3003 |
| Bid / ask | Highest buy order / lowest sell order |
| B | Total production bonus (fraction); RRR = B / (1 + B) |
| RRR | Resource return rate: the expected share of returnable inputs given back |
| IV | Item value: a fixed game number per item, not a price |
| FCE | Focus cost efficiency, from specs; focus cost halves per 10,000 FCE |
| Nutrition | IV × 0.1125; station fees are set per 100 nutrition |
| G | The per-server multiplier on Travel Planner and reroll costs; not in the dumps |
| Enchantment | .0–.4, written `@n` in market ids (`T6_2H_WARBOW@1`) |
| Quality | 1 Normal, 2 Good, 3 Outstanding, 4 Excellent, 5 Masterpiece |
