# Reporting: rules for agents

- Read first: this folder's README.md, then the golden example for your change (see root AGENTS.md).
- Do not query another module's schema. Add a port method on that module's Contracts instead.
- Do not touch the architecture tests or `spec/security` to make a slice pass. Fix the slice.
- Related specs: `spec/modules/Reporting.md`.
