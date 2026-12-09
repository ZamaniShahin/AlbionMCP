# ADR 0001: xUnit v3 on Microsoft Testing Platform, with a per-project coverage gate

- **Status:** Accepted (Phase 0, 2026-12-09)
- **Refines:** D8 (xUnit + Shouldly, Proposed)

## Context

D8 chose xUnit and Shouldly and ruled out FluentAssertions 8 because of its licence. That still holds: FluentAssertions 8 needs a paid licence for commercial use, while Shouldly 4.3.0 is BSD-3. The owner also asked for tests with high branch coverage. Three facts about the current toolchain shaped how to do that:

1. **xUnit v3 4.x runs on Microsoft Testing Platform (MTP) v2 by default.** On the .NET 10 SDK, `dotnet test` in VSTest mode refuses MTP test apps with "Testing with VSTest target is no longer supported by Microsoft.Testing.Platform on .NET 10 SDK and later". The alternative is the `xunit.v3.mtp-off` package plus `xunit.runner.visualstudio` and `Microsoft.NET.Test.Sdk`.
2. **`coverlet.msbuild` does not work with MTP.** `coverlet.MTP` (10.1.x) does, and since 10.1.0 it enforces thresholds (exit code 14).
3. **coverlet's threshold fails an assembly with nothing to cover (0/0).** Instrumenting referenced projects would also grade a project by another project's tests. For example, Data.Tests would grade Core.

## Decision

- Tests use **xUnit v3 4.x on MTP** (`server/global.json`: `"test": { "runner": "Microsoft.Testing.Platform" }`), **Shouldly** for assertions and **coverlet.MTP** for coverage. `Directory.Build.props` adds these to every `*.Tests` project.
- **`scripts/test.ps1` is the gate.** It builds once, runs each test project with `--coverlet-include "[<its own product assembly>]*"`, reads the Cobertura report and fails when a project with code is below **95% line or 90% branch coverage**. A project with no code yet is reported as "ok (no code yet)", not as a failure.
- Code that cannot be reached is simplified away rather than excluded. One branch is accepted as unreachable: the `false` side of the CLI's `catch (OperationCanceledException) when (token.IsCancellationRequested)`. It is documented in the test file.
- Every test project has at least one real test. Core.Tests and Data.Tests hold architecture tests that read the compiled metadata, so an empty project cannot silently pass.

## Consequences

- Run tests from `server/`, or through `scripts/test.ps1`: `global.json` sets the MTP runner, and running the test exe directly shows xUnit's native options instead of MTP's.
- coverlet instruments the copies of product assemblies placed next to the tests. Any test that inspects a product assembly's metadata must read the project's own `bin` output (`BuildOutput.Of`), not the copy.
- CI (if added later) should call `pwsh scripts/test.ps1`, not `dotnet test` alone, or the coverage gate is skipped.
- The thresholds are parameters (`-LineThreshold`, `-BranchThreshold`). Raise them per project if a project consistently does better.

## Alternatives considered

- **VSTest with `xunit.v3.mtp-off` and `coverlet.msbuild`:** it works, but swims against the toolchain. xUnit's 4.x templates and the .NET 10 SDK default to MTP, and VSTest support is the opt-out path.
- **coverlet.MTP's built-in `--coverlet-threshold` per run:** rejected because of the 0/0 failure and the cross-project grading described above.
- **FluentAssertions 8:** licence (see Context).
