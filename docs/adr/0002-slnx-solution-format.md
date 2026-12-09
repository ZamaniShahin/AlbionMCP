# ADR 0002: Use the `.slnx` solution format

- **Status:** Accepted (Phase 0, 2026-12-09)
- **Refines:** HANDOFF.md §6.1, which shows `server/Albion.Trader.sln`

## Context

The .NET 10 SDK creates XML solution files (`.slnx`) by default. `dotnet build`, `dotnet test`, Visual Studio 2022 17.13+, Rider and VS Code's C# Dev Kit all read them. The old `.sln` format is a GUID-heavy text format that is hard to review and merge.

## Decision

The solution is `server/Albion.Trader.slnx`, with solution folders `/src/`, `/tools/`, `/tests/` and `/solution-items/`.

## Consequences

- Scripts and docs refer to `Albion.Trader.slnx`. Build commands are unchanged (`dotnet build Albion.Trader.slnx`).
- An IDE older than the versions above cannot open the solution, but it can still open the individual projects.
- Going back is cheap if ever needed. `dotnet sln migrate` only converts `.sln` → `.slnx`, so a `.sln` would be recreated with `dotnet new sln --format sln` followed by `dotnet sln add` for each project.
