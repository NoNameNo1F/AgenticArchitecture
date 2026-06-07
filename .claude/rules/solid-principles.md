# SOLID Principles

> Required reading for `agent-tech-lead` and `agent-software-engineer`.
> Apply pragmatically — SOLID is a lens for code review, not a religion.
> Examples below use generic OOP patterns. Stack-specific idioms are in `knowledge/stack.md`.

---

## S — Single Responsibility Principle

> A module should have one, and only one, reason to change.

**Smell:** a class named `*Manager`, `*Helper`, or `*Service` with > ~200 lines and > 1 area of concern (e.g. validation **and** persistence **and** notification in the same class).

**Apply by:**
- One class per concern. Split orchestration from domain logic from data access.
- One repository / data-access class per aggregate — not a god-object that touches five tables.
- API handlers / controllers hold orchestration only: validate input → call domain → return result. No business logic.

**Example violation to watch for:** a service method that validates input, queries the database, sends an email, formats a response, **and** writes an audit log. Split into separate services with single purposes, wired together by an application-level orchestrator.

---

## O — Open/Closed Principle

> Open for extension, closed for modification.

**Smell:** a `switch` or `if/else if` chain on a type discriminator that must be edited every time a new type appears.

**Apply by:**
- Use polymorphism: define a base interface or abstract class, implement per type.
- Use a strategy map/dictionary keyed on the discriminator instead of a switch.
- Extend behaviour via new implementations, not by editing existing ones.

```csharp
// ❌ closed for extension — add a new NotificationType = edit this method
string Format(Notification n) {
    if (n.Type == "email") return FormatEmail(n);
    if (n.Type == "sms")   return FormatSms(n);
    throw new InvalidOperationException();
}

// ✅ open for extension — add a new type = add a new class
interface INotificationFormatter {
    string Format(Notification n);
}
class EmailFormatter : INotificationFormatter { ... }
class SmsFormatter   : INotificationFormatter { ... }

// Resolved by DI container keyed on NotificationType
```

---

## L — Liskov Substitution Principle

> Subtypes must be substitutable for their base types without breaking callers.

**Smell:** a subclass that throws `NotSupportedException`, silently ignores a method, or narrows a precondition.

**Apply by:**
- Prefer composition over inheritance. Use interfaces and inject behaviour.
- If you must subclass, never narrow what inputs are accepted or widen what side effects occur beyond what the base contract states.
- When a subclass needs to say "I don't support this operation", that is a sign the base interface is too wide — split it (see ISP).

---

## I — Interface Segregation Principle

> Clients should not be forced to depend on methods they do not use.

**Smell:** an interface with 10+ methods where most callers only use 2. Every implementer must stub out the others.

**Apply by:**
- Define narrow interfaces at the call site, not wide interfaces at the implementation.
- Prefer many small, focused interfaces over one large `IEverythingRepository`.
- Compose interfaces with explicit intent: `IUserReader`, `IUserWriter` — not `IUserRepository` with all operations.

```csharp
// ❌ every consumer must implement Export and Archive even if unneeded
interface IOrderRepository {
    Order GetById(Guid id);
    void Save(Order order);
    void Delete(Guid id);
    byte[] ExportCsv();
    void Archive(Guid id);
}

// ✅ narrow interfaces — consumers depend only on what they use
interface IOrderReader  { Order GetById(Guid id); }
interface IOrderWriter  { void Save(Order order); }
interface IOrderExporter { byte[] ExportCsv(); }
```

---

## D — Dependency Inversion Principle

> High-level modules should not depend on low-level modules. Both should depend on abstractions.

**Smell:** a domain service that instantiates its own database connection or HTTP client with `new`. Makes it untestable and tightly coupled to infrastructure.

**Apply by:**
- Inject dependencies through the constructor (constructor injection is the default).
- Domain services depend on repository **interfaces**, not concrete repository classes.
- Infrastructure (EF Core context, HTTP client, email sender) lives in the outermost layer and is wired by the DI container.
- This makes every layer independently testable by swapping the injected implementation.

```
API Handler  →  Application Service  →  IDomainRepository  (abstraction)
                                              ↑
                                    EfCoreDomainRepository  (infrastructure, injected by DI)
```

Swap `EfCoreDomainRepository` for an `InMemoryDomainRepository` in tests — no production code changes.

---

## Code-review checklist (Tech Lead uses this)

- [ ] **SRP:** every class has one obvious reason to change.
- [ ] **OCP:** no `switch` on a type discriminator the reviewer can predict will grow.
- [ ] **LSP:** no subclass silently breaks or ignores its base contract.
- [ ] **ISP:** no interface with members most implementers leave unimplemented.
- [ ] **DIP:** no domain or application service instantiates infrastructure directly.

If a violation is justified by simplicity (YAGNI > SOLID), record the trade-off in the code-review comment so the next reader sees the reasoning.
