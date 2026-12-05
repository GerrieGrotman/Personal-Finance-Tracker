## What changed

## How to run

## Architecture fitness

- [ ] Dependency Rule holds: Domain/Application reference no framework, DB, HTTP or cloud package
- [ ] No module reaches into another module's Domain/Application/Adapters or schema (Contracts only)
- [ ] New use case is a slice (`Slices/<UseCase>/`) in Application and Adapters; no slice references a sibling
- [ ] Queries are scoped (`IScopedQueryHandler`) or listed in `spec/security/unscoped-queries.txt` with a reason
- [ ] Every new feature is a slice made with the scaffold and modelled on a golden example; commands go through an aggregate, queries are projections
- [ ] Slice test added or updated (behaviour-sentence names); module README (Events in/out, Invariants) updated if they changed
- [ ] Scorecard line filled (`spec/agent-scorecard.md`): files read outside the slice, arch-test failures, rework
- [ ] Types are `internal` unless they are in `Contracts`; public Contracts change is intentional
- [ ] `spec/modules/<M>.md`, `spec/api/openapi.json` and `spec/CHANGELOG.md` updated (or `no-spec-change` justified)
- [ ] No architecture test or analyzer severity weakened (or ADR linked)
- [ ] Accounts stay private. The app Owner does not see unshared accounts.

## Test results
