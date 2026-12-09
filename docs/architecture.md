# Architecture

Albion Trader is a Claude Code plugin. A local .NET 10 MCP server computes every number, and Claude explains and ranks the results. HANDOFF.md §6 holds the original design; this document records the design as built, and what Phase 0 changed in it.

**State at the end of Phase 0:** the solution builds with every project in place. Only the research tool has code; the product projects are placeholders that later phases fill in.

## Repository

```
/                                  git root = plugin root
├── .editorconfig  .gitignore  .gitattributes
├── HANDOFF.md
├── docs/
│   ├── architecture.md            this file
│   ├── verification-log.md        every game/data fact, how it was checked (VL-nnn)
│   └── adr/                       decisions that deviate from or refine HANDOFF §2
├── scripts/
│   ├── fetch-dumps.ps1            ao-bin-dumps → <data dir>/dumps/<sha>/ + manifest.json
│   ├── fetch-rest-samples.ps1     AODP REST samples, rate-limit aware → <data dir>/fixtures/rest-*/
│   └── test.ps1                   build, test, per-project coverage gate (95% lines, 90% branches)
├── skills/albion-market/reference/ the game knowledge base (00–09, patch-watch)
└── server/
    ├── Albion.Trader.slnx         XML solution (ADR 0002)
    ├── Directory.Build.props      net10.0, nullable, warnings as errors, analyzers, test defaults
    ├── Directory.Packages.props   central package versions
    ├── global.json                SDK 10.0.100+ (latest feature band); test runner = MTP
    ├── nuget.config               nuget.org only
    ├── src/
    │   ├── Albion.Trader.Core/        pure domain: formulas, engine, strategies (Phase 3)
    │   ├── Albion.Trader.Data/        SQLite, dump importer, REST, NATS (Phase 1–2)
    │   ├── Albion.Trader.Mcp/         MCP host + tools (Phase 1)
    │   └── Albion.Trader.Collector/   always-on ingestion host (Phase 2)
    ├── tools/
    │   └── Albion.Trader.Research/    Phase 0 CLI: NATS recorder, dump reports (ADR 0003)
    └── tests/
        ├── Albion.Trader.Core.Tests/      architecture guard now; formulas from Phase 3
        ├── Albion.Trader.Data.Tests/      architecture guard now; ingestion from Phase 2
        ├── Albion.Trader.Research.Tests/  158 tests, 100% lines, 99.7% branches
        └── fixtures/                      curated NATS and REST recordings (see its README)
```

The plugin files (`.claude-plugin/plugin.json`, `.mcp.json`, the user-invocable skills) are created in Phase 1, together with the MCP host they launch.

## Processes

| Process | Started by | Does |
|---|---|---|
| **MCP server** (`Albion.Trader.Mcp`) | Claude Code, over stdio, from the published build | Hosts the tools; reads SQLite; runs ingestion in-process only when no Collector heartbeat is younger than 60 s |
| **Collector** (`Albion.Trader.Collector`), optional | The owner | Runs NATS and REST ingestion continuously and writes a heartbeat every 15 s |
| **Research CLI** (`Albion.Trader.Research`) | Developer | Phase 0 and patch-watch only: records NATS fixtures and generates 07 and 09 from the dumps |

- **stdout is the MCP channel.** Nothing but the MCP transport may write to it; all logging goes to stderr. Phase 1 adds a handshake test against the published server to catch stray writes.
- **Data directory:** `ALBION_TRADER_HOME` if set; otherwise `%LOCALAPPDATA%\AlbionTrader` on Windows and `${XDG_DATA_HOME:-~/.local/share}/albion-trader` elsewhere. It holds `albion.db`, `dumps/<sha>/`, `fixtures/` and `logs/`. The research tool already resolves it the same way (`DataDirectory`).
- One SQLite file in WAL mode, `busy_timeout` ≥ 5 s, one writer.

## Project dependencies

```
Mcp ───────┐
           ├──► Data ──► Core
Collector ─┘
Research (tool) ──► NATS.Net only; no product project
```

Enforced by tests that read the compiled metadata (`ArchitectureTests`):
- **Core** references only `System.*`. It uses no IO, network, database, `Microsoft.Extensions.*`, `Console`, `Environment` or `Process`, and never reads the clock directly (`DateTime.Now`/`UtcNow`/`Today`, `DateTimeOffset.Now`/`UtcNow`). Time comes in through `TimeProvider` or as values.
- **Data** never references Mcp, Collector or Research.

## Data flow

```
ao-bin-dumps ──(daily check, pinned sha)──► importer ──► items, recipes, modifiers, constants
AODP NATS  marketorders.deduped ─┐
           markethistories.deduped ┼─► bounded Channel ─► single batch writer ─► orders, history
AODP REST  orderbook / prices ───┤   (limiters: 100/min AND 300/5 min, compression always on)
           history, gold, festivities ┘
SQLite ──► Core engine (Acquire / Exit, strategies S1–S5) ──► MCP tools ──► Claude
```

### What Phase 0 changed in the ingestion design

| HANDOFF assumed | Phase 0 found (VL id) | Design consequence |
|---|---|---|
| REST: 180 requests per minute | 100 per minute, 300 per 5 minutes, compression mandatory (VL-806, VL-807) | Two token buckets at 100/min and 300/5 min; `AutomaticDecompression = All`; on 429 stop until `RateLimit-Reset` |
| REST has no depth | `/api/v2/stats/orderbook` gives depth per price level (VL-803) | Bootstrap and refresh read the order book, not just `prices`, and NATS-only depth is no longer the only source |
| NATS orders have an initial amount | Only the remaining `Amount` (VL-813) | `orders` stores `amount` and `first_seen_amount` (the amount when first seen); no `initial_amount` column |
| An upload might be a page snapshot | One page of at most 50 orders, never a snapshot (VL-816) | No page reconciliation. Orders leave the book at `expires_at`, or when `last_seen` is older than the freshness window |
| Daily bonus entered by the owner | AODP `festivities` publishes it (VL-403, VL-818) | Poll once per day after downtime; map through `festivities.xml`; the profile value becomes an override |
| History items by name | `AlbionId` index + `AlbionIdString` name (VL-814) | Use `AlbionIdString`; compare `AlbionId` with `formatted/items.txt` to detect index drift after a patch |
| BM bids arrive steadily | None arrived in 15 minutes; REST BM bids were 4–22 h old (VL-308) | `status` reports the BM's freshness on its own line; stale BM data triggers an "open the BM with the Data Client running" prompt |
| 3003 offers are BM stock | They are player listings at the BM, plus some mislabelled Caerleon orders (VL-304) | Never `BuyInstant` at 3003; use 3003 offers only as competing asks; ignore 3003 rows for non-BM-eligible items |
| Gold from NATS | Gold uploads are rare (6 in 60 minutes across three servers) and carry raw values: ×10,000, tick timestamps (VL-819) | Gold comes from REST `gold.json` (hourly); NATS gold messages are parsed when they arrive, as extra freshness |

### Storage changes against HANDOFF §6.5

- `orders`: `initial_amount` → `first_seen_amount`.
- `price_snapshots` → `book_levels` (server, item, location, quality, side, price, amount, updated_at), filled from the REST order book.
- New `daily_bonus` table (server, valid_from, valid_to, category, value), filled from festivities.
- `items.bm_eligible` is derived from `loot.xml` and checked against observed BM bids.

## Testing

- `pwsh scripts/test.ps1` builds the solution and runs each test project with coverlet.MTP restricted to that project's own product assembly. It fails when any project with code is below **95% line or 90% branch coverage**. A project with no code yet reports "ok (no code yet)" instead of failing on 0/0. See ADR 0001.
- Formulas are written test-first against oracles: the RRR table (04), the expected reroll costs (05), the travel examples (06), and ticks to epoch.
- No network in unit tests. NATS and REST tests replay the recordings in `server/tests/fixtures/`.
