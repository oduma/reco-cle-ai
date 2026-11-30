# Reasonic (`reco-cle-ai`) — Antigravity Workspace Rules

## 1. Project Context & Authoritative Standards
- **Product:** **Reasonic** — a strictly localhost Personal Music Discovery Web App (`src/client/` Angular 21 + Angular Material SPA, `src/server/` ASP.NET Core API + SQLite).
- **Architecture & Testing Constitution:** Follow `docs/constitution/DDD-architecture.md`, `docs/constitution/coding-principles.md`, `docs/constitution/angular-net-api-architecture.md`, and `docs/constitution/tdd.md` (**100% branch coverage**, Red-Green-Refactor, xUnit + FluentAssertions + NSubstitute on backend; Vitest + `ng build` on frontend).
- **Persistence Rule:** Use **EF Core** for schema migrations and data access; **always preserve existing EF Core migrations intact**.
- **Repository Guidance:** Also follow `CLAUDE.md` and `.claude/rules/` (`angular.md`, `dotnet.md`).

## 2. Shared Orchestration Rules
- **GitHub Issues are the single source of truth:** All agent-to-agent handoffs happen through GitHub Issues, Sub-Issues, labels, and Pull Requests via the `gh` CLI—never through raw chat transcripts.
- **No New/Edited Design Docs:** Keep all specs, architecture decisions, follow-ups, and As-Built summaries inside **GitHub Epics and PRs**—do **not** create or update markdown design/plan documents under `docs/` unless explicitly asked.
- **Respect `.workflow-gates.json`:** Always read `.workflow-gates.json` before dispatching downstream work or enforcing human approval gates.
- **State-Machine Labels:**
  - `epic` — Marks a DAG Phase parent issue.
  - `status:backlog` — Waiting on upstream dependencies or a free WIP slot.
  - `status:in-progress` — Active Epic counting toward `max_active_epics`.
  - `stage:po-spec` — PO agent writing detailed requirements and Acceptance Criteria.
  - `stage:ready-for-arch` — Spec finalized and waiting on Gate 1 or Claude Architect pickup.
  - `stage:implementing` — Claude Architect and subagents executing Sub-Issues in a worktree.
  - `stage:qa` — PR open; Antigravity QA agent running verification.
  - `stage:human-review` — QA report attached to PR and Epic; awaiting human decision.
