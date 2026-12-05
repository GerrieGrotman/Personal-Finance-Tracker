# ADR-0013: Agent-first conventions

- Status: Accepted
- Date: 2026-12-05
- Deciders: Owner

## Context

The structure only pays off if an agent can find the few files a change needs and can copy a known shape.

## Decision

Each module has README.md and AGENTS.md. Golden slices are registered in spec/golden-examples.md. dotnet new finance-slice scaffolds a slice and a failing test. Slice tests use behaviour-sentence names. spec/agent-scorecard.md records what a change cost. AT-16 checks the module docs and the golden registry.

## Consequences

Less context per change, and a way to tell later whether the ceremony helped.

## Revisit when

The scorecard shows no saving after a stretch of real changes.
