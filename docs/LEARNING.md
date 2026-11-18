# Learning Notes

Write here, in your own words, after each phase: what you learned, problems you hit, and how you solved them.

---

## Phase 1 — Employees Service (Clean Architecture)

### What I built
An Employees service that manages departments and employees: create, read, update and delete.
Employees are never really deleted (soft delete with `IsActive`), because other services will point to them.
Every employee can have a manager, who is another employee (`ManagerId` is a nullable self-reference — the CEO has none).

### The 4 layers, in my words
- **Domain** — what the business is: the `Employee` and `Department` classes. Plain C#, no EF Core.
- **Application** — what the app does: the services (`DepartmentService`, `EmployeeService`) with the rules,
  and the interface `IApplicationDbContext` that says "I need a database" without knowing which one.
- **Infrastructure** — how it's done: `ApplicationDbContext` (EF Core + SQL Server), the configurations and migrations.
- **Api** — the HTTP part: controllers and `Program.cs`.

Domain depends on nothing, so the business rules stay pure, easy to test, and don't change if the database changes.
Dependencies point inward. Domain referencing Infrastructure would even create a circular reference.

The 4 projects are **layers inside ONE microservice**, not 4 microservices.

### The flow of one request
The controller receives the request and calls the service to prepare the result. The service needs data,
so it calls the DbContext to fetch it from the database. The service prepares the result and sends it to
the controller, and the controller sends it back to the browser as JSON.

```
Browser -> Controller -> Service -> DbContext -> Database
Browser <- Controller <- Service <- DbContext <- Database
```

Restaurant: customer = browser, waiter = controller, chef = service, storage keeper = DbContext, storage = database.

### DI in my words
`Program.cs` is the manager preparing the restaurant before it opens. It writes the staff list
(`IServiceCollection`): "the chef is `DepartmentService`, the storage keeper is `ApplicationDbContext`".
When a request comes, DI looks at the list and hands each class what it asks for in its constructor.
Nobody writes `new`. If something is not on the list, the app crashes at runtime ("Unable to resolve service").
Scoped = one instance per request. `Program.cs` is the composition root: the only place that knows both sides.

### EF Core
- **DbContext** — my door to the database: I write C#, EF Core turns it into SQL, and it remembers my changes
  until I call `SaveChangesAsync`.
- **Configuration** — the table rules (max length, required, unique email, relationships, `Restrict` delete),
  written with the Fluent API in Infrastructure so Domain stays clean.
- **Migration** — a C# file that creates or changes the real tables. `migrations add` writes it,
  `database update` applies it.
- A foreign key (`DepartmentId`) is the real column; a navigation (`Department`) is the object in C#.
- Nullability is a business rule: `Guid DepartmentId` = every employee needs a department,
  `Guid? ManagerId` = the CEO has no manager.

### Problems I hit and how I solved them
- Visual Studio 2022 showed every project as "(unloaded)" — it can't use the .NET 10 SDK. Fixed by opening the solution in VS 2026.
- A .NET 11 preview SDK made new projects `net11.0`. Fixed with `global.json` pinning .NET 10 (LTS).
- I created files in the wrong solution (HoneyEdge) — always check the title bar.
- "Solved" in VS but not on disk — the file wasn't saved. `*` on the tab = unsaved. Ctrl+Shift+S before building.
- I made every property a `string` — the TYPE is part of the design (Guid, DateOnly, Employee, ICollection<Employee>).
- I silenced warnings with `= string.Empty` instead of fixing them — 0 warnings doesn't mean correct.
- Constructor written backwards (`context = _context`) — the left side receives the value.
- A security warning (NU1903) came from a transitive package — found it with `dotnet nuget why` and pinned a fixed version.

### What I would explain in an interview
"The Employees service uses Clean Architecture: Domain holds the entities with no dependencies, Application holds
the use cases and depends only on interfaces, Infrastructure implements them with EF Core and SQL Server, and the
API is the entry point where everything is wired with dependency injection. Employees are soft-deleted because other
services reference them, and the manager hierarchy is a nullable self-reference with checks against loops."
