# Markets and fees

Status marks as in 00-overview.md; `VL-nnn` points to `docs/verification-log.md`.

## Locations

Every city has its own market and order book (V). AODP identifies a market by the game's zone number, as an integer.

| AODP id | Market | Game zone of the city | Notes |
|---|---|---|---|
| 7 | Thetford | 0000 | The marketplace zone is `0007` |
| 1002 | Lymhurst | 1000 | |
| 2004 | Bridgewatch | 2000 | |
| 3008 | Martlock | 3004 | |
| 4002 | Fort Sterling | 4000 | |
| 3005 | Caerleon | 3003 | AODP also maps the second Caerleon market `3013-Auction2` to 3005 |
| 5003 | Brecilien | 5000 | |
| **3003** | **Black Market** | 3003 | The Caerleon city zone, where the BM NPC stands. See 03-black-market.md |

Status: V (VL-202: AODP API page, AODP server `lib/location.rb`, ao-bin-dumps `formatted/world.txt`, and live NATS and REST payloads).

Other ids that appear in the data:
- City portal markets (301, 1301, 2301, 3301, 4301) are merged into their city by AODP.
- The Rests (Morgana's 8, Merlyn's 1012, Arthur's 4300) and the black-zone Smuggler's Dens form the **Smuggler's Network**, a separate shared market. It is v2 scope.

## Order types

| Action | What happens | Who pays what |
|---|---|---|
| Place a **sell order** (offer) | Lists items at your ask | 2.5% setup fee up front; sales tax when it sells |
| Place a **buy order** (request) | Locks your silver at your bid | 2.5% setup fee up front only |
| **Instant sell** (fill a buy order, including every BM sale) | You get the bid | Sales tax only |
| **Instant buy** (fill a sell order) | You pay the ask | Nothing extra |

- **Setup fee: 2.5%** of the order value on buy and sell orders, paid when the order is placed and charged again when it is edited. It is not refunded on cancel. Status V (VL-203: `gamedata.xml` `setupfee` 0.025, plus 5 community guides).
- **Sales tax: 8% without premium, 4% with premium**, paid by the seller only, minimum 1 silver. Status V (VL-204). The dump stores 8% and the 1-silver minimum; the premium halving is a server rule confirmed by the wiki and four current guides.
- The rates have been unchanged since Into the Fray Patch 6 (2022-09-14) up to client 1.32.050.
- Order durations offered: 12 h, 1 day, 7 days, 30 days (dump). A buy order holds at most 9,990 units (Abyssal Depths Patch 4, 2025-08-26), but you can place several.
- **Open details:** fees are rounded up; whether that happens per unit or per order is not confirmed. Whether an edit re-charges 2.5% on the full new value or only on the difference is not confirmed. Both are under 1 silver per unit or rare, so v1 rounds per order and charges the full value on edit (conservative).

## Fee math (derived)

With `tax` = 0.04 (premium) or 0.08:

```
instant sell at bid P, n units  → receive  n × P × (1 − tax)
instant buy at ask P, n units   → pay      n × P
buy order at P, n units         → pay      n × P × 1.025            (setup fee paid up front)
sell order at P, n units, sold  → receive  n × P × (1 − tax) − n × P × 0.025
```

- Round trip inside one city (buy order, then sell order): 2.5% + 2.5% + 4% ≈ **9%** with premium, 13% without.
- Everything sold to the BM is an instant sell: tax only.

## Quality matching

| Order book | Accepts | Status |
|---|---|---|
| **Black Market buy orders** | The requested quality **or better** | **V** (VL-206: wiki, Albion Free Market ×2, albionsnipe; one 2019 source says exact) |
| **City buy orders** | **Probably the selected quality or better as well.** HANDOFF.md assumed exact quality only | **Contradicted, ASK** (VL-207) |

Evidence on city buy orders:
- The wiki Marketplace page says "Buy Orders accept items of the selected quality or higher".
- The Crystal Raiders Update (2024-01-08, Version 24.000.1) notes say "Quick Sell now sells to same or lower-quality Buy Orders".
- Only one guide, Albion Free Market, says city orders take "only … the exact quality".

What this changes:
- `Exit`: a higher-quality item can be sold instantly into a lower-quality **city** bid too.
- S5 (buy-order sourcing): a city buy order for quality q can be filled with a better item at the same price. That is good for the buyer, but sellers will then fill it with q, so the fill-time estimate is unchanged.

The engine keeps this as a profile switch (`cityBuyOrdersAcceptHigherQuality`, default true) until the owner confirms it in-game (ASK 5f).

## Smuggler's Network (v2 only)

From the dump: 1.5% setup fee, 8% sales tax, and a distance fee of 4% of the price per zone, at most 10 zones (40%). Official notes say the player completing the transaction pays the distance fee and premium does not discount it. Status V for the values (dump + Albion Free Market); not used in v1.
