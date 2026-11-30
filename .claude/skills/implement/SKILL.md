---
name: implement
description: Executes a single GitHub Sub-Issue by delegating implementation and TDD verification to isolated .claude/agents/ specialists, committing passing code, and closing the Sub-Issue.
---
Execute the sequential implementation workflow for the provided GitHub Sub-Issue URL or number:

1. **Read Sub-Issue:** Fetch full details via `gh issue view <sub-issue-number> --json number,title,body,state`.
2. **Delegate Architecture / Design (if needed):**
   - Backend: If the Sub-Issue introduces new interfaces, aggregates, or bounded-context boundaries, invoke `back-end-architect` (and `sql-developer` if EF Core persistence/migrations are involved) first.
   - Frontend: If the Sub-Issue introduces shared Material primitives, layout, or styling patterns, consult `angular-material-ux`.
3. **Delegate Implementation:**
   - Backend Sub-Issues: Invoke `senior-net-developer` (and `sql-developer` for EF Core persistence/migrations) with the Sub-Issue requirements and architectural blueprint.
   - Frontend Sub-Issues: Invoke `angular-frontend-developer` (and `angular-material-ux` for UI primitives/theming).
   - Do not write production code in the main thread.
4. **Delegate TDD & Verification:** Invoke `tdd-specialist` to write/verify unit tests adhering to `docs/constitution/tdd.md` (**100% branch coverage** for new/modified business logic, xUnit + FluentAssertions + NSubstitute for backend, Vitest for frontend):
   - Backend changes: Run `dotnet build` and `dotnet test` (with branch coverage collection).
   - Frontend changes: Run `npm run build` and `npx ng test --watch=false` in `src/client/`.
   - Do not proceed until all applicable builds and tests pass 100%.
5. **Commit & Close Sub-Issue:** Commit the verified changes to the current worktree branch with a clear commit message referencing `#<sub-issue-number>`, then close the Sub-Issue via `gh issue close <sub-issue-number> --comment "Implemented and verified with passing unit tests."`.
