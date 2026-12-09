# Albion Trader — Build Handoff for Claude Code

**Version:** 1.0 · 2026-12-09
**Owner:** Shahin (senior .NET engineer, fintech background)
**Prepared by:** a research session with Claude on claude.ai
**Status:** Scope and the key decisions are approved by the owner. Facts tagged **[VERIFY]** still need confirmation.

---

## 0. Start here

You are building **Albion Trader**: a Claude Code plugin that finds, ranks and explains money-making opportunities in *Albion Online* from live market data. Its center of gravity is the **Black Market (BM)**: crafting for it, upgrading and rerolling items for it, and flipping into it.

Working agreement:

1. Read this entire file before acting.
2. Work in phases (§13). At the end of each phase, give the owner a short report (what was built, test results, open issues) and **wait for approval** before starting the next phase.
3. **[VERIFY]** marks a fact that comes from a single, old or indirect source, or that could not be confirmed. Resolve each one in Phase 0 and log the outcome in `docs/verification-log.md` (fact, source, method, result, date).
4. **[ASK USER]** marks something only the owner can answer or check in-game. Collect these into **one** message (§14); don't drip-feed questions.
5. Code, comments, docs and identifiers are in English. If the owner writes in Persian, answer in Persian.
6. Write production-quality C#: nullable enabled, warnings as errors, small focused types, tests first for every formula.
7. Push back when something here is wrong or a better design exists: explain why, propose the change, and wait for the owner's OK before deviating from an approved decision (§2).

**Kickoff task: Phase 0 only.**

---

## 1. Goal and scope

**The question the product answers:** *Given my server, premium status, specs, focus, capital and risk tolerance — what should I buy, transform, move and sell right now, how much will I make, and how fresh is that data?*

**Core principle:** deterministic C# computes every number; Claude explains and ranks. Claude must never invent a price or a game constant — it only uses tool output.

### v1 (approved)
- **S1** Craft → BM, with full expected value (EV)
- **S2** Upgrade / quality-reroll flips → BM
- **S3** Refining in bonus cities with focus
- **S4** Instant flips: city sell order → BM buy order
- **S5** Buy-order sourcing: city buy order → BM
- A generic **transform-path engine** that S1–S5 are built on (§7)

### v2 (don't build now, but don't design it out)
Food/potions for city markets · city and faction capes · mounts from grown animals · journal trading · in-city order-book market making · resource transmutation and Artifact Foundry conversions · patch/event speculation alerts · Smuggler's Network (black-zone market network: 1.5% setup fee, +4% per zone of distance, capped at 40%) · killboard-based demand signals.

### Non-goals and hard rules
- **Advisory only.** Never automate game input, read game memory, capture/modify/inject packets, or touch the game client. Market data comes from the community Albion Data Client, which only observes. Sandbox Interactive's stance, as quoted from one of its technical leads: looking at and analyzing data is fine; modifying or interfering with their services is not.
- **Public data only.** No scraping of third-party websites. No accounts, no hosting, no telemetry.
- **Local only.** The MCP server is a local stdio process. It works in Claude Code (and Cowork on desktop), not on claude.ai web — that's fine.

---

## 2. Decisions

| ID | Decision | Status |
|---|---|---|
| D1 | v1 = S1–S5 + path engine; everything else is v2 | **Approved** |
| D2 | MCP server in C#/.NET on the current LTS (`net10.0` — [VERIFY] still current), using the official MCP C# SDK | **Approved** |
| D3 | NATS real-time ingestion in v1 (order depth + freshness); REST for bootstrap and fallback | **Approved** |
| D4 | SQLite (WAL) via Microsoft.Data.Sqlite + Dapper + plain SQL migrations; no EF Core | Proposed |
| D5 | Game data (recipes, item values, weights, upgrade costs, city modifiers) is imported from the game dumps, never hard-coded. Constants not present in the dumps live in one `GameConstants` class, each with a source URL and verification status | Proposed |
| D6 | An optional always-on Collector process shares the database with the MCP server (§6.2) | Proposed |
| D7 | Observed prices as `long` silver; computed values and rates as `decimal`; never `double` for money | Proposed |
| D8 | Tests: xUnit + Shouldly (avoid FluentAssertions v8+ because of its licence change) | Proposed |

"Proposed" decisions are defaults: change them if you have a concrete reason, and record the change as an ADR in `docs/adr/`.

---

## 3. Claude Code plugin mechanics

Checked against the Claude Code docs (plugins → components, MCP, authentication) on 2026-12-09:

- A local stdio MCP server needs **no API key**. Claude Code launches it as a child process. Declare it in `.mcp.json` at the plugin root:

  ```json
  {
    "mcpServers": {
      "albion": {
        "command": "dotnet",
        "args": ["${CLAUDE_PLUGIN_ROOT}/server/publish/Albion.Trader.Mcp.dll"]
      }
    }
  }
  ```

- The server appears in `/mcp` as `plugin:albion-trader:albion`. Its tools are named `mcp__plugin_albion-trader_albion__<tool>` — use that form in permission rules and hook matchers.
- **stdout is the MCP protocol channel. All logging goes to stderr.** Any stray stdout write breaks the connection.
- Ship and run a **published** build (`dotnet publish`), not `dotnet run` — startup time matters.
- Keep tool calls fast (seconds). Calls that run past ~2 minutes get moved to a background task. Scans should read precomputed state from SQLite.
- Keep tool results compact (top-N, short fields).
- Skills are the current form of slash commands: `skills/<name>/SKILL.md` becomes `/albion-trader:<name>`. A skill can carry supporting files in its own directory. A `CLAUDE.md` at the plugin root is **not** loaded — put model instructions in skills.
- `.claude-plugin/plugin.json` holds the manifest (only `name` is required).
- `${CLAUDE_PLUGIN_ROOT}` is the install directory and changes per version — don't write state there. `${CLAUDE_PLUGIN_DATA}` exists for persistent data, but we use our own data directory (§6.2) because the Collector runs outside Claude Code.
- Local dev loop: load the plugin from the working directory ([VERIFY] the flag, e.g. `claude --plugin-dir .`), run `/reload-plugins` after changes, and `claude plugin validate .` before committing.
- Claude Code itself authenticates with the owner's claude.ai subscription. Nothing in the plugin needs Anthropic credentials.

---

## 4. Game knowledge (seed for the knowledge base)

Status legend: **V** = verified by 2+ independent sources or official data · **S** = single source · **U** = unverified/assumed · **derived** = follows from other facts. Phase 0 upgrades every S/U to V, or documents why it can't and what the fallback is.

### 4.1 Items and identifiers

| Fact | Status |
|---|---|
| Item IDs look like `T5_MAIN_SWORD`; enchantment is a suffix `@1`…`@4`; quality is a separate field: 1 Normal, 2 Good, 3 Outstanding, 4 Excellent, 5 Masterpiece | V |
| Enchanted resources use their own ID pattern (e.g. `T4_PLANKS_LEVEL1@1`). **Build every ID from the dumps; never hand-construct one.** | U [VERIFY] |
| Tiers T1–T8; enchantment .0–.4 | V |
| Per item we need: category/subcategory, tier, enchant, weight, item value, recipe variants incl. artifacts, upgrade requirements, localized names, crafting station, BM eligibility | — |
| Item value: read from the dump if present; otherwise derive it and validate against ≥ 5 values seen in-game or in a community calculator | U [VERIFY] |

### 4.2 Markets and fees

| Fact | Status |
|---|---|
| Every city has its own local market | V |
| AODP location IDs: Black Market 3003, Caerleon 3005, Bridgewatch 2004, Fort Sterling 4002, Lymhurst 1002, Martlock 3008, Thetford 7, Brecilien 5003 | V |
| Setup fee: 2.5% of order value, paid up front when placing a buy or a sell order | V |
| Sales tax: 4% with premium, 8% without, paid by the seller | V |
| An instant sell (filling a buy order — including every BM sale) pays sales tax but no setup fee; an instant buy pays neither | derived (confirm in-game) |
| Round trip inside one city (buy order, then sell order) ≈ 2.5% + 2.5% + 4% ≈ 9% with premium | derived |
| **BM buy orders accept the requested quality or better; city buy orders accept the exact quality only** | S [VERIFY in-game] |

### 4.3 Black Market

| Fact | Status |
|---|---|
| One BM per server, inside Caerleon. It only buys; players can't buy from it | V |
| It turns player-crafted equipment into mob loot and chest rewards. Its buy orders are generated by PvE activity; prices rise while it's undersupplied; with no buy order an item can't be sold there | V |
| It buys equipment: weapons, off-hands, armor, bags, capes, gathering tools. Items that can't drop as loot can't be sold there | S [VERIFY per item: derive eligibility from observed BM orders + dump flags] |
| Expensive high-enchant items can take weeks to sell; low tier/enchant orders get taken quickly | S |
| Community practice: treat city sell orders as stale after 180 min and BM buy orders after 45 min (they were likely taken in-game). Use as configurable defaults | S |
| Community flipper default minimum profit: 15,000 silver (premium) | S |

### 4.4 Production: crafting and refining

| Fact | Status |
|---|---|
| Resource Return Rate: `RRR = B / (1 + B)`, where B is the total production bonus | V |
| Royal-city base B = 0.18; city category bonus: crafting +0.15, refining +0.40; focus +0.59 | V (these values reproduce the reference RRRs below) |
| Daily bonus: +0.10 (silver day) or +0.20 (gold day) on the categories the in-game Activities menu highlights that day | V (exists) / S (values) |
| Reference RRRs — use as test oracles: royal city 15.3%; crafting-bonus city 24.8%; refining-bonus city 36.7%; royal + focus 43.5%; crafting bonus + focus 47.9%; refining bonus + focus 53.9% | V |
| Base B for Caerleon, Brecilien, hideouts, islands | U [VERIFY] |
| Which inputs are returnable (artifacts are not; look for per-resource attributes in the dumps); whether the lower-tier refined input of a refine is returned | U [VERIFY] |
| Expected consumption per craft = Σ count × (1 − RRR) over returnable inputs + full count of non-returnable inputs | derived |
| Focus: premium regenerates 10,000 per day | S [VERIFY cap and non-premium behaviour] |
| Focus per craft = baseFocus × 0.5^(FCE / 10000); baseFocus from the dump; FCE (focus cost efficiency) from the player's specs | S [VERIFY against the in-game craft window] |
| Station fee: nutrition = itemValue × 0.1125; fee = nutrition × stationRate / 100, where stationRate is the station's "silver per 100 nutrition" | S (formula) / U (unit) [VERIFY] |
| Journals fill from the crafting fame of items of the journal's tier made at the matching station; full journals are tradable. Credit per craft = fame / capacity × (fullPrice − emptyPrice) | S [VERIFY where fame per craft comes from] |
| Crafted quality distribution depends on specs and focus; no authoritative base table was found | U → configurable prior per category, calibrated from the ledger (§10) [ASK USER] |
| Spec values change with patches (e.g. Dragonfire cut Leather Armor focus cost efficiency per level from 15 to 12.5) — specs are data, not constants | V |

**City bonuses — seed only.** [VERIFY] against the dump's `craftingmodifiers` mapped through `world`, plus an in-game screenshot [ASK USER]. Third-party sites disagree; one popular database shows these same bonus sets under rotated city names, so never trust a single site.

| City | Refining (+0.40) | Crafting (+0.15) |
|---|---|---|
| Fort Sterling | Wood → Planks | Hammer, Spear, Holy Staff, Plate Helmet, Cloth Armor |
| Lymhurst | Fiber → Cloth | Sword, Bow, Arcane Staff, Leather Helmet, Leather Shoes |
| Bridgewatch | Rock → Stone Blocks | Crossbow, Dagger, Cursed Staff, Plate Armor, Cloth Shoes |
| Martlock | Hide → Leather | Axe, Quarterstaff, Frost Staff, Plate Shoes, Off-hands |
| Thetford | Ore → Metal Bars | Mace, Nature Staff, Fire Staff, Leather Armor, Cloth Helmet |
| Caerleon | — | Gathering gear, Tools, Food, Potions |
| Brecilien | [VERIFY] | [VERIFY] |

Missing from the seed — take from the dumps: War Gloves, Shapeshifter Staffs, Crystal weapons, Dragonfire gear, bags, capes.

### 4.5 Enchantment upgrades and quality rerolls

| Fact | Status |
|---|---|
| Upgrades: .0→.1 uses runes, .1→.2 souls, .2→.3 relics of the item's tier; the count per step comes from the dump's upgrade requirements (e.g. a T6 city cape needs 96 per step) | V (mechanism) / S (counts) |
| .4 can't be reached by upgrading | S [VERIFY] |
| Quality is kept when upgrading | S [VERIFY] |
| Silver cost of upgrading, if any | U [VERIFY] |
| A reroll costs silver = itemValue × m(currentQuality); m rises with quality. Because cost scales with item value, reroll at the lowest enchantment first, then upgrade | S |
| The m(q) table, the reroll outcome distribution, whether quality can drop, and where rerolls are done | U [VERIFY + ASK USER for in-game samples] |

### 4.6 Transport and risk

| Fact | Status |
|---|---|
| Blue/yellow zones: no full loot. Red zones: full-loot PvP. Black zones: the Outlands. Caerleon is surrounded by red zones, so any haul from another royal city to Caerleon crosses them. Caerleon market → BM involves no travel | V |
| Royal city → BM flips are more profitable but risk ganks; Brecilien is usually the most profitable and the most dangerous place to buy for flips | S |
| Travel Planner (teleport with luggage) between the five royal cities and Brecilien: per item stack `ceil(150 × unitWeight × travelFactor × qty × G) × D`; every stack is rounded up separately | S [VERIFY with one in-game quote] |
| D = 1 between ring neighbours (Thetford – Fort Sterling – Lymhurst – Bridgewatch – Martlock – Thetford); 2 for any other royal pair and for any route touching Brecilien | S |
| G = a per-server multiplier that changes over time | S [ASK USER: read it, or derive it from one quote] |
| travelFactor: gear 1; resources T1–T3 = 1; T4 .0–.4 = 2, 4, 8, 16, 32; T5 = 4, 8, 16, 32, 64; T6 = 8, 16, 32, 64, 128; T7 = 16, 32, 64, 128, 256; T8 = 32, 64, 128, 256, 256 | S |
| Crafting journals T2–T8: 58, 35, 51, 51, 68, 115, 211; gathering journals T2–T8: 58, 89, 154, 204, 410, 985, 1966; luxury goods rarity 1/2/3: 3/7/27; Avalonian Energy 16; faction hearts 256 | S |
| Can you teleport into Caerleon with luggage, and at what cost? | U [VERIFY] |

Risk model v1: `expectedLoss = pLoss(routeClass) × cargoValue`, with `pLoss` per route class set by the owner [ASK USER]. Simple, honest and adjustable.

### 4.7 Patches and update policy

- **Radiant Wilds** (2026-04-13): visual/PvP update; no change to the crafting/refining economy.
- **Dragonfire** (2026-08-31): Ancient Lands, Dragon Sanctuary raid, new gear, consumables, Firewing Drake mount; Leather Armor crafting spec nerf.
- **Dragonfire Patch 4** (2026-11-02) is the latest patch seen during research — [VERIFY] anything newer.
- Policy: on every new dump commit, re-import, diff recipes/values/modifiers, and record what changed in `skills/albion-market/reference/patch-watch.md`.

---

## 5. Data sources

### 5.1 Albion Online Data Project (AODP) — REST
- Hosts: `https://west.albion-online-data.com` (Americas), `https://east.albion-online-data.com` (Asia), `https://europe.albion-online-data.com` (Europe). Each host serves its Swagger docs at `/api-docs`.
- Endpoints:
  - `GET /api/v2/stats/prices/{ids}.json?locations=…&qualities=…` — current top of book per item/location/quality (expected fields: min/max sell and min/max buy prices with timestamps — [VERIFY] in Swagger). **No depth.**
  - `GET /api/v2/stats/history/{ids}.json?date=…&end_date=…&locations=…&qualities=…&time-scale=1|6|24` — history, sell side only.
  - `GET /api/v2/stats/charts/{ids}.json?…` — same parameters, chart format.
  - `GET /api/v2/stats/gold.json?count=N` or `?date=…&end_date=…`.
- Limits: **180 requests per minute and 300 per 5 minutes; URL ≤ 4096 characters; continuous consumers must use gzip.** Pack many ids and locations into each call.
- Treat price 0 and minimum/epoch dates as "no data".

### 5.2 AODP — NATS (primary feed in v1)
- `nats://public:thenewalbiondata@nats.albion-online-data.com:<port>` — Americas 4222, Asia 24222, Europe 34222. The credentials are public.
- Topics: `marketorders.deduped`, `markethistories.deduped`, `goldprices.deduped`. Ignore the `*.ingest` variants (they contain duplicates).
- Each market order carries: order id, item id, location, quality, enchantment, unit price, amount, initial amount, auction type (`offer` = sell order, `request` = buy order) and expiry. **[VERIFY] the exact JSON shape, whether prices are scaled (e.g. ×10,000), and whether the location is numeric or a string: capture fixtures in Phase 0 and compare against REST for the same items.**
- Market histories may reference items by a numeric index (`AlbionId`) instead of the unique name — [VERIFY]; if so, map it through the dump's item list.
- History timestamps are .NET ticks: `epochSeconds = (ticks − 621355968000000000) / 10_000_000`.
- Coverage is whatever Data Client users open in-game. Gaps are normal; surface them, never hide them.

### 5.3 Albion Data Client (on the owner's PC)
- Uploads the orders of every market the player opens. [ASK USER] to run it while playing. When data is stale, the plugin tells the owner exactly which market and which items to open, then calls `refresh`.

### 5.4 Game data dumps
- `https://github.com/ao-data/ao-bin-dumps` — data dumped from the game's bin files: `items`, `world`, `craftingmodifiers`, localization under `formatted/`, plus newer files such as `dragonarea` and `armory`. Pin by commit SHA; check for a new commit at startup and daily; import atomically.

### 5.5 Cross-check references (never scrape)
- Albion Free Market (flipper, crafting, upgrade and teleport calculators) and albionmarket.gg guides. Use them in Phases 3–4 to sanity-check our numbers by hand.

---

## 6. Architecture

### 6.1 Repository layout

```
albion-trader/                       ← git repo root = plugin root
├── .claude-plugin/
│   └── plugin.json
├── .mcp.json
├── skills/
│   ├── albion-market/               ← model-invoked knowledge skill
│   │   ├── SKILL.md
│   │   └── reference/               ← the game knowledge base (Phase 0 output)
│   │       ├── 00-overview.md
│   │       ├── 01-items-and-ids.md
│   │       ├── 02-markets-and-fees.md
│   │       ├── 03-black-market.md
│   │       ├── 04-production.md
│   │       ├── 05-upgrades-and-rerolls.md
│   │       ├── 06-transport-and-risk.md
│   │       ├── 07-city-bonuses.md   ← generated from the dumps
│   │       ├── 08-data-sources.md
│   │       └── patch-watch.md
│   ├── setup/SKILL.md               → /albion-trader:setup
│   ├── status/SKILL.md              → /albion-trader:status
│   ├── flips/SKILL.md               → /albion-trader:flips
│   ├── crafts/SKILL.md              → /albion-trader:crafts
│   ├── upgrades/SKILL.md            → /albion-trader:upgrades
│   ├── refine/SKILL.md              → /albion-trader:refine
│   ├── plan/SKILL.md                → /albion-trader:plan
│   └── explain/SKILL.md             → /albion-trader:explain
├── server/
│   ├── Albion.Trader.sln
│   ├── Directory.Build.props
│   ├── Directory.Packages.props
│   ├── src/
│   │   ├── Albion.Trader.Core/        pure domain, no IO
│   │   ├── Albion.Trader.Data/        SQLite, dumps, REST, NATS
│   │   ├── Albion.Trader.Mcp/         MCP host + tools
│   │   └── Albion.Trader.Collector/   always-on ingestion host
│   ├── tests/
│   │   ├── Albion.Trader.Core.Tests/
│   │   ├── Albion.Trader.Data.Tests/
│   │   └── fixtures/                  recorded NATS/REST payloads
│   └── publish/                       build output used by .mcp.json (git-ignored)
├── scripts/                           publish, record-fixtures, etc.
├── docs/
│   ├── architecture.md
│   ├── verification-log.md
│   └── adr/
└── HANDOFF.md
```

### 6.2 Processes and data directory
- **MCP server** — launched by Claude Code over stdio. Hosts the tools and reads SQLite. Runs ingestion in-process only when no Collector is alive.
- **Collector** — optional console app (a Windows service later if useful). Runs NATS + REST ingestion continuously so the order book is warm when a session starts. Writes a heartbeat row every 15 s; the MCP server skips in-process ingestion when the heartbeat is younger than 60 s.
- One SQLite file in WAL mode (one writer, non-blocking readers), `busy_timeout` ≥ 5 s.
- Data directory: `ALBION_TRADER_HOME` if set; otherwise `%LOCALAPPDATA%\AlbionTrader` on Windows and `${XDG_DATA_HOME:-~/.local/share}/albion-trader` elsewhere. Contents: `albion.db`, `dumps/<sha>/`, `fixtures/` (when recording), `logs/`.

### 6.3 Projects
- **Core** — domain types (ItemId, ItemState, Location, Order, Recipe, Profile…), formulas (fees, RRR, focus, station fee, journal credit, quality matching, reroll EV, upgrade cost, teleport cost, risk), the path engine (§7), strategies (§8) and ranking. No IO, no dependency on a DI container; pure and fully unit-tested.
- **Data** — migrations, Dapper repositories, dump importer, AODP REST client, NATS ingestor, fixture recorder/replayer.
- **Mcp** — Generic Host, DI, tool classes, DTOs, profile management.
- **Collector** — Generic Host running the Data ingestion services.
- Conventions: central package management, nullable enabled, `TreatWarningsAsErrors`, .NET analyzers, source-generated `System.Text.Json`, `TimeProvider` for testable time, cancellation tokens everywhere.

### 6.4 MCP host sketch ([VERIFY] against the current csharp-sdk README)

```csharp
var builder = Host.CreateApplicationBuilder(args);

// stdout is reserved for MCP messages; everything else goes to stderr.
builder.Logging.AddConsole(o => o.LogToStandardErrorThreshold = LogLevel.Trace);

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();

[McpServerToolType]
public sealed class StatusTools(IStatusService status)
{
    [McpServerTool(Name = "status"), Description("Data freshness and ingestion health.")]
    public Task<StatusDto> Status(CancellationToken ct) => status.GetAsync(ct);
}
```

Add an integration test that starts the published server and completes an MCP handshake — it catches stdout pollution early.

### 6.5 Storage (initial schema; evolve through migrations)

| Table | Purpose / key columns |
|---|---|
| `dump_meta` | sha, imported_at, source files |
| `items` | item_id (unique name), base_id, tier, enchant, category, subcategory, weight, item_value, station, bm_eligible, names (json) |
| `recipes`, `recipe_inputs` | per item and enchant: silver, base_focus; inputs (resource id, count, returnable), artifacts |
| `upgrade_reqs` | item_id, from_enchant, material_id, count, silver |
| `city_modifiers` | location_id, category key, bonus type (craft/refine), value, dump sha |
| `locations` | id, name, kind (royal, caerleon, black_market, brecilien, portal, den) |
| `orders` | server + order_id (PK), item_id, location_id, quality, enchant, price, amount, initial_amount, side, expires_at, first_seen, last_seen |
| `price_snapshots` | REST top-of-book rows with their timestamps |
| `history` | item_id, location_id, quality, bucket_start, scale, item_count, avg_price |
| `gold` | timestamp, price |
| `profile` | key → JSON (§10) |
| `ledger` | trades and craft outcomes (§10) |
| `collector_heartbeat` | process id, host, last_beat |

Indexes on `(server, item_id, location_id, side, quality)` and `(last_seen)`. Prune expired/stale orders and old history on a schedule.

### 6.6 Ingestion
- **Dumps:** at startup and daily, check the latest ao-bin-dumps commit; download the needed files into `dumps/<sha>/`; parse; load staging tables; validate counts; swap in one transaction; record the sha. Regenerate `skills/albion-market/reference/07-city-bonuses.md` from the imported modifiers.
- **NATS:** one subscription per topic for the configured server; deserialize with source-generated System.Text.Json; push into a bounded `Channel<T>`; a single writer upserts in batches (every 1 s or 500 rows) inside one transaction. Track `first_seen`/`last_seen`; drop rows past `expires_at`. [VERIFY] whether one upload for an item/location page is a full snapshot — if it is, add page reconciliation (orders missing from a newer full page were taken or cancelled).
- **REST:** bootstrap at startup (BM + the configured buy cities, for BM-eligible items), then on demand for candidates whose NATS data is missing or stale. Acquire **both** limiters (180 per 1 min, 300 per 5 min) for every request; a URL packer keeps every URL ≤ 4096 characters; `SocketsHttpHandler` with automatic decompression; standard resilience handler honouring `Retry-After` on 429; descriptive `User-Agent` (`albion-trader/<version> (personal use)`).
- **Fixtures:** `--record <dir>` stores raw NATS/REST payloads; `--replay <dir>` feeds them back for deterministic engine runs and tests.

---

## 7. Path engine

Every strategy is a path through an item-state graph.

- **State** `s = (itemId, enchant, quality, location)`, plus plain silver.
- **Actions** (edges): `BuyInstant`, `BuyOrder`, `SellInstant`, `SellOrder`, `Craft`, `Refine`, `Upgrade`, `Reroll`, `Transport(Teleport | Haul)`. v2 adds `Transmute`, `FoundryConvert`, `Salvage`.
- Each action evaluates to an `Outcome`: expected silver delta (`decimal`), quantity limits, time, capital locked and for how long, expected loss (risk), confidence, and the `PriceRef`s it used (source, observed-at, age).

### 7.1 Core algorithm: minimum acquisition cost + best exit

`Acquire(s)` — the cheapest expected way to hold one unit of `s` — is the minimum over:
1. `BuyInstant` at `s.location`: the fresh lowest ask (depth-aware for qty > 1).
2. `BuyOrder` at `s.location`: (best bid + 1) × 1.025 plus a fill-time penalty (S5 mode only).
3. `Transport` from another location `l`: `Acquire(s at l) + transportCost + expectedLoss` (at most one hop).
4. `Upgrade` from enchant − 1: `Acquire(s with enchant − 1) + materials(enchant − 1 → enchant)`.
5. `Reroll` from a lower quality `q′`: `Acquire(s with quality q′) + E[reroll cost to reach ≥ s.quality]`, computed at the lowest enchantment on the path.
6. `Craft` yields a quality *distribution*, so S1 evaluates it as an expectation rather than through `Acquire` of a fixed quality.

`Exit(s)` — the best of: `SellInstant` into BM bids whose requested quality ≤ `s.quality`; `SellInstant` into city bids for exactly `s.quality`; `SellOrder` in a city (expected price and fill time; ranked lower in v1).

`Opportunity = Exit − Acquire`, carrying the arg-min/arg-max path for explanation.

### 7.2 Rules
- Memoize `Acquire`; evaluate states in order of (enchant ascending, quality ascending); at most one transport hop; at most 6 actions per path.
- **Depth-aware quantities:** walk both books; report units, the marginal profit of the last unit, and the total.
- **Focus shadow price λ** (silver per focus point): focus is scarce, so focused actions are charged `λ × focusUsed`. The planner sets λ to the marginal silver/focus of the best uses that fit today's focus budget (rank with λ = 0, take λ from the last use that still fits the budget, re-rank). The owner can override λ.
- **Confidence:** per price, 1.0 when age ≤ window / 3, 0.6 up to the window, excluded beyond it unless the owner explicitly asks for stale data. Opportunity confidence = the minimum over its prices, × 0.8 when depth is unknown (REST-only data).
- **Default score:** `(units × profitPerUnit − expectedLoss) × confidence`. Also sortable by ROI, profit per hour and silver per focus.

---

## 8. Strategies (v1)

### S1 — Craft → BM (expected value)
For each BM-eligible craftable item × enchantment × craft location (its bonus city, Caerleon, the owner's home city):

```
materials     = Σ returnable inputs:     count × (1 − RRR) × Acquire(input)
              + Σ non-returnable inputs: count × Acquire(input)
              + Σ artifacts:             count × Acquire(artifact)
stationFee    = itemValue × 0.1125 × stationRate / 100
focusCharge   = λ × baseFocus × 0.5^(FCE / 10000)        (only when using focus; focus also adds 0.59 to B)
journalCredit = fame / journalCapacity × (fullJournalPrice − emptyJournalPrice)
EV revenue    = Σ_q P(q) × bestBmBid(item, enchant, requestedQuality ≤ q) × (1 − tax)   (depth-aware)
EV profit     = EV revenue − materials − stationFee − focusCharge + journalCredit − transport − expectedLoss
```

Also report `P(loss) = Σ P(q)` over qualities whose value is below cost, silver per focus, and how many units the BM can absorb at those prices.

### S2 — Upgrade / reroll flips → BM
For each fresh BM bid (item, enchantment `e_t`, requested quality `q_t`, price, amount), find the cheapest source state `(e_s ≤ e_t, q_s, location)` through `Acquire`: buy → optional reroll at `e_s` → upgrades → transport. `profit = bid × (1 − tax) − Acquire`. A source with `q_s ≥ q_t` needs no reroll.

### S3 — Refining
For each resource family × tier × enchantment and each candidate refining city:

```
cost    = rawCount × (1 − RRR) × Acquire(raw)
        + lowerTierCount × [(1 − RRR) if returnable] × Acquire(lowerTierRefined)
        + stationFee + λ × focus
revenue = best Exit for the refined material (instant into a city bid, or a sell order) × (1 − tax)
        − transport (teleport uses the resource travel factors)
```

[VERIFY] the recipes from the dumps (raw count per tier; which lower-tier input enchanted refines use). Put silver per focus front and center.

### S4 — Instant flips (city ask → BM bid)
For each fresh BM bid and each fresh city ask with quality ≥ the requested quality, in allowed buy locations: `profit per unit = bid × (1 − tax) − ask − transport − expectedLoss`; units = depth matched across both books. Group results by route class (Caerleon market = safe; royal cities and Brecilien = risky).

### S5 — Buy-order sourcing → BM
Where an instant buy isn't profitable, evaluate placing a city buy order at `bestBid + 1` for **exactly** the BM's requested quality (city orders are exact-quality; the BM accepts it): `profit = bmBid × (1 − tax) − orderPrice × 1.025 − transport − expectedLoss`. Report the estimated fill time (from history volume at that location) and BM-bid persistence (from NATS observations: the share of BM bids at ≥ that price still present after T hours). When either is unknown, say so and rank the opportunity lower.

---

## 9. MCP tools, skills and presentation

### 9.1 Tools (v1)

| Tool | Purpose |
|---|---|
| `status` | Dump sha/date, NATS connection state, last REST poll, order counts by location and side, data-age percentiles, Collector heartbeat |
| `item_search(query, limit)` | Find items by English name or id |
| `item_info(itemId)` | Recipe(s), upgrade costs, item value, weight, BM eligibility, city bonus |
| `prices(itemIds, locations?, qualities?)` | Book top + depth with ages; falls back to REST |
| `scan_flips(filters)` | S4 |
| `scan_upgrades(filters)` | S2 |
| `scan_crafts(filters)` | S1 |
| `scan_refining(filters)` | S3 |
| `scan_buy_orders(filters)` | S5 |
| `find_paths(filters)` | The engine across all v1 action types, one unified ranking |
| `explain(opportunityId)` | Step-by-step breakdown with every number, its source and its age |
| `evaluate(spec)` | What-if for an item/path/settings the owner specifies |
| `profile_get` / `profile_set` | §10 |
| `ledger_add` / `ledger_report` | §10 |
| `refresh(scope)` | Pull REST for an item set/locations; re-check the dumps |

Common filters: tiers, enchantments, categories, qualities, buy locations, risk class, minimum profit, minimum ROI, maximum capital, maximum data age, top N (default 15, max 50).

Every opportunity returns: `id`, `strategy`, `steps[]`, `units`, `profitPerUnit`, `profitTotal`, `roi`, `capital`, `risk`, `confidence`, `oldestPriceAgeMin`, `warnings[]`. Opportunity ids are stable for the life of the underlying data (hash of path + price refs), so `explain` works across turns.

Shape example — **every number below is invented**:

```json
{
  "id": "opp_7f3a2c",
  "strategy": "S2",
  "item": { "id": "T6_MAIN_SWORD", "name": "Master's Broadsword", "enchant": 2, "quality": 3 },
  "steps": [
    { "action": "BuyInstant", "where": "Caerleon", "enchant": 1, "quality": 3, "price": 182000, "ageMin": 12 },
    { "action": "Upgrade", "from": 1, "to": 2, "materials": [{ "id": "T6_SOUL", "qty": 144, "unitPrice": 610, "ageMin": 40 }] },
    { "action": "SellInstant", "where": "Black Market", "requestedQuality": 2, "price": 395000, "ageMin": 8 }
  ],
  "units": 3,
  "profitPerUnit": 41200,
  "profitTotal": 123600,
  "roi": 0.15,
  "capital": 811000,
  "risk": { "class": "safe", "expectedLoss": 0 },
  "confidence": 0.82,
  "oldestPriceAgeMin": 40,
  "warnings": ["BM bid observed 8 min ago — confirm in-game before buying"]
}
```

### 9.2 Skills
- **`albion-market`** (model-invoked whenever the owner talks about Albion trading): the compliance rule, a glossary, short explanations of fees / the BM / quality matching, which tool answers which question, the presentation rules below, and links into `reference/*.md` for depth. Keep `SKILL.md` under ~300 lines; details live in `reference/`.
- **User-invocable:** `setup` (onboarding questionnaire → `profile_set`), `status`, `flips`, `crafts`, `upgrades`, `refine`, `plan` (daily plan: spend focus by silver per focus, spend capital by score, produce an ordered checklist/route), `explain`.

### 9.3 Presentation rules (put these in the knowledge skill)
1. Use only numbers from tool output. Never estimate a price or a constant from memory.
2. Show a ranked table of at most 10 rows: #, item (name, T.e, quality), short path, units, profit/unit, total, ROI, oldest data age, confidence, risk.
3. Always state data age. Warn when data is near or past its freshness window, or when depth is unknown.
4. For crafts, show EV and P(loss). For S5, show fill-time and persistence uncertainty.
5. Tell the owner to confirm prices in-game before spending — BM orders vanish.
6. When data is stale or missing, name the exact market(s) and items to open with the Data Client running, then call `refresh`.
7. Answer in the owner's language (often Persian). Use thousands separators and k/M for silver.

---

## 10. Profile and ledger

Profile (stored in the database; edited through `setup` / `profile_set`). **All values below are placeholders, not recommendations** — get the real ones from the owner ([ASK USER]).

```yaml
server: europe              # europe | west | east
premium: true
language: fa
homeCity: Martlock
riskTolerance: safe         # safe | moderate | high
pLoss:                      # owner's estimates per route class
  royalToCaerleon: 0.03
  brecilienToCaerleon: 0.10
capital:
  perOpportunityMax: 5000000
  totalMax: 20000000
mountCapacityKg: 1000
focus:
  available: 30000
  dailyRegen: 10000
  shadowPrice: auto         # or a number (silver per focus)
specs:                      # v1: entered manually; v2: computed from spec levels
  - { category: sword, fce: 0, qualityBonus: 0 }
stationRates:               # silver per 100 nutrition, per city and station type
  Caerleon: { warrior: 0, hunter: 0, mage: 0, toolmaker: 0, refining: 0 }
dailyBonus: { date: null, categories: [], level: 0.0 }   # level 0.10 or 0.20
freshness: { cityAskMin: 180, bmBidMin: 45, cityBidMin: 60 }
thresholds: { minProfit: 15000, minRoi: 0.05 }
teleportMultiplier: null    # G, derived from an in-game quote
qualityPriors: {}           # per category: Dirichlet α over the 5 qualities, seeded then calibrated
```

Ledger:
- `ledger_add` records trades (buy, sell, upgrade, reroll: price, qty, location, time, optional opportunity id) and craft outcomes (item, enchantment, focus on/off, city, count per quality).
- `ledger_report(period)` shows realized vs predicted P&L per strategy and updates the quality priors (Dirichlet: α_q += observed count_q, per category and focus state). This is how the quality model improves without a published table.

---

## 11. Testing and quality
- **Formula unit tests with oracles:** the RRR reference values (§4.4); fee math (premium/non-premium, instant vs order); quality matching (BM ≥, city exact); teleport cost on a hand-worked multi-stack example (each stack rounded up before × D); ticks → epoch; the URL packer never exceeds 4096 characters; the limiters respect 180/min and 300/5 min.
- **Engine tests** on small synthetic markets with a known best path, including: "reroll then upgrade beats buying ready", "a higher quality fills a lower-quality BM order", "a stale price is excluded", "depth limits units".
- **Ingestion tests** from recorded fixtures. No network in unit tests; live AODP integration tests run only with an explicit flag.
- **MCP handshake test** against the published server (catches stdout pollution).
- **Performance budget:** any scan < 5 s on a warm database holding every BM-eligible item state for one server.
- **Reality checks** in Phases 3–4: hand-check the top 5 results of each scan against in-game prices or a community calculator, and log the comparison.

---

## 12. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Stale or missing data produces false opportunities | Freshness windows, confidence, depth from NATS, "open this market" prompts, the Collector |
| Wrong constants (third-party sites disagree) | Dumps first; verification log; in-game checks |
| Patches change recipes, values, specs | Dump diff on every new commit; patch-watch notes |
| NATS payload format changes | Fixtures + schema validation; log and skip bad messages; surface it in `status` |
| AODP rate limits or outages | Limiters, gzip, backoff, NATS-first design |
| stdout pollution breaks MCP | stderr-only logging; handshake test |
| Slow tool calls | Precompute in the Collector; cap result sizes |
| Over-trust by the owner | Presentation rules: data age, P(loss), "confirm in-game" |

---

## 13. Phases and acceptance criteria

Every phase ends with: tests green, docs updated, a short report to the owner, and a wait for approval.

**Phase 0 — Research and game knowledge** (no product code yet; scripts are fine)
- Create the repo skeleton (§6.1) with empty projects that build.
- Download and inspect the dumps; locate recipes, upgrade requirements, item values, weights, city modifiers and localization.
- Capture fixtures: ≥ 10 minutes of each NATS topic for the owner's server, plus REST samples for the same items.
- Resolve every [VERIFY] you can from data and sources; prepare the [ASK USER] list (§14) as one message.
- Write `skills/albion-market/reference/*.md` and `docs/verification-log.md`.
- **Done when:** every fact in §4–§5 has status V or a documented reason and plan; NATS/REST formats are documented with real examples; city bonuses are generated from the dumps and either match the seed table or the difference is explained.

**Phase 1 — Plugin and MCP skeleton**
- Manifest, `.mcp.json`, publish script, MCP host with `status`, `item_search` and `item_info` backed by the imported dumps; stderr logging.
- **Done when:** the plugin loads, `/mcp` lists the server, `claude plugin validate .` passes, and `item_info` returns correct recipes for three items checked in-game or against a calculator.

**Phase 2 — Data layer**
- Migrations, repositories, NATS ingestor, REST client with limiters, Collector host with heartbeat, pruning, fixture record/replay.
- **Done when:** after 30 minutes live on the owner's server, `status` shows BM and royal-city orders with sane ages; replaying fixtures reproduces the same database state; tests cover the URL packer, limiters, ticks conversion and parsing.

**Phase 3 — Formulas and engine**
- Every §4 formula in Core with tests; `Acquire` / `Exit`; depth-aware matching; confidence; score; the λ planner.
- **Done when:** all oracle and synthetic-market tests pass, and `evaluate` reproduces three hand-worked examples.

**Phase 4 — Strategies S1–S5 as tools**
- `scan_*`, `find_paths`, `explain`, filters, ranking.
- **Done when:** each scan returns in < 5 s on a warm database; the top 5 of each scan are hand-checked and logged; `explain` shows every number with its source and age.

**Phase 5 — Skills, onboarding, ledger**
- The knowledge skill and the user-invocable skills; the `setup` flow; ledger and report; a README for the owner.
- **Done when:** the owner can go from a fresh install to a ranked `/albion-trader:flips` result and `explain` one of them, using only the skills.

**Phase 6 — Calibration and polish**
- Quality-prior updates from the ledger; fill-time and BM-bid persistence statistics; tune the defaults with the owner.

---

## 14. [ASK USER] checklist — send as one message during Phase 0

1. Server (Europe / Americas / Asia) and premium status.
2. Current crafting and refining specs (or "none yet"), home city, mount and carry capacity.
3. Capital per opportunity and in total; risk tolerance; your loss-probability estimates for royal city → Caerleon and Brecilien → Caerleon hauls.
4. Will you run the Albion Data Client while playing? (Strongly recommended.)
5. In-game checks (screenshots are fine):
   a. A craft window in a bonus city showing the return rate with and without focus.
   b. A crafting station's usage-fee setting (to confirm "silver per 100 nutrition").
   c. One Travel Planner quote with luggage between two royal cities (to derive G), and whether Caerleon accepts luggage.
   d. Reroll: the item value and the reroll price at two different qualities; whether quality can ever drop; where rerolling is done.
   e. Upgrade: any silver cost besides the materials.
   f. Selling a higher-quality item into a lower-quality BM order: confirm it's accepted.

---

## 15. Sources (as of 2026-12-09 — re-check in Phase 0)

**Data**
- AODP API: https://www.albion-online-data.com/api-site/api.html
- AODP Europe API landing (location IDs, per-host docs): https://europe.albion-online-data.com/api
- AODP developer info (NATS hosts, topics, ticks): https://europe.albion-online-data.com/developer
- Albion Data Client: https://albion-online-data.com/client
- Game data dumps: https://github.com/ao-data/ao-bin-dumps

**Mechanics**
- BM flipping, fees, quality matching, freshness windows, routes: https://albionfreemarket.com/articles/view/albion-online-black-market-flipper-tutorial
- Quality rerolls and upgrade paths: https://albionfreemarket.com/upgrade-calculator
- Crafting calculator (quality and reroll planning, specs): https://albionfreemarket.com/crafting
- Travel Planner costs: https://albionfreemarket.com/articles/view/how-albion-online-teleport-costs-are-calculated
- Smuggler's Network: https://www.albionfreemarket.com/articles/view/albion-online-smuggler-s-dens-and-smuggler-s-network-tutorial
- RRR formula, refining cities, daily bonus, fees: https://albionmarket.gg/guides/best-refining-city-setup
- Refining RRR values: https://heaven-guardian.com/albion-online-refining-guide/
- Crafting RRR values: https://albion-8l9.pages.dev/posts/albion-online-what-is-focus
- City bonus table (seed): https://altarofgaming.com/albion-online-personal-guild-island-guide/
- Conflicting city data (cautionary example): https://www.albiondatabase.com/crafting-locations/thetford
- Black Market demand mechanics: https://www.albiondatabase.com/guides/black-market
- Nutrition formula: https://devtrackers.gg/albion/p/510446ae-usage-fee-and-crafting-changes-lands-awakened-update
- Focus cost formula: https://github.com/tleytek/Albion-Tools-Alternate
- Items that can't drop as loot vs the BM (patch fix): https://steamdb.info/patchnotes/17865088

**Patches**
- Radiant Wilds summary: https://albionmarket.gg/guides/radiant-wilds-update
- Dragonfire changelog summary: https://patched.gg/games/albion-online/changelog-dragonfire-update
- Patch list: https://www.explosion.com/game-guides/albion-online-patch-notes/
- Dragonfire Patch 4: https://jeu.video/en/article/albion-online-dragonfire-patch-4-egg-drop-rates

**Tooling**
- Claude Code plugin components: https://code.claude.com/docs/en/plugins/components.md
- Claude Code MCP: https://code.claude.com/docs/en/mcp.md
- Claude Code authentication: https://code.claude.com/docs/en/authentication.md
- MCP C# SDK: https://github.com/modelcontextprotocol/csharp-sdk
- NATS .NET client: https://github.com/nats-io/nats.net
