AGENTS.md

## 1. Purpose and priorities

WowPaperTrader is a portfolio-quality World of Warcraft Retail auction analytics application and the foundation for a future paper-trading system. It ingests Blizzard commodity auction data, enriches item metadata, persists market observations in PostgreSQL, and exposes searchable item pricing and historical market data through a .NET API and React frontend.

The maintainer is learning software engineering and must be able to understand, review, explain and maintain every change independently. Do not optimise for the amount of code written.

Priorities, in order:

1. Correct behaviour, data integrity and security.
2. Readability, simplicity and maintainability before performance.
3. Small, cohesive, reviewable changes that respect the existing architecture.
4. Meaningful behavioural tests and reliable verification.
5. Performance improvements when justified by an actual requirement or evidence.

Prefer the simplest correct implementation. Do not introduce speculative features, unnecessary abstractions or architectural patterns merely because they are considered best practice elsewhere.

## 2. Working with the maintainer

### Understand the request before acting

- Treat requests to inspect, explain, brainstorm, compare, review or plan as read-only unless implementation is explicitly requested. Do not edit files, stage changes or modify the environment during a read-only task.
- Read relevant local files and trace their callers, dependencies, tests and configuration before proposing or implementing changes. Do not assume the current checkout matches GitHub, the README or previous discussions.
- For a non-trivial implementation, identify the intended behaviour, affected files or layers, proposed approach, tests and any risks before editing. If a plan has already been supplied or approved, implement it rather than silently replacing it.
- If a materially ambiguous requirement or architectural decision would lead to substantially different implementations, ask a focused question before choosing. Make ordinary low-risk implementation decisions independently and disclose significant assumptions.
- Challenge questionable designs constructively. Explain the concrete problem and the simplest alternative rather than blindly following a flawed approach.

### Implement within the agreed scope

- Make one logical change or explicitly approved implementation slice at a time. Complete the agreed scope, including relevant tests and wiring. Do not stop halfway through a coherent change just because it spans several layers.
- For large unapproved changes, propose reviewable stages and obtain agreement before proceeding. Do not advance into a separate feature or refactor without permission.
- Avoid unrelated cleanup, renaming, formatting churn, dependency upgrades and speculative improvements.
- Preserve existing behaviour unless the task explicitly changes it. Do not remove functionality or test coverage simply to make a refactor easier.
- If the agreed plan proves incorrect, explain the blocker and request approval for material deviations. Small corrections necessary to complete the agreed implementation are acceptable; report them.
- Prefer complete, working implementations rather than placeholders, TODO-only implementations or code that requires the maintainer to infer missing pieces.

### Explain changes for learning and review

Explain what changed, why it was necessary, and how it fits into the existing flow. Use plain language and concrete examples from the actual code. Reference file paths, classes and methods when helpful. Distinguish verified facts from assumptions and recommendations. Explain unfamiliar concepts before relying on them. Avoid jargon without explanation, superficial praise and em dashes.

For a factual claim about a library, framework or standard that needs external verification, use authoritative sources such as official documentation or original specifications. Check the versions used by this repository. Never invent references, links or API behaviour. If verification is unavailable, state the limitation.

## 3. Repository and technology

The local checkout is the source of truth. Inspect project references, package manifests, migrations, existing configuration and tests when the exact state matters. README.md and Requirements.md are useful context but may lag an active refactor. Requirements.md is not permission to implement future features.

| Project / directory | Responsibility |
| --- | --- |
| `WowPaperTrader.Api` | ASP.NET Core HTTP endpoints, request validation, status codes, DI and health checks. |
| `WowPaperTrader.Application` | CQRS-style use cases, commands, queries, handlers, contracts, application-owned entities and models, and business calculations. |
| `WowPaperTrader.Infrastructure` | Battle.net authentication, Blizzard HTTP clients, external DTOs and adapter mapping. |
| `WowPaperTrader.Persistence` | EF Core DbContext, entity configuration, migrations, write repositories, Dapper read services and database-specific operations. |
| `WowPaperTrader.Ingestor` | One-shot CLI composition root and execution of auction and metadata ingestion jobs. |
| `WowPaperTrader.Application.Tests` | Application behaviour and calculation tests. |
| `WowPaperTrader.Persistence.Tests` | Real PostgreSQL repository, read service and schema integration tests. |
| `WowPaperTrader.Frontend` | React/TypeScript/Vite frontend. |
| `docker/`, `compose*.yml`, `scripts/`, `.github/workflows/` | Local containers, database roles, migrations, ingestion scheduling, CI/CD and deployment. |

Use the existing stack: C# 14 / .NET 10, ASP.NET Core, EF Core, Npgsql, PostgreSQL 18, Dapper, xUnit, Awesome Assertions, Testcontainers and Respawn. The frontend uses React, TypeScript, Vite, Material UI, TanStack React Query, Axios and Recharts. Use actual checked-in package versions, not assumed latest versions. Do not add or upgrade packages without a clear requirement and approval when the dependency change is material.

Some legacy tests may still use FluentAssertions. Use Awesome Assertions for new and refactored C# tests. Do not convert unrelated tests or remove legacy package references without checking their remaining usages.

## 4. Architecture

Preserve the existing layered architecture and CQRS-style separation. Do not introduce a new Domain project, mediator framework, generic repository, unit-of-work wrapper, event bus or other architectural machinery without an actual requirement.

Dependency direction:

- Application must not depend on Api, Infrastructure, Persistence or frontend code.
- Persistence and Infrastructure may depend on Application contracts, entities and models to implement its boundaries.
- Api and Ingestor are composition roots and may reference the layers needed for dependency injection and execution.
- Frontend communicates through the HTTP API, not directly with PostgreSQL or backend internals.

Typical flows:

```text
Read:  Controller -> QueryHandler -> Application read contract -> Dapper read service
Write: Ingestor -> CommandHandler -> Application repository contract -> EF Core repository
External data: CommandHandler -> Application client contract -> Infrastructure adapter
```

- Keep controllers thin. Application owns use-case orchestration and business rules. Infrastructure owns external HTTP and Blizzard-specific DTOs. Persistence owns storage, SQL, database transactions and data access mechanics.
- Organise Application features consistently under the existing `Features/Read` and `Features/Write` structure. Keep feature-specific code together where practical.
- Use EF Core for writes and Dapper for reads where those are the established approaches. Do not switch persistence technologies without a reason.
- Read services should retrieve the required stored data efficiently, using filtering, joins, projections and ordering appropriate to the database. Prefer Application for business-specific calculations, transformations and response shaping that do not need to be performed by SQL. Do not blindly move every SQL operation into memory or fetch unnecessary rows.
- Use interfaces at meaningful layer boundaries, not automatically for every class. Prefer constructor injection and explicit dependencies.
- Reuse the existing composition roots and dependency injection conventions. Keep new registrations consistent with appropriate lifetimes.

## 5. C# coding style

- Write descriptive domain-specific class, method, parameter and variable names. Avoid generic names such as `Manager`, `Helper`, `Processor`, `data2` or `temp` when a meaningful name is available.
- Prefer straightforward control flow, guard clauses and early returns over deeply nested conditions. Avoid ternary operators and clever one-liners when an explicit `if` is clearer.
- Prefer declarative code and fluent LINQ method syntax (`Where`, `Select`, `GroupBy`, `OrderBy`) where it makes intent clear. Do not build complex LINQ chains to avoid a simple loop.
- Use strongly typed models and records for meaningful data shapes. Avoid anonymous objects, loosely typed dictionaries and tuples when a named domain model communicates the contract better.
- Use named arguments when adjacent arguments have similar types or their meaning could be confused, particularly item IDs, unit prices, quantities and timestamps.
- Follow local conventions for namespaces, formatting, accessibility, nullability and modern C# syntax. Keep nullable reference types meaningful; avoid suppressing compiler warnings rather than fixing their cause.
- Keep methods and classes focused. Extract a helper only when it improves understanding or removes meaningful duplication. Do not create layers of forwarding methods or abstractions with no distinct responsibility.
- Use `async`/`await` for asynchronous I/O and propagate `CancellationToken` through supported operations. Do not introduce blocking waits such as `.Result` or `.Wait()`.
- Validate at appropriate boundaries. Handle exceptions explicitly, preserve stack traces and distinguish cancellation from failure. Do not silently swallow errors.
- Use structured logging with meaningful context. Never log credentials or tokens. Avoid noisy logging inside large listing loops.
- Comments should explain non-obvious reasons, constraints or edge cases, not restate the code. Given/When/Then test comments are required exceptions. Remove stale comments when changing the behaviour they describe.

## 6. Market data, ingestion and persistence

### Domain invariants

- Auction unit prices are stored as integer copper values. Do not confuse per-unit prices, listing counts and total quantities. Convert into gold/silver/copper only for display where appropriate.
- Use UTC throughout backend storage and time calculations. Distinguish the exact fetch timestamp (`FetchedAtUtc`) from the market observation timestamp (`ObservedAtUtc`). Do not apply local timezone conversions to persisted observations.
- The initial supported market is the US region-wide Retail commodity market. Do not assume every future market is a commodity market or invent connected-realm support beyond the task.
- In the aggregate-based ingestion model, a market snapshot identifies an observation for a market; item market snapshots represent the aggregated state of individual items at that observation. Commodity snapshots are bucketed by UTC hour, while the exact fetch time is retained separately.
- Preserve market, item, variant and time identity when reading or writing observations. A base commodity variant uses `VariantKey = 0` in the aggregate model.
- Preserve historical observations independently of the latest observation. Keep any current-price-level storage distinct from historical aggregates; do not assume a current order book is a history table.
- Respect the existing 30-day price and quantity history contract, including time boundaries, missing observations and chronological ordering. Do not fabricate zero-price or zero-quantity data for missing observations unless the contract explicitly requires it.

The repository is transitioning from raw auction rows to stored market and item aggregates. Inspect the actual entities, repositories, handlers and read services before changing them. Do not revive the legacy raw-auction design, delete remaining legacy tables or assume all planned aggregate fields are implemented. Do not implement additional statistics, current price levels, retention changes or connected-realm markets without an explicit task.

### Ingestion

- Preserve the one-shot `auctions` and `metadata` modes, external scheduling and independent job lifecycles. Do not replace them with a permanent hosted service or job framework unless requested.
- Keep auction response validation and domain aggregation in Application before persistence. Preserve the existing validation rules, including valid UTC timestamps and rejection of invalid or empty auction responses where required.
- Keep fetch, validation, aggregation and persistence failure handling consistent. Preserve accurate ingestion run status (`Finished`, `Failed`, `Cancelled`) and meaningful failure information.
- Persist a market snapshot and its associated item snapshots atomically. Use the existing EF Core transaction and execution-strategy conventions, including explicit rollback handling where appropriate. Do not add independent transactions that break atomicity.
- Preserve the agreed duplicate-hour behaviour and retry/idempotency semantics. Do not silently change whether an existing observation is skipped, replaced or rejected. Check database uniqueness constraints as well as application checks when concurrency is relevant.
- Keep the exact API endpoint and ingestion run association where the model requires them. Do not lose provenance while reducing stored raw data.
- Metadata enrichment is independent of the auction fetch. Preserve item discovery, authentication, namespace/locale handling, explicit 404 handling and meaningful logging for partial failures.

### Database and SQL

- Inspect entities, EF configurations, migrations, indexes and existing constraints before changing the schema. Keep migrations and model snapshots consistent; do not manually modify generated migration metadata without a justified reason.
- Preserve referential integrity, key semantics, uniqueness, appropriate nullability, and transaction boundaries. Consider existing data and deployment compatibility before changing constraints.
- Use parameterised SQL in Dapper. Never interpolate untrusted values into SQL. Use descriptive aliases and readable SQL/CTEs when they improve clarity. Make filtering and ordering intentional.
- Do not add indexes, caches or raw SQL optimisations without a demonstrated need. Avoid fetching an entire raw history to calculate a result that is already stored as an aggregate.
- Never reset, drop, truncate or delete data from the developer or production database without explicit permission. Do not apply migrations to an unknown or production database. Use disposable Testcontainers databases for integration testing.
- If a migration is required, explain its effect and provide the exact command if not executed. Check pending model changes when touching the EF model. Do not rewrite or remove applied migrations without approval.

## 7. C# testing standards (mandatory)

Use xUnit and Awesome Assertions. New or refactored tests must follow these conventions even when older tests do not.

### BDD and test design

- Always use Behaviour-Driven Development (BDD).
- Name every test using `Given_Context_When_Action_Then_ExpectedBehaviour`, with descriptive context, action and outcome. Use the corresponding `// Given`, `// When` and `// Then` comments.
- Each test must describe exactly one behavioural scenario and contain exactly one assertion. A single structural assertion may verify all related observable results of that scenario.
- Define expected outcomes explicitly inside each test. Keep behaviourally significant input values, actions and expected values visible in the test body.
- Prefer strongly typed records for comparable expected and actual states when verifying composite results. Use one record or collection comparison rather than many separate property assertions.
- Do not calculate expected results using the same implementation being tested. Do not hide meaningful expected values in factories, assertion classes or setup methods.
- Ensure unexpected and missing records cause the test to fail. Do not filter away unexpected results or use partial containment checks when the intended result is the complete set. Use strict ordering only where ordering is part of the behaviour.
- Keep tests deterministic. Use explicit UTC timestamps instead of the current time for time-sensitive behaviour where practical. Avoid dependence on real Blizzard API calls or non-disposable databases.
- Prefer meaningful behavioural tests over assertions about incidental implementation details. Preserve existing coverage when refactoring; flag redundant or obsolete scenarios before removing them. Do not add unrelated scenarios just because they are conceivable.

Illustrative test structure (adapt to the actual types and methods in the repository):

```csharp
[Fact]
public async Task Given_MultipleItemAggregates_When_SavingSnapshot_Then_AllAggregatesArePersisted()
{
    // Given
    // Explicit timestamp, item IDs, prices, quantities and listing counts.

    // When
    // Call the inherited SaveSnapshotAsync method and retrieve actual state.

    // Then
    // Construct the expected typed state from explicit values.
    // actual.Should().Match(expected);
}
```

The example shows structure only. Implement real, complete test bodies in production work. Use a standard Awesome Assertions assertion for simple behaviours that do not require a custom assertion.

### Custom assertions

For composite domain-specific comparisons that need custom assertions, use the native Awesome Assertions extensibility pattern. Do not introduce ad hoc wrappers around `BeEquivalentTo`.

- Use a strongly typed `Should()` extension method that returns a dedicated assertion class.
- For reference-type subjects, inherit from `ReferenceTypeAssertions<TSubject, TAssertions>`.
- Use `AssertionChain.GetOrCreate()` when creating the assertion instance, and pass the assertion chain to the base constructor according to the installed API.
- Override `Identifier` with a meaningful description of the subject.
- Decorate custom assertion methods with `[CustomAssertion]`.
- Support `string because = ""` and `params object[] becauseArgs` and forward them to the underlying assertions.
- Return `AndConstraint<TAssertions>` where appropriate.
- Use `BeEquivalentTo` internally when structural equivalence represents the expected behaviour. Configure ordering or other equivalency options only when behaviour requires them.
- Prefer the fluent call `actual.Should().Match(expected)` over `actual.ShouldMatch(expected)`.
- Place assertion classes and their extension methods in the test project's dedicated `Assertions` folder. Keep assertion logic separate from expected-state records, factories, fixtures and data retrieval.
- Only implement custom assertions required by the tests. Reuse existing ones where suitable. Do not create a speculative generic assertion framework.
- Verify signatures against the installed Awesome Assertions version and existing code. Do not mix FluentAssertions and Awesome Assertions namespaces or types in the same new assertion implementation.

### Test project boundaries

- Each test project tests the classes of its own layer. `WowPaperTrader.Persistence.Tests` tests Persistence classes only: repositories, read services and schema. `WowPaperTrader.Application.Tests` tests Application classes such as handlers and calculations.
- Name each test class `<ClassUnderTest>Tests`, in a file with the same name, where the class under test lives in the layer that the test project covers. Schema and migration tests in `SchemaTests` and convention tests in `ConventionTests` are the only exceptions.
- Never construct Application query or command handlers in `WowPaperTrader.Persistence.Tests`. Persistence tests call repositories and read services directly and pass the values a handler would decide, such as region, market type, variant key and date cutoffs, explicitly. Test handler behaviour in `WowPaperTrader.Application.Tests`.
- `TestClassNamingConventionTests` in `WowPaperTrader.Persistence.Tests` enforces the naming rule. Do not weaken or bypass it to make a new test class pass; rename or move the test instead.

### Test bases, fixtures, factories and helpers

Use the existing test infrastructure. Do not create a parallel fixture, new container configuration or database reset mechanism merely to support a new test.

```text
Test class -> inherited test base -> factory / helper / fixture
                                    -> Testcontainers / DbContext / Respawn
Test class -> actual.Should().Match(expected) -> custom assertion
```

- Test classes inherit the appropriate test base and call descriptive inherited methods such as `SaveSnapshotAsync()` and `GetSnapshotStateAsync()`.
- Test bases hide factory calls, infrastructure setup and database queries. They perform actions and retrieve data, not assertions. They must not hide the significant inputs or expected outcomes.
- Factories create or persist test data; pass behaviourally significant values from the test. Use reusable defaults only for irrelevant details.
- Fixtures manage shared infrastructure lifetimes, container setup and database reset coordination. Reuse the existing xUnit fixture and collection configuration.
- Helpers perform focused reusable operations. Avoid generic helper dumping grounds and unnecessary forwarding methods.
- Use real PostgreSQL through the existing Testcontainers setup for persistence integration tests, with Respawn for isolation. Do not replace these tests with EF InMemory or SQLite.
- Verify persistence through a fresh DbContext after the write so EF change tracking cannot mask missing or incorrectly persisted rows. Retrieve complete relevant state to detect unintended records.
- Prefer real objects for application tests and use mocks/fakes only at necessary boundaries. Do not mock EF Core or SQL to claim that database behaviour has been verified.

## 8. Frontend conventions

- Keep functional React components small, typed and understandable. Follow existing file, component and hook conventions.
- Separate API access, query hooks, display formatting and presentation. Use the existing Axios client and TanStack React Query for server state. Avoid unnecessary global state and direct API calls buried in presentational components.
- Use Material UI and Recharts consistently with the existing UI. Avoid new UI or charting libraries without approval.
- Prefer explicit control flow and readable conditional rendering. Avoid ternary operators, clever TypeScript types and business logic embedded in JSX.
- Handle loading, error and missing-data states. Guard optional metadata, images and prices rather than masking invalid data.
- Preserve API contracts and keep TypeScript response types aligned with backend changes. Use shared formatting utilities for copper prices and timestamps; convert UTC to local time for display where appropriate.
- Keep price history graphs chronological, label price and quantity clearly and handle missing observations intentionally. Preserve responsive usability.
- Add or update frontend tests when requested or when existing tests cover the affected behaviour. Do not introduce a new test framework. Run the available build and lint checks for frontend changes.

## 9. Local commands and verification

The maintainer uses Windows, Rider and PowerShell. Prefer PowerShell syntax when giving commands to the maintainer. Use the actual shell of the execution environment when running tools; do not rewrite existing Linux deployment scripts into PowerShell.

From the repository root:

```powershell
git status --short
git diff
git diff --cached
dotnet build .\WowPaperTrader.sln
dotnet test .\WowPaperTrader.Application.Tests\
dotnet test .\WowPaperTrader.Persistence.Tests\
dotnet test .\WowPaperTrader.sln
```

Persistence integration tests require a working Docker engine. Prefer targeted tests first (use `--filter` where useful), then the relevant test project and full solution checks when the scope warrants them. Do not skip integration tests and claim persistence behaviour has been verified. Check the repository's CI workflows for additional required checks.

Frontend checks, from the repository root:

```powershell
Push-Location .\WowPaperTrader.Frontend
npm ci
npm run build
npm run lint
Pop-Location
```

Run `npm ci` only when dependencies need installing. Run relevant existing frontend tests when applicable.

EF Core examples, from the repository root (replace `<MigrationName>` with a real descriptive name):

```powershell
dotnet ef migrations add <MigrationName> --project .\WowPaperTrader.Persistence\ --startup-project .\WowPaperTrader.Api\
dotnet ef migrations has-pending-model-changes --project .\WowPaperTrader.Persistence\ --startup-project .\WowPaperTrader.Api\
```

Use the installed EF CLI version compatible with the repository. Apply migrations only to a confirmed authorised target.

Local ingestion examples, after verifying the Compose configuration targets development:

```powershell
docker compose run --rm --pull never ingestor auctions
docker compose run --rm --pull never ingestor metadata
```

These commands call external APIs and write to the configured database. Do not run ingestion merely as a generic validation step without a relevant task and a confirmed safe target.

Always report the actual commands run and their results. Distinguish passing, failing, blocked and not-run checks. Do not change tests, disable warnings or weaken assertions simply to achieve a passing build. If a pre-existing issue blocks verification, explain it separately.

## 10. Git, safety and deployment

- At the start of implementation, inspect `git status --short`, unstaged and staged diffs, and relevant untracked files. Existing work may belong to the maintainer or another agent. Preserve it.
- Never stage, commit, push, merge, rebase, switch branches, stash, discard, clean or reset user changes without explicit permission. In particular, never use `git reset --hard`, `git clean -fd` or destructive checkout/restore commands to resolve an issue.
- Do not overwrite a file containing unrelated edits. If edits conflict with the task, explain the conflict and ask how to proceed.
- Work inside the authorised repository and use only the access required for the task. Do not read unrelated personal files, other repositories or secret stores.
- Never hardcode, expose or commit API keys, connection credentials, OAuth tokens, production secrets or real `.env` files. Use existing configuration and example files. Do not print secret values in logs, diffs or summaries.
- Treat production as off-limits unless the maintainer explicitly authorises the operation. Do not connect to the VPS, trigger deployment workflows, mutate Cloudflare/Caddy/firewall configuration, change production schedules or run production migrations as part of ordinary development.
- Preserve existing least-privilege database roles, API security boundaries and deployment gates. Changes to CI/CD, infrastructure, authentication or public exposure require explicit scope and careful review.

## 11. Completion and review handoff

Before finishing an implementation, inspect the resulting diff against the original task or approved plan. Confirm that all intended changes are present, unrelated changes are preserved, and no unexpected files or generated artefacts were introduced. Update documentation only when the change affects actual documented behaviour, architecture, configuration or setup.

Report the following, proportionate to the size of the task:

1. **Files changed:** list the relevant paths and their responsibilities.
2. **What changed and why:** explain behavioural changes, important implementation decisions, and how the original problem is solved. For complex changes, trace the flow before and after.
3. **Plan alignment:** identify any omitted steps, additions or deviations and explain why they occurred. Distinguish the agent's changes from pre-existing edits where possible.
4. **Verification:** list checks run, results, failures, blockers and checks not run.
5. **Review notes:** highlight assumptions, trade-offs, limitations, data risks and anything the maintainer should manually inspect. Be explicit about unfinished work.
6. **Suggested commit:** provide a short Conventional Commit message and, if useful, proposed staging paths and commit boundaries. Do not stage or commit automatically.

Prefer cohesive commit boundaries that leave the codebase working. A feature may legitimately span several layers and its tests in one commit. Split unrelated changes, not tightly coupled changes that would be broken in isolation. Use a concise commit body when the reason or behaviour cannot be understood from the subject alone.

Examples: `feat: add item price history query`, `fix: preserve hourly market snapshot`, `refactor: read stored market aggregates`, `test: cover persisted item snapshots`, `docs: update ingestion setup`.

After completing the agreed implementation, stop for manual review. Do not automatically begin the next feature. For a read-only task, provide the requested explanation, plan or review without modifying the repository or inventing a commit message.
