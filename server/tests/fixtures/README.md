# Test fixtures

Real payloads recorded on **2026-12-09**, for ingestion and parsing tests that need no network. Files here are byte-exact copies of the recordings (`.gitattributes` turns off line-ending conversion for this folder): never reformat them.

The full recordings stay in the local data directory (`<data dir>/fixtures/`). Re-create them with the commands below.

## `nats/<server>/`

Two recordings of all three AODP servers:

```
# 14:28–14:43 UTC: all deduped topics
dotnet run --project server/tools/Albion.Trader.Research -- nats-record --servers europe,west,east --minutes 15
# 14:31–15:31 UTC: gold and histories only
dotnet run --project server/tools/Albion.Trader.Research -- nats-record --servers europe,west,east --topics goldprices.deduped,markethistories.deduped --minutes 60
```

- One line per message: `{"receivedAt": "<UTC>", "subject": "<topic>", "payload": <the message, verbatim>}`. A payload that is not JSON would be stored as `"payloadBase64"` instead; none occurred.
- `recording-manifest.json` (15-minute run) and `recording-60min-manifest.json` describe the **full** recordings: message counts, byte counts, first and last message times.

| File | europe | west | east | Selection |
|---|---|---|---|---|
| `marketorders.deduped.ndjson` | 415 of 4,091 | 56 of 2,445 | 62 of 3,349 | From the 15-minute run: the first 100 (europe) or 50 messages. Every order at location 3003. On europe, every order for the six REST-sampled items below. A few order ids re-sent with a smaller `Amount` (partial fills). One enchanted resource. The order expiring furthest ahead |
| `markethistories.deduped.ndjson` | 10 of 129 | 5 of 35 | 6 of 53 | From the 15-minute run: two messages per `Timescale` (0, 1, 2). On europe, every message for the REST-sampled items |
| `goldprices.deduped.ndjson` | 4 of 4 | 1 of 1 | 1 of 1 | Every gold message of the 60-minute run (none arrived in the 15-minute run). Raw values: prices × 10,000, tick timestamps; 25, 169 and 673 points |

Useful cross-checks built into the data:
- Every europe order for a sampled item appears at the same price level in `rest/europe/orderbook.json` (VL-812).
- `T4_ARMOR_CLOTH_SET3@2`, Fort Sterling, quality 5: the history buckets of 2026-12-02 sum to 5 items and 249,955 silver. That gives an average of 49,991, as in `rest/europe/history-24h.json`.
- `AlbionId` 1063 = `T7_FIBER_LEVEL1@1` in the dump's `formatted/items.txt` (VL-814).
- Gold: every hour shared by `nats/<server>/goldprices.deduped.ndjson` and `rest/<server>/gold.json` satisfies REST = NATS / 10,000, truncated (VL-819). The REST samples were fetched before the Europe message at 15:07, so compare by timestamp.

## `rest/<server>/`

Samples fetched 2026-12-09 15:05 UTC with:

```
pwsh scripts/fetch-rest-samples.ps1
```

- Items: `T4_BAG`, `T6_2H_WARBOW@1`, `T4_ARMOR_CLOTH_SET3@2`, `T4_RUNE`, `T4_ROCK_LEVEL1@1`, `T7_FIBER_LEVEL1@1`.
- Locations: the 8 standard markets (Black Market and the 7 cities).
- `manifest.json` lists each request's URL, status, time and response headers.

| Server | Files |
|---|---|
| europe | `swagger_doc`, `prices`, `orderbook`, `history-24h`, `history-6h`, `history-1h`, `charts-24h`, `gold`, `festivities` |
| west, east | `prices`, `gold`, `festivities` |

Known quirk kept on purpose: `orderbook.json` has a "Black Market" sell order for `T4_RUNE`, which the BM cannot trade. It is a Caerleon order the Data Client tagged with the wrong zone (VL-304). Phase 2 tests use it to prove that ingestion ignores 3003 rows for items that are not BM-eligible.
