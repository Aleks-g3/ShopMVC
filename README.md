# ShopMVC

ShopMVC is a full-stack e-commerce sample built with ASP.NET Core MVC on .NET 10. It combines a public product catalogue with a persistent per-user shopping cart, a checkout flow that captures shipment and payment details, order history and details, and an admin area for managing products. Authentication and role-based authorization use ASP.NET Core Identity, while EF Core and SQL Server persist the domain model behind a repository and unit-of-work layer. The domain itself owns its invariants: stock limits, payment rules, order status transitions, and optimistic concurrency are enforced in the model rather than only in controllers.

## Features

- **Product catalogue** — browse products on the home page and open a details page with category, price, stock, and an optional image.
- **Shopping cart** — authenticated users can choose a quantity with increment/decrement controls, add products, and remove items; quantities are validated against available stock.
- **Checkout** — enter recipient and address details, choose a shipment method (InPost or Courier), and select a payment method (cash, cashless, or loan). Cash is rejected for product totals above 20,000 PLN.
- **Orders** — checkout creates an order in a single database transaction, decreases product stock, and clears the cart. Users can review their order history and order details; admins may open any order by id.
- **Admin product management** — create, edit, and delete products with server-side validation, duplicate-name checks, image URL validation, and optimistic concurrency protection.
- **Identity and roles** — registration, login, logout, and the `Admin` / `Member` roles. Admin pages are protected with `[Authorize(Roles = "Admin")]`.
- **Domain-driven validation** — meaningful domain exceptions such as `InsufficientStockException`, `PaymentMethodNotAllowedException`, and `ConcurrencyConflictException` are surfaced to users as validation messages.
- **Automated tests** — 58 xUnit unit tests plus a Playwright suite for screenshots, responsive layout checks, and axe-core accessibility audits.

## Architecture

Requests flow through MVC controllers into decorated service interfaces. Services coordinate domain objects through a unit of work, which exposes repositories backed by EF Core. Controllers never access `ApplicationDbContext` directly.

```mermaid
flowchart TD
    Browser["Browser"] --> Controllers["ASP.NET Core MVC<br/>Controllers + Razor Views"]
    Controllers --> Decorators["Logging decorators<br/>ProductServiceDecorator / CartServiceDecorator"]
    Decorators --> Services["Service layer<br/>IProductService / ICartService / IOrderService"]
    Services --> UoW["Unit of Work<br/>IUnitOfWork"]
    UoW --> Repositories["Repositories<br/>Product / Cart / Order"]
    Repositories --> EF["EF Core<br/>ApplicationDbContext"]
    EF --> Sql[("SQL Server")]
    Controllers -. "sign-in, registration, roles" .-> Identity["ASP.NET Core Identity"]
    Identity -.-> EF
```

Design patterns and techniques used:

- **Repository** — generic read-only and updatable repositories with entity-specific implementations (`ProductRepository`, `CartRepository`, `OrderRepository`).
- **Unit of Work** — a single `ApplicationDbContext` per request, exposed through `IUnitOfWork`; `ExecuteInTransactionAsync` wraps multi-step order placement in a database transaction.
- **Decorator** — `ProductServiceDecorator` and `CartServiceDecorator` add structured logging around the concrete services. They are registered with Scrutor's `Decorate<TService, TDecorator>()`.
- **Domain exceptions** — business rule violations are represented by dedicated exception types and translated into `ModelState` errors or user-facing messages by controllers.
- **Optimistic concurrency** — entities derive from `UpdatableEntity`, which carries a `[Timestamp] RowVersion`; stale product edits and conflicting saves become `ConcurrencyConflictException`.
- **Rich domain model** — entities expose behaviour (`AddProduct`, `Checkout`, `PlaceOrder`, `DecreaseAvailableQuantity`) and keep setters private, so invalid states are hard to construct.
- **DTOs and view models** — form binding and display concerns stay outside the domain entities.

## Tech stack

| Area | Technology |
| --- | --- |
| Runtime | .NET 10 (SDK pinned in `global.json`) |
| Web framework | ASP.NET Core MVC, Razor views, Bootstrap |
| Data access | EF Core 10, SQL Server, code-first migrations |
| Authentication | ASP.NET Core Identity with `Admin` and `Member` roles |
| Dependency injection | Built-in DI container + Scrutor for service decoration |
| Unit tests | xUnit (58 tests) |
| UI / visual tests | Playwright with axe-core accessibility checks |
| CI | GitHub Actions (restore, Release build, unit tests) |

## Getting started

Run the commands below from the repository root.

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) — the repository pins SDK `10.0.404` with `rollForward: latestFeature`.
- SQL Server — LocalDB, SQL Server Express, or a SQL Server container. The checked-in development connection string targets `localhost\SQLEXPRESS`.
- Optional: the `dotnet-ef` tool for applying migrations manually.
- Optional: Node.js 20+ for the Playwright visual tests.

### 1. Configure the database connection

The development connection string is in `ShopMVC/appsettings.Development.json`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=Shop;Trusted_Connection=True;TrustServerCertificate=True"
}
```

Either edit that value, set the `ConnectionStrings__DefaultConnection` environment variable, or override it with user secrets:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=Shop;User Id=sa;Password=Your_password123;TrustServerCertificate=True" --project ShopMVC
```

The application throws at startup if `DefaultConnection` is missing.

### 2. Configure the admin seed (optional)

The development initializer creates the `Admin` and `Member` roles. It also creates an admin user when these user-secret values are present:

```bash
dotnet user-secrets set "SeedAdmin:Email" "admin@example.com" --project ShopMVC
dotnet user-secrets set "SeedAdmin:Password" "ChangeMe!123" --project ShopMVC
```

Identity's default password policy applies (at least six characters with an uppercase letter, a lowercase letter, a digit, and a non-alphanumeric character). If the seed values are absent, startup continues and only logs a warning.

### 3. Create or update the database

Choose one of these options:

- **Development auto-initializer (default):** with `ASPNETCORE_ENVIRONMENT=Development`, `DatabaseInitializer.InitializeAsync` runs on startup, applies pending migrations, ensures the roles exist, and seeds the admin user when configured. This is idempotent.
- **Manual migration:**

  ```bash
  dotnet tool install --global dotnet-ef   # once
  dotnet ef database update --project ShopMVC --startup-project ShopMVC
  ```

### 4. Run the application

```bash
dotnet run --project ShopMVC
```

The `http` launch profile listens on <http://localhost:5069>. Sign in with the seeded admin account, or register a normal user, then browse the catalogue. Admin product management is available from the navigation menu once signed in as an admin.

## Testing

### Unit tests

```bash
dotnet test ShopMVC.Tests/ShopMVC.Tests.csproj
```

The suite contains **58 tests** covering the product, cart, checkout, order, payment, and shipment domain rules. It is self-contained and does not require SQL Server.

### Playwright visual and accessibility tests

The Playwright suite drives a real browser against a running application and a seeded database. It logs in as an admin, creates a product, adds it to the cart, places an order, captures desktop and mobile screenshots, checks for horizontal overflow and console errors, and runs an axe-core WCAG 2.1 A/AA audit.

```bash
# Terminal 1: start the application on the configured base URL
dotnet run --project ShopMVC

# Terminal 2: install and run the visual tests
cd ShopMVC.VisualTests
npm install
npx playwright install chromium

# Provide the same admin credentials used for SeedAdmin
BASE_URL=http://localhost:5069 ADMIN_EMAIL=admin@example.com ADMIN_PASSWORD='ChangeMe!123' npm run test:visual
```

PowerShell equivalent for the environment variables:

```powershell
$env:BASE_URL = "http://localhost:5069"
$env:ADMIN_EMAIL = "admin@example.com"
$env:ADMIN_PASSWORD = "ChangeMe!123"
npm run test:visual
```

Configuration lives in `ShopMVC.VisualTests/playwright.config.js`. The base URL defaults to `http://localhost:5069` and the suite runs two projects: desktop at 1440×900 and mobile using the Pixel 5 profile. Screenshots and raw axe reports are written to `visual-artifacts/`; the HTML report is written to `visual-report/` and can be opened with `npm run report`. The test is skipped when `ADMIN_EMAIL` or `ADMIN_PASSWORD` is not set.

### Continuous integration

`.github/workflows/ci.yml` runs on every push and pull request. It restores the solution, builds it in Release, and runs the xUnit tests on `ubuntu-latest`. The workflow deliberately excludes the Playwright suite, which needs a running application, SQL Server, and seeded admin credentials; that suite remains a local/manual check.

## Project structure

```text
ShopMVC/
├── ShopMVC/
│   ├── Controllers/           # Home, Product (admin), Cart, Order
│   ├── Data/
│   │   ├── Repositories/      # Generic + product/cart/order repositories
│   │   ├── Migrations/        # EF Core migrations
│   │   ├── ApplicationDbContext.cs
│   │   ├── UnitOfWork.cs
│   │   └── DatabaseInitializer.cs
│   ├── Decorators/            # Logging decorators for product and cart services
│   ├── Models/
│   │   ├── Carts/             # Cart, CartProduct, CheckoutCart
│   │   ├── Orders/            # Order, OrderLine
│   │   ├── Shared/            # Product, Category, Shipment, Payment
│   │   ├── Exceptions/        # Domain exception types
│   │   └── UpdatableEntity.cs # Id, timestamps, RowVersion
│   ├── Services/              # Product, cart, and order services + interfaces
│   ├── ViewModels/            # Form DTOs and read models
│   ├── Views/                 # Razor views (shared layout, cart, orders, admin)
│   ├── wwwroot/               # Bootstrap, jQuery, site CSS/JS
│   ├── appsettings.json
│   ├── appsettings.Development.json
│   └── Program.cs             # DI, Identity, EF Core, decorators, startup
├── ShopMVC.Tests/             # 58 xUnit unit tests
├── ShopMVC.VisualTests/       # Playwright screenshots + axe audits
├── .github/workflows/ci.yml   # Restore, Release build, unit tests
├── .editorconfig
├── global.json
└── ShopMVC.sln
```

## Notes

- Entity Framework Core migrations are committed under `ShopMVC/Data/Migrations`; the development initializer applies them automatically.
- The application seeds roles but never seeds products, so a fresh database starts with an empty catalogue.
- The project is a learning/portfolio sample: deploying it to production would require your own SQL Server instance and secret management for the connection string and admin seed.
