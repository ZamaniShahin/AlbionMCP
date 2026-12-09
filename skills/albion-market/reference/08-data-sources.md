# Data sources

Where every number comes from, with the exact payload shapes observed on 2026-12-09.
The verification-log ids (`VL-nnn`) point to `docs/verification-log.md`.

| Source | Gives | Latency | Depth | Used for |
|---|---|---|---|---|
| AODP NATS (`*.deduped`) | Every order and history page that a Data Client user opens, as it happens | Seconds | One order per message | Primary live order book (decision D3) |
| AODP REST | The aggregated state of the AODP database | Minutes | `orderbook`: per price level. `prices`: top only | Bootstrap, gaps, fallback, gold, daily bonus |
| ao-bin-dumps | Recipes, item values, weights, modifiers, constants, names | Per game patch | — | Everything that is not a price (decision D5) |
| Albion Data Client | Uploads what the owner opens in-game | — | — | Fills gaps the owner cares about |

Coverage is whatever Data Client users happen to open. In a 15-minute capture, Europe produced orders for 248 items in 6 markets, and **no server produced a single Black Market buy order**. Gaps are normal. Surface them and never hide them.

## AODP REST

Hosts:
- `https://europe.albion-online-data.com` (Europe)
- `https://west.albion-online-data.com` (Americas)
- `https://east.albion-online-data.com` (Asia)

Each host serves its own server's data. Interactive docs are at `/api-docs`; the Swagger JSON is at `/api/v2/swagger_doc`.

### Rules of use (Swagger text, checked 2026-12-09; VL-806 and VL-807)

- **Rate limits: 100 requests per minute and 300 per 5 minutes, per IP.** HANDOFF.md §5.1 said 180 per minute; that figure is wrong.
- **Always request compression.** A request without `Accept-Encoding: gzip|deflate|br|zstd` is limited to 1 request per 5 minutes.
- **On HTTP 429, stop until the `RateLimit-Reset` time.** The response carries `RateLimit-Limit`, `RateLimit-Remaining` and `RateLimit-Reset` (epoch seconds). Clients that keep hitting the server after a 429 are banned, for longer on each repeat. Successful responses carry no RateLimit headers.
- **Keep every URL at or below 4,096 characters,** and pack many items and locations into each call.
- **Item ids** are comma-separated in the path and case-insensitive (`t4_bag,t5_bag`). Enchanted ids keep the `@n` suffix (URL-encoded as `%40`).
- **`locations=`** takes city names (`Fort Sterling`, `fortsterling`) or ids. A city's portal markets are merged into it.
- **All dates are UTC without a `Z`.** Treat `0` prices and `0001-01-01T00:00:00` dates as "no data". In the sample, 151 of 240 price rows were empty.

### Endpoints

| Endpoint | Shape (one element) | Notes |
|---|---|---|
| `GET /api/v2/stats/prices/{ids}.json?locations=&qualities=` | `{item_id, city, quality, sell_price_min, sell_price_min_date, sell_price_max, sell_price_max_date, buy_price_min, buy_price_min_date, buy_price_max, buy_price_max_date}` | Top of book only; each date is the 5-minute bin in which the price was last seen |
| `GET /api/v2/stats/orderbook/{ids}.json?locations=&qualities=` | `{item_id, city, quality, sell:[{price, amount, updated_at}], buy:[…]}` | **Depth per price level.** Sell orders cheapest first, buy orders richest first. Not in HANDOFF.md (VL-803) |
| `GET /api/v2/stats/history/{ids}.json?date=&end_date=&locations=&qualities=&time-scale=1\|6\|24` | `{location, item_id, quality, data:[{item_count, avg_price, timestamp}]}` | **Sell side only.** Default range: 30 days |
| `GET /api/v2/stats/charts/{ids}.json?…same…` | `{location, item_id, quality, data:{timestamps[], prices_avg[], item_count[]}}` | The same data as `history`, column-wise |
| `GET /api/v2/stats/gold.json?count=N` or `?date=&end_date=` | `[{price, timestamp}]` | Silver per gold, hourly, most recent first |
| `GET /api/v2/stats/festivities` | `{Events:[{Kind, Category, UniqueName, StartTime, EndTime}], Server, ConfirmedAt, ExpiresAt}` | Today's events. `Kind 2` + `Category "GENERAL"` events are the **daily production bonus** (see 04-production.md); times are .NET ticks |

Real examples from `server/tests/fixtures/rest/europe/` (fetched 2026-12-09 15:05 UTC):

```json
{"item_id":"T4_ARMOR_CLOTH_SET3@2","city":"Black Market","quality":1,
 "sell_price_min":24793,"sell_price_min_date":"2026-12-09T00:15:00",
 "sell_price_max":24793,"sell_price_max_date":"2026-12-09T00:15:00",
 "buy_price_min":15168,"buy_price_min_date":"2026-12-09T10:25:00",
 "buy_price_max":24648,"buy_price_max_date":"2026-12-09T10:25:00"}
```

```json
{"item_id":"T4_ARMOR_CLOTH_SET3@2","city":"Black Market","quality":1,
 "sell":[{"price":24793,"amount":11,"updated_at":"2026-12-09T00:17:15"}],
 "buy":[{"price":24648,"amount":4,"updated_at":"2026-12-09T10:26:55"},
        {"price":22120,"amount":2,"updated_at":"2026-12-09T09:06:45"},
        {"price":15168,"amount":1,"updated_at":"2026-12-09T10:29:23"},
        {"price":5688,"amount":1,"updated_at":"2026-12-09T00:17:16"},
        {"price":632,"amount":2,"updated_at":"2026-12-08T20:30:18"}]}
```

```json
{"Events":[{"Kind":2,"Category":"GENERAL","UniqueName":"COMMON_CLOTH_ARMOR","StartTime":639324072000000000,"EndTime":639324936000000000},
           {"Kind":2,"Category":"GENERAL","UniqueName":"COMMON_POTION","StartTime":639324072000000000,"EndTime":639324936000000000}],
 "Server":"europe","ConfirmedAt":"2026-12-09T15:05:12Z","ExpiresAt":"2026-12-10T10:00:00Z"}
```

The festivities example is trimmed to its two `Kind 2` events.

The Black Market rows show that the BM has both sides: `buy` holds the BM's own buy orders, and `sell` holds player sell orders listed at the Black Market (see 03-black-market.md).

## AODP NATS

- Connection: `nats://nats.albion-online-data.com:<port>`, user `public`, password `thenewalbiondata` (published by AODP). The ports are Americas 4222, Asia 24222 and Europe 34222. All three were connected and recorded on 2026-12-09.
- Use the `*.deduped` topics. The `*.ingest` variants carry duplicates.
- **An upload is one in-game page (at most 50 orders), never a full snapshot** (VL-816). An order that disappears from the stream was not necessarily taken, so page reconciliation is impossible. Track orders by `Id` with `last_seen`, and drop them at `Expires` or when they are stale.

### `marketorders.deduped`: one order per message

```json
{"Id":8724009777,"ItemTypeId":"T6_2H_WARBOW@1","ItemGroupTypeId":"T6_2H_WARBOW","LocationId":3003,
 "QualityLevel":2,"EnchantmentLevel":1,"UnitPriceSilver":97999,"Amount":1,"AuctionType":"offer",
 "Expires":"2027-01-08T14:22:58.430319"}
```

| Field | Type | Meaning (verified on 9,885 messages from three servers; VL-811) |
|---|---|---|
| `Id` | number | Order id. It is stable: the same id re-arrives with a smaller `Amount` as the order fills, and it never changed location |
| `ItemTypeId` | string | Full item id including `@n`, e.g. `T6_2H_WARBOW@1` or `T4_HIDE_LEVEL1@1` |
| `ItemGroupTypeId` | string | The id without `@n` |
| `LocationId` | **number** | AODP location (see 02-markets-and-fees.md). `7`, not `"0007"` |
| `QualityLevel` | number | 1 Normal … 5 Masterpiece |
| `EnchantmentLevel` | number | 0–4; always equal to the `@n` suffix |
| `UnitPriceSilver` | number | **Whole silver per unit**: the deduped stream has already divided the game's ×10,000 value. All 269 captured orders for the sampled items appeared at exactly this price in the REST order book |
| `Amount` | number | Units still on the order. **There is no "initial amount" field** in the deduped stream (HANDOFF.md §5.2 assumed one) |
| `AuctionType` | string | `offer` = sell order; `request` = buy order |
| `Expires` | string | ISO time without a zone (UTC). Up to 60 days ahead was observed, although `gamedata.xml` offers at most 30 days; treat it as an upper bound only |

### `markethistories.deduped`: one message per history page a player opens

```json
{"AlbionId":1063,"LocationId":2004,"QualityLevel":1,"Timescale":0,
 "MarketHistories":[{"ItemAmount":5,"SilverAmount":21260,"Timestamp":639324180000000000},
                    {"ItemAmount":27,"SilverAmount":114804,"Timestamp":639324000000000000}, …],
 "AlbionIdString":"T7_FIBER_LEVEL1@1"}
```

The example is trimmed to its first two of 25 buckets: T7.1 fiber in Bridgewatch, 5 sold for 21,260 silver in the 13:00 UTC hour and 27 for 114,804 at 08:00. Buckets come newest first, and hours without sales have no bucket.

- **`AlbionId`** is the item's index in the dump's `formatted/items.txt`; `AlbionIdString` is the same item by name (added by the deduped stream). All 1,312 checked messages agreed (VL-814). Use `AlbionIdString`, and keep `AlbionId` only to detect an index drift after a patch.
- **`Timescale`:** `0` = hourly buckets (the in-game 24 h view); `1` and `2` = 6-hour buckets (the in-game 7-day and 4-week views).
- **`SilverAmount`** is the bucket's total silver in whole silver; the average price is `SilverAmount / ItemAmount`. A day summed from NATS buckets reproduced the REST daily `avg_price` exactly (49,991). On other days one sale fell on the other side of the day boundary; check the bucket alignment in Phase 2.
- **`Timestamp`** is in .NET ticks: `epochSeconds = (ticks − 621355968000000000) / 10_000_000`. Every observed value decodes to a whole UTC hour (VL-815).

### `goldprices.deduped`: one message per gold-market chart a player opens

```json
{"Prices":[99569164,99537330,99544838, …],"Timestamps":[639324252000000000,639324216000000000,639324180000000000, …]}
```

- **Raw values, unlike the other deduped topics:** `Prices` are silver per gold × 10,000, and `Timestamps` are .NET ticks of whole UTC hours, newest first. The two arrays have the same length: 25, 169 or 673 points, for the in-game 24-hour, 7-day and 4-week views.
- **REST `gold.json` is the same data, divided by 10,000 and truncated.** For example, NATS Europe 14:00 = 102,016,028 → REST 10,201. Every compared hour matched on all three servers (VL-819).
- **Uploads are rare:** 6 messages in a 60-minute recording of all three servers (Europe 4, Americas 1, Asia 1), and none in the 15-minute run. Use REST `gold.json` (hourly) as the gold source, and take NATS gold messages as a bonus when they arrive.

## Game data dumps (ao-bin-dumps)

- Repository: `https://github.com/ao-data/ao-bin-dumps`. It is pinned by commit; `scripts/fetch-dumps.ps1` downloads into `<data dir>/dumps/<sha>/` with a `manifest.json`.
- Current pin: `d277a5cf8a76535f1dccadbf35b36350ae2665aa`, committed 2026-11-26. It matches Dragonfire Patch 5 (client 1.32.050).

| File | What we take from it |
|---|---|
| `items.xml` | Per item: `tier`, `enchantmentlevel`, `weight`, `itemvalue` (simple items only), `fasttravelfactor`, `shopcategory` / `shopsubcategory1`, `craftingcategory`. Per recipe: `craftingrequirements` with `silver`, `craftingfocus` and `amountcrafted`, plus `craftresource` entries with `count`, `maxreturnamount` and `enchantmentlevel`. Also upgrade requirements, journal capacities and fame values |
| `formatted/items.txt` | `index: UNIQUE_NAME : English name`, the index used by NATS `AlbionId` |
| `formatted/world.json` | `Index` → `UniqueName` for zones and markets |
| `craftingmodifiers.xml` | Production bonuses by location (generated into 07-city-bonuses.md) |
| `gamedata.xml` | Market fees, focus, quality and reroll constants (generated into 09-game-constants.md) |
| `festivities.xml` | The daily production bonus events (`craftbonusevent`) |
| `characters.xml` | Focus cap and regeneration |
| `hideouts.xml` | Hideout power-level crafting bonuses |
| `localization.xml` | English names, read with `-IncludeLocalization` |
| `loot.xml` | Which items mobs can drop, used for BM eligibility (Phase 1) |
| `buildings.xml` | Crafting and refining stations |

## Albion Data Client

The Data Client uploads the orders of every market page the player opens. Running it while playing is the only way to get fresh data for exactly the items the owner cares about. This matters most for the Black Market, whose buy orders appear only when someone opens the BM. When the data is stale, the plugin names the market and items to open, then calls `refresh`.

## Fixtures

`server/tests/fixtures/` holds short excerpts of the 2026-12-09 recordings, with a README describing them. The full recordings stay in the local data directory.
