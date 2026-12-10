# cqrs-demo

A small .NET 8 API that shows **CQRS** in a way you can actually see: the write side and
the read side use different tables, different models and different code paths, so the
pattern shows up in the behaviour, not only in the folder names.

The domain is a tiny product catalog: create a product, change it, adjust its stock, list
products, and read an inventory report.

What is inside:

- Commands and queries split into separate folders, sent through **MediatR**
- **FluentValidation** validators, run automatically in the MediatR pipeline
- **EF Core + SQLite** with two `DbContext`s: one for writing, one for reading
- A read table that is kept up to date by a small projection step
- Request and response DTOs, so the API shape never leaks the entity
- **13 tests** for the handlers and validators
- No microservices, no Docker, no message bus, no event sourcing

---

## What CQRS is

CQRS means **Command Query Responsibility Segregation**: you use one model to change data
and a different model to read it. A *command* is a request that changes something and
answers "done" (here: the new id, or the new stock count). A *query* is a request that
only reads and answers with the data itself. The point is not to split every project in
two for fun; it is that reading and writing have different needs. A write needs rules,
consistency and the whole entity. A read needs a flat, fast shape that matches a screen,
often several tables joined or grouped together. CQRS lets each side be shaped for its own
job instead of one class trying to be good at both.

This demo goes one step further than most tutorials: the read side does not read the write
tables at all. Commands copy each change into a small read table, and every query reads
only that table.

---

## Requirements

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer, with the .NET 8 runtime)
- Nothing else. No database server, no Docker: SQLite is a file.

Check what you have:

```bash
dotnet --version
```

You want `8.x` or newer.

---

## How to run it

```bash
git clone https://github.com/Perfectionisttt/cqrs-demo.git
cd cqrs-demo

dotnet restore
dotnet run --project src/CqrsDemo.Api
```

Then open <http://localhost:5080/swagger> and try the endpoints from the page. The first
run creates `cqrs-demo.db` (in `src/CqrsDemo.Api/`) and fills it with 3 categories and 8
products, so the GET endpoints return something immediately.

Run the tests:

```bash
dotnet test
```

You should see 13 passing tests.

To start over with a clean database, stop the app and delete `cqrs-demo.db`. It is in
`.gitignore` on purpose.

---

## Folder structure

```
cqrs-demo/
├── CqrsDemo.sln
├── src/
│   ├── CqrsDemo.Domain/              the business rules, no dependencies
│   │   ├── Common/DomainException.cs
│   │   └── Products/
│   │       ├── Product.cs            the aggregate: every change goes through it
│   │       └── Category.cs
│   │
│   ├── CqrsDemo.Application/         commands, queries, handlers, validators
│   │   ├── Abstractions/
│   │   │   ├── IWriteDbContext.cs     what a command is allowed to touch
│   │   │   ├── IReadDbContext.cs      what a query is allowed to touch
│   │   │   └── IProductProjectionWriter.cs
│   │   ├── Common/
│   │   │   ├── Behaviors/             ValidationBehavior, LoggingBehavior
│   │   │   ├── Exceptions/
│   │   │   └── Models/PagedResult.cs
│   │   └── Products/
│   │       ├── Commands/              CreateProduct, UpdateProduct, AdjustStock, DeactivateProduct
│   │       ├── Queries/               GetProducts, GetProductById, GetCategories, GetInventorySummary
│   │       └── ReadModels/            ProductReadModel, CategoryReadModel, StockStatus
│   │
│   ├── CqrsDemo.Infrastructure/      EF Core, SQLite, the two DbContexts
│   │   ├── Write/                     AppDbContext + entity configurations + projection writer
│   │   ├── Read/                      ReadDbContext (read tables only)
│   │   └── Persistence/               DbInitializer: creates and seeds the database
│   │
│   └── CqrsDemo.Api/                 the HTTP layer
│       ├── Program.cs                 wiring
│       ├── Endpoints/                 thin endpoints: build a command or query, send it
│       └── Middleware/                turns exceptions into 400 / 404 / 500
│
└── tests/
    └── CqrsDemo.Tests/
        ├── TestDatabase.cs            in-memory SQLite shared by both contexts
        └── Products/                  handler and validator tests
```

Each command or query lives in its own folder with its own file, so when you open
`Commands/AdjustStock` you see everything that command needs: the command, the handler,
the validator.

---

## The request flow, end to end

### A command: `POST /api/products`

1. **`Program.cs`** registers the application (MediatR + validators), the infrastructure
   (the two contexts) and the exception middleware, then maps the endpoints.
2. **`Endpoints/ProductEndpoints.cs`** receives the HTTP request. The JSON body is bound
   straight into `CreateProductCommand`. The endpoint has no logic: it calls
   `sender.Send(command, cancellationToken)`.
3. **MediatR** finds the handler for that command and runs the pipeline first:
   - `LoggingBehavior` logs "Handling CreateProductCommand"
   - `ValidationBehavior` runs `CreateProductCommandValidator`
4. If validation fails, a `ValidationException` is thrown and the handler is never called.
   The middleware turns it into `400` with the field errors.
5. **`CreateProductCommandHandler`** does the work that needs the database: the SKU must be
   free, the category must exist. Then it calls `Product.Create(...)`, which enforces the
   rest of the rules (price above zero, stock not negative).
6. The handler adds the entity to the write table, asks
   `IProductProjectionWriter` to copy it into the read table, and calls `SaveChangesAsync`
   **once**. One `SaveChanges` is one transaction, so the write row and the read row land
   together.
7. The handler returns the new `Guid`, the endpoint answers `201 Created` with the id.

### A query: `GET /api/products/{id}`

1. The endpoint builds `GetProductByIdQuery` and sends it. Same pipeline, but there is no
   validator for queries: they cannot break anything.
2. **`GetProductByIdQueryHandler`** depends on `IReadDbContext`, not `IWriteDbContext`. It
   selects one row from `ProductReadModels` and projects it straight into
   `ProductDetailsDto`. One SQL query, no entity loaded, nothing tracked.
3. `null` means "not found", and the endpoint turns that into `404`.

---

## Where the read side really differs

If CQRS were only folder names, you could delete it and nothing would change. Here is what
actually differs:

**1. A different table.** `Products` (write) and `ProductReadModels` (read) are separate
tables. `ReadDbContext` maps only the read tables, so a query handler literally cannot
load a `Product` entity. The split is enforced by the compiler, not by a comment.

**2. Fields that do not exist on the entity.** `ProductReadModel` stores `CategoryName`,
so listing products needs no join. It also stores `StockStatus` (`InStock`, `LowStock`,
`OutOfStock`), worked out once when the row is written instead of on every read. The
`Product` entity has neither field: they are read-side concerns.

**3. Work the write side never does.** `GET /api/reports/inventory` groups by category and
sums units and inventory value **in SQL**. There is no entity you could load to get that
answer, and no matching command. That is the clearest sign the two sides have different
jobs.

**4. Different shapes for the same data.** The list returns `ProductListItemDto`, the
details page returns `ProductDetailsDto`. Neither is the entity. A screen asks for what it
needs and nothing more.

The seam between the sides is one small class: `ProductProjectionWriter`. In a large system
that step is asynchronous: the command writes an event, another process reads it and
updates the read table, and the read side lags for a moment. This demo keeps it synchronous
and inside the same transaction so you can run one process and still see the two sides
apart. If you want to feel the difference, that class is the only thing you would replace.

---

## API

| Method | Route | Kind | What it does |
| --- | --- | --- | --- |
| POST | `/api/products` | command | Create a product. Returns `201` with the id. |
| PUT | `/api/products/{id}` | command | Change name and price. Returns `204`. |
| POST | `/api/products/{id}/stock` | command | Add or remove stock (`delta`). Returns the new quantity. |
| POST | `/api/products/{id}/deactivate` | command | Stop offering a product without deleting it. Returns `204`. |
| GET | `/api/products` | query | Paged list with `search`, `categoryId`, `inStockOnly`, `includeInactive`, `page`, `pageSize`. |
| GET | `/api/products/{id}` | query | One product with its category name and stock status. |
| GET | `/api/products/categories` | query | The categories, so you know which `categoryId` to send. |
| GET | `/api/reports/inventory` | query | Units, inventory value and out-of-stock count per category. |

The seeded categories have fixed ids, so these examples work on a fresh database:

```bash
# Accessories
ACC=22222222-2222-2222-2222-222222222222

# Create a product (command)
curl -X POST http://localhost:5080/api/products \
  -H "Content-Type: application/json" \
  -d '{"name":"Desk Lamp","sku":"LMP-009","price":18.50,"initialStock":9,"categoryId":"'$ACC'"}'

# Take 4 units out (command) -> stock 9 becomes 5, which is "low stock"
curl -X POST http://localhost:5080/api/products/<id>/stock \
  -H "Content-Type: application/json" \
  -d '{"delta":-4,"reason":"sold"}'

# Read it back (query)
curl http://localhost:5080/api/products/<id>

# The list (query)
curl "http://localhost:5080/api/products?search=lamp&inStockOnly=true&page=1&pageSize=20"

# The report (query)
curl http://localhost:5080/api/reports/inventory
```

Things worth trying to see the rules work:

```bash
# 400 with one message per broken field
curl -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"name":"","sku":"bad sku!","price":0,"initialStock":-2,"categoryId":"00000000-0000-0000-0000-000000000000"}'

# 400 from the domain: stock cannot go below zero
curl -X POST http://localhost:5080/api/products/<id>/stock \
  -H "Content-Type: application/json" -d '{"delta":-500}'

# 400 from the domain: the SKU is already used
curl -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"name":"Dup","sku":"LMP-009","price":5,"initialStock":1,"categoryId":"'$ACC'"}'

# 404 for an id that does not exist
curl -i http://localhost:5080/api/products/11111111-1111-1111-1111-111111111119
```

---

## How the tests are built

`TestDatabase` opens a real SQLite database **in memory** and gives you both contexts on
it. Real SQLite matters here: the list query uses `EF.Functions.Like` and the report uses
`GROUP BY`, and those only behave like production on the real provider. EF's `InMemory`
provider would happily accept queries that fail on a real database.

The handler tests instantiate the handler directly with `database.Write` and
`database.ProjectionWriter`. No web server, no mocking library, no MediatR: a handler is a
plain class, so testing it is a plain method call.

What is covered:

| Test file | What it proves |
| --- | --- |
| `CommandHandlerTests` | create writes both rows; a duplicate SKU is rejected; stock cannot go below zero; stock status follows the quantity; update and deactivate reach the read table |
| `QueryHandlerTests` | paging and search work in the database; an unknown id returns `null`; the report groups by category with the right numbers |
| `ValidatorTests` | the validators reject a bad command and accept a good one |

---

## What to read, in this order

1. `src/CqrsDemo.Domain/Products/Product.cs` - the rules live here. Notice `Create` and
   `AdjustStock`: no public setters, so a rule cannot be skipped.
2. `src/CqrsDemo.Application/Products/Commands/CreateProduct/` - all three files. This is
   the template every other command follows.
3. `src/CqrsDemo.Application/Products/Queries/GetProducts/` - the query version. Compare
   it with the command: no `SaveChanges`, no entity, one `Select` into a DTO.
4. `src/CqrsDemo.Application/Common/Behaviors/ValidationBehavior.cs` - how validation runs
   without any handler asking for it.
5. `src/CqrsDemo.Application/Products/ReadModels/ProductReadModel.cs` - the read model and
   `CalculateStockStatus`. This is where CQRS stops being a folder name.
6. `src/CqrsDemo.Infrastructure/Write/ProductProjectionWriter.cs` - the only class that
   knows both sides.
7. `src/CqrsDemo.Infrastructure/Read/ReadDbContext.cs` - look at how little it maps.
8. `src/CqrsDemo.Api/Endpoints/ProductEndpoints.cs` - how thin the HTTP layer is.
9. `src/CqrsDemo.Api/Middleware/ExceptionHandlingMiddleware.cs` - how exceptions become
   status codes.
10. `tests/CqrsDemo.Tests/Products/` - then write one more test yourself.

While the app runs, watch the console: `LoggingBehavior` prints every command and query
with its duration, and `appsettings.Development.json` turns on EF's SQL log, so you can
see the actual `SELECT` and `INSERT` statements.

---

## Deliberately left out

Small on purpose. These are the things a production system would add, in the order I would
learn them:

- **Authentication and authorization.** Everything here is open.
- **Migrations.** The demo uses `EnsureCreated()` so `dotnet run` works with zero setup.
  A real project uses `dotnet ef migrations add` and `dotnet ef database update`.
- **Asynchronous projections.** Here the read table is updated inside the same
  transaction. Real systems publish an event (outbox pattern) and update the read side in
  the background. Then you have to think about what a user sees while the read side lags.
- **A real database.** SQLite cannot `SUM` a decimal column, which is why
  `GetInventorySummaryQueryHandler` casts to `double`. On SQL Server or PostgreSQL you
  would sum the decimal directly.
- **Logging, health checks, OpenTelemetry, Docker, CI.** Useful, but they hide the point
  of this repo.
- **Event sourcing.** A different pattern that is often mentioned next to CQRS. Not needed
  to understand CQRS, and much harder.

---

## Notes for Windows

- Install the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0). Then
  `dotnet --version` works in PowerShell, and Visual Studio 2022 can open
  `CqrsDemo.sln` directly.
- `dotnet run --project src\CqrsDemo.Api` starts the API on <http://localhost:5080>.
- The database file appears at `src\CqrsDemo.Api\cqrs-demo.db`. Open it with
  [DB Browser for SQLite](https://sqlitebrowser.org/) and you can see the four tables:
  `Products` and `Categories` (write side), `ProductReadModels` and `CategoryReadModels`
  (read side). Change a product through Swagger, refresh the browser, and watch the read
  row change.
- If port 5080 is busy, run `dotnet run --project src\CqrsDemo.Api --urls http://localhost:5099`
  and use that port in the examples above.
- Arabic study guide: [STUDY-GUIDE-ar.md](STUDY-GUIDE-ar.md)
