# Domain-Driven Design (DDD) Principles & Guardrails

## 1. Domain Purity
The domain model represents the absolute truth of the business rules. It must remain deterministic, mathematically rigid, and isolated from technical implementation details.

* **The Zero-Dependency Rule:** The `Domain` project (`Reco.Domain`) must consist of pure C# only. It is strictly forbidden to add UI frameworks, ORMs (EF Core), database drivers (SQLite), HTTP clients, or infrastructure-specific NuGet packages to the Domain.

## 2. Strategic Design: Bounded Contexts
Maintain strict modular separation between different systems to prevent the "Big Ball of Mud" anti-pattern. Models should only share concepts via explicit integration mapping.
* **Reasonic Contexts:**
    * `Recommendations`: Recommendation orchestration rules, avoided-artists filtering, no-repeat history constraints, mood annotations, and track-matching rules.
    * `SessionHistory`: Conversation events, FIFO memory window enforcement, active-reply pointers, and temporal context assembly.
    * `MusicalDiary`: Active listening day rules, diary generation contracts, and cached diary entries.
    * `SettingsAndPrompts`: Application settings, defaults, and variable prompt-set lifecycle/template rules.
    * `LibraryIntegration`: Local Clementine library matching and external provider normalization (Gemini, Ollama, Last.fm, Geo/Weather).

## 3. Tactical Design Patterns
State and data consistency are maintained through strict adherence to DDD building blocks.

* **Entities:** Use for objects with a distinct identity that persists over time, even if their properties change (e.g., `PromptSet`, `SessionEvent`, `DiaryEntry`). Two entities with the same ID are considered the same entity.
* **Value Objects:** Use for descriptive, point-in-time measurements or cohesive concepts that lack identity. They **must be strictly immutable** (e.g., `TrackIdentity`, `Mood`, `SimilarityScore`, `AvoidedArtist`). Two value objects with identical properties are considered identical.
* **Aggregates & Aggregate Roots:**
    * Transactional boundaries and data consistency are enforced exclusively through Aggregate Roots.
    * External entities may only hold references to the Aggregate Root, never to its internal child entities.
    * Underlying child states or invariants live strictly inside the Aggregate Root and are mutated only through methods exposed by the root.
* **Domain Events:** Side-effects across the domain must be handled via Domain Events to maintain decoupling. When an aggregate changes state, it raises an event rather than directly calling other services.

## 4. Red flags the concept is in the wrong context if:

* An entity has a string `SourceType` field discriminating between two or more contexts — it is crossing context boundaries and belongs in a neutral context.
* A context's repository is injected into another context's domain layer.
* A context owns entities that describe things from two different user-facing concerns.
