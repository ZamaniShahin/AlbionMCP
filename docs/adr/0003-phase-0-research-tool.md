# ADR 0003: A separate research CLI for Phase 0, outside the product projects

- **Status:** Accepted (Phase 0, 2026-12-09)
- **Refines:** HANDOFF.md §6.1 (layout) and §13 Phase 0 ("no product code yet; scripts are fine")

## Context

Phase 0 needed real code:
- a NATS recorder that writes every message byte-exact, for ≥ 10 minutes on three servers;
- dump parsers that generate `07-city-bonuses.md` and `09-game-constants.md` and compare the result with the HANDOFF seed table.

PowerShell could not do this well: NATS needs a client library, and the reports need careful XML parsing. But §13 says Phase 0 writes no product code, and the product projects (Core, Data) have strict rules: a pure Core and reviewed ingestion.

## Decision

- Add **`server/tools/Albion.Trader.Research`**, a console tool with the commands `nats-record`, `city-bonuses` and `game-constants`.
  - It depends only on NATS.Net.
  - It references no product project, and no product project references it.
  - It follows the same conventions: nullable, warnings as errors, source-generated JSON, `TimeProvider`.
- Add **`server/tests/Albion.Trader.Research.Tests`**. The tool is held to the same coverage gate as product code (ADR 0001): 158 tests, 100% lines, 99.7% branches.
- Keep it after Phase 0: it regenerates 07 and 09 whenever a new dump lands (see patch-watch.md).

## Consequences

- When Phase 1 and 2 need the same parsing (craftingmodifiers, world index, localization, NATS envelopes), they move the proven code into `Albion.Trader.Data` with its tests, and the tool then calls Data. Until then, the duplication is deliberate.
- The tool writes only to stdout or to the file passed with `--out`, plus the data directory for recordings. It never runs inside the MCP server, so the stdout rule for MCP does not apply to it.
- Recording volume: a 15-minute recording of all three servers was about 4 MB. Full recordings stay in the local data directory; only curated excerpts are committed (`server/tests/fixtures/`).
