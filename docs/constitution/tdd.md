# The TDD & Testing Mandate

## 1. Test-Driven Development (TDD) is Absolute
The application must remain a strictly verified, deterministic system. Unverified code is considered broken code.
* **The TDD Cycle:** Strictly follow the Red-Green-Refactor cycle. Tests must be written *before* the implementation code.
* **No Exceptions:** Domain Entities/Value Objects, Application Use Cases, Infrastructure Repositories/Adapters, and Frontend logic all require automated tests.

## 2. 100% Branch Coverage Mandate
* **Hard Requirement:** The project operates under a strict **100% branch coverage** mandate.
* Every `if`, `else`, `switch`, guard clause, and edge case must be explicitly proven via automated tests.
* You are not permitted to bypass this requirement or write "placeholder" tests.

## 3. Testing Rules & Tooling
* **Backend Test Stack:** Use **xUnit**, **FluentAssertions**, and **NSubstitute** with `coverlet.collector` for branch coverage verification.
* **Frontend Test Stack:** Use **Vitest** (`npx ng test --watch=false` in `src/client/`) alongside `npm run build`.
* **Infrastructure Isolation:** External APIs (Gemini, Ollama, Last.fm, Geo/Weather), local processes (Clementine), and database interactions must be completely abstracted via interfaces in the Application layer so they can be cleanly mocked in unit tests and verified via in-memory/temporary SQLite integration tests for EF Core repositories.
* **Domain Testing:** Because the Domain is pure C# (adhering to the Zero-Dependency Rule), it must be tested instantly and exhaustively without mocking frameworks. Instantiate Entities and Value Objects directly and assert their state transitions and invariants.
