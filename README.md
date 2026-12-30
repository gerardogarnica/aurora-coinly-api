# Aurora Coinly API

Aurora Coinly is a personal finance management API that helps users track incomes, expenses, budgets, wallets, and payment methods efficiently and securely.

The current version is **1.0.0**.

## Table of Contents

- [Technologies](#technologies)
- [Features](#features)
  - [Authentication and Users](#authentication-and-users)
  - [Wallets](#wallets)
  - [Transactions](#transactions)
  - [Budgets](#budgets)
  - [Categories](#categories)
  - [Payment Methods](#payment-methods)
  - [Dashboard and Insights](#dashboard-and-insights)
  - [User Profile](#user-profile)
  - [Operations](#operations)
  - [Architecture and Quality](#architecture-and-quality)
- [Installation](#installation)
- [Usage](#usage)
- [Deployment and Releases](#deployment-and-releases)
- [Project Structure](#project-structure)
- [Roadmap and Upcoming Releases](#roadmap-and-upcoming-releases)
- [Contributing](#contributing)
- [License](#license)
- [Contact](#contact)
- [Acknowledgements](#acknowledgements)

## Technologies

- **.NET 10**: Modern, high-performance backend framework.
- **C# 14**: Latest language features (records, primary constructors, etc.).
- **Entity Framework Core**: ORM for data access and persistence with PostgreSQL.
- **PostgreSQL**: Robust, open-source relational database.
- **FluentValidation**: Command and query validation and consistent error handling.
- **JWT**: Authentication with access and refresh tokens.
- **Swagger/OpenAPI**: Interactive API documentation.
- **Clean Architecture**: Clear separation of concerns (Domain, Application, Infrastructure, API).
- **Outbox pattern**: Domain messages for async processing and consistency.
- **Quartz.NET**: Background job that processes the outbox.
- **Scrutor**: Assembly scanning to register and decorate handlers.
- **OpenTelemetry**: Traces, metrics, and logs, exported with OTLP.
- **Docker & Docker Compose**: API, PostgreSQL, and Seq for observability.
- **Automated migrations**: EF Core migrations applied on startup.
- **xUnit and NetArchTest**: Domain unit tests and architecture tests.

## Features

### Authentication and Users

- **Login** (`POST /api/v1/coinly/auth/login`): Sign in with JWT.
- **Refresh token** (`POST /api/v1/coinly/auth/refresh`): Renew access tokens.
- **Change password** (`PUT /api/v1/coinly/auth/change-password`): Securely update password.
- **Rate limit**: Login and refresh share 10 requests per minute for each client IP. After that, they answer 429.
- There is no public registration: user accounts are not created through the API. The first user is created on startup from the configuration.
- Ready for role-based authorization integration.

### Wallets

- **Wallet management**: Create, list, get by ID, update, archive, and reactivate. Each wallet has a single balance.
- **Wallet types**: Daily (cash, bank accounts, digital wallets used to pay) or Savings (money set aside, with a purpose: emergency fund, occasional expenses, a specific goal, long term, or general).
- Savings wallets receive income and transfers, but can't pay expenses, back an immediate payment method, or go below zero.
- **Transfers between wallets** (`POST /api/v1/coinly/wallets/transfer`): Move money between two wallets with the same currency. Setting money aside is a transfer to a savings wallet.
- **Balance adjustment** (`PUT /api/v1/coinly/wallets/{id}/balance`): Set the real balance; the difference stays in the history. It doesn't count as income or expense.
- **Operation history** (`GET /api/v1/coinly/wallets/{id}/history`): Signed amount of each operation, with the other wallet in a transfer.
- Only wallets with a zero balance and no active payment methods can be archived. Their history is kept.

### Transactions

- **Record** (`POST /api/v1/coinly/transactions`): Record an income or an expense that already happened. An income goes into a wallet at once. An expense takes a payment method, whose type decides the rest: an immediate method pays it at once from its wallet, and a credit method leaves it pending with its max payment date.
- **Plan** (`POST /api/v1/coinly/transactions/planned`): Write down an income or an expense that is expected to happen. It doesn't change any balance, and doesn't count as spent in a budget.
- **Confirm** (`PUT /api/v1/coinly/transactions/{id}/confirm`): Turn a planned transaction into a real one, with its actual date and amount.
- **Discard** (`DELETE /api/v1/coinly/transactions/{id}`): Delete a planned transaction that won't happen.
- **Statuses**: Planned, Pending, Paid, Voided.
- **Edit** (`PUT /api/v1/coinly/transactions/{id}`): Everything in a planned or pending transaction; only the description, subcategory, and notes in a paid one.
- **Pay transactions** (`PUT /api/v1/coinly/transactions/pay`): Pay one or more transactions from a wallet.
- **Undo payment** (`PUT /api/v1/coinly/transactions/{id}/undopayment`): Return a paid credit expense to Pending. The money goes back to its wallet.
- **Void** (`PUT /api/v1/coinly/transactions/{id}/void`): Cancel a pending or paid transaction registered by mistake. The money goes back, and both operations stay in the wallet history.
- **Filtered listing**: By transaction date range, status, type, category, subcategory, payment method, and wallet. Voided transactions are hidden unless they are asked for, and overdue ones are flagged.

### Budgets

Everything here is a monthly amount that repeats until it changes or ends: it is set once, not every year. Changing it from a month on keeps the previous months as they were.

- **Monthly budgets** (`/api/v1/coinly/budgets`): An amount for each fixed or variable subcategory. The list of a month (`GET /api/v1/coinly/budgets?month=2026-12-01`) shows what was spent and what is left, added up by category and currency, and what was spent without a budget.
- **Spending by purchase date**: An expense counts in the month it was bought, whether it is paid or pending. It is added up on every query, so it also includes expenses recorded before the budget and any later correction.
- **Annual goals** (`/api/v1/coinly/annualgoals`): A yearly amount for each occasional subcategory, split into what to set aside each month for the rest of the year.
- **Savings contributions** (`/api/v1/coinly/contributions`): What to move every month to each savings wallet, compared with what was contributed and withdrawn.
- **Expected income** (`/api/v1/coinly/expectedincomes`): What is expected every month, in each currency.
- **Plan of a month** (`GET /api/v1/coinly/plan?month=2026-12-01`): Expected income, fixed and variable expenses, occasional contributions, and savings, next to what happened, and what is left. One plan per currency.
- Archiving a subcategory, a category, or a wallet ends its budget, goal, or contribution. Past months don't change.

### Categories

- **Category management**: Create, list, get by ID, update, archive, and reactivate. A category is for income or for expenses.
- **Subcategories**: Transactions point to a subcategory, which can move to another category of the same type.
- **Budget type**: Each expense subcategory is fixed, variable, or occasional, which decides how it is budgeted.
- **Starter catalog** (`POST /api/v1/coinly/categories/catalog`): Suggested categories and subcategories for a new user, with their budget type.
- **Icon and color**: Per-category customization for UI.

### Payment Methods

- **Payment method management**: Create, list, get by ID, update, archive, and reactivate.
- **Payment method type**: Immediate (linked to a wallet, the expense is paid when recorded) or Credit (no wallet, with a statement cutoff day and a payment day).
- **Default method**: Endpoint to set a method as default (`PUT /api/v1/coinly/methods/{id}/default`).
- Archived methods are kept in past expenses but can't be used in new ones.

### Dashboard and Insights

- **Dashboard** (`GET /api/v1/coinly/dashboard?today=2026-12-29`): Everything the home screen needs in one call. `today` is the person's local date; without it, the UTC one is used.
  - **What is left**, in each currency: the money in daily wallets minus everything owed on credit, with the debt of each payment method. Savings are shown apart.
  - **Spending of the month**, in each currency: total and by category, by purchase date, paid or pending.
  - **What is coming**: planned transactions and credit payments of the next 60 days, with the overdue ones first. The purchases of one payment method due on the same date are a single payment.
  - **Active wallets**, with their balance, type, and purpose.
- Nothing is stored: every figure is added up on each query, so it is always up to date.

### User Profile

- **Get profile** (`GET /api/v1/coinly/users/me`): Authenticated user data.
- **Update profile** (`PUT /api/v1/coinly/users/me`): Update first and last name.

### Operations

- **Health check** (`GET /health`): Tells whether the API can work, database included. For monitoring.
- **Liveness** (`GET /alive`): Tells only whether the API is running. For whatever restarts the container, so a database outage doesn't restart a healthy API. Both are outside the `/api/v1/coinly` prefix.
- **Outbox**: A background job delivers domain events every `Outbox:IntervalInSeconds`, so their effects are not immediate. Only user events exist today, and nothing reacts to them yet. A failed event is retried on the next runs, up to `Outbox:MaxAttempts` times; its last error stays in the `error` column of `coinly.outbox_messages`.

### Architecture and Quality

- **Business validations**: Rules in domain and application layers.
- **Error handling**: `Result<T>`, problem details, and global exception handlers.
- **Domain events**: For side effects, delivered through the outbox.
- **RESTful API** documented with Swagger and easy to consume.
- **Observability**: OpenTelemetry (traces, metrics, logs) with OTLP (Seq in Docker).
- **Architecture tests**: The test suite fails when a layer dependency or a naming convention is broken.

## Installation

### Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- PostgreSQL (local or container)
- Optional: Docker and Docker Compose to run the full stack

### Initial setup

1. **Clone the repository**

   ```bash
   git clone https://github.com/gerardogarnica/aurora-coinly-api.git
   cd aurora-coinly-api
   ```

2. **Restore dependencies**

   ```bash
   dotnet restore "Aurora Coinly.slnx"
   ```

3. **Set the JWT signing key**

   The API doesn't start without a key of at least 32 bytes; the placeholder in `appsettings.Development.json` is too short. Keep the real one in user secrets, so it is never committed:

   ```bash
   dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)" --project src/Aurora.Coinly.Api
   ```

4. **Set the first user**

   There is no registration, so the API creates the first user on startup if it doesn't exist. Choose its email and password:

   ```bash
   dotnet user-secrets set "Bootstrap:FirstUserEmail" "you@example.com" --project src/Aurora.Coinly.Api
   dotnet user-secrets set "Bootstrap:FirstUserPassword" "<password>" --project src/Aurora.Coinly.Api
   ```

### Option A: Run the API directly

1. **Start PostgreSQL**. If you don't have one, use the container from Docker Compose:

   ```bash
   docker compose up -d aurora.coinly.database
   ```

2. **Run the API**. The default connection string only works inside Docker Compose, so override it with an environment variable:

   ```bash
   export ConnectionStrings__AuroraCoinlyConnection="Host=localhost;Port=5432;Database=auroracoinly;Username=postgres;Password=postgres"
   dotnet run --project src/Aurora.Coinly.Api
   ```

   In PowerShell, set it with `$env:ConnectionStrings__AuroraCoinlyConnection = "..."`. Don't store it in user secrets: the Docker Compose container reads them too, and `localhost` doesn't reach the database from there.

Migrations are applied on startup.

### Option B: Run with Docker Compose

```bash
docker compose up -d
```

The API will be available at `http://localhost:5000` and `https://localhost:5001`, PostgreSQL on port 5432, and Seq (logs and traces) at `http://localhost:8080`.

The Compose files are set up for Windows: the container reads your user secrets and the HTTPS development certificate from `%APPDATA%`. Visual Studio creates the certificate; without it, export one first:

```bash
dotnet dev-certs https -ep "$APPDATA/ASP.NET/Https/Aurora.Coinly.Api.pfx" -p "<password>"
dotnet user-secrets set "Kestrel:Certificates:Development:Password" "<password>" --project src/Aurora.Coinly.Api
```

## Usage

1. Open in your browser: **http://localhost:5000/swagger** (or the URL configured in your environment).
2. Use the Swagger documentation to explore the endpoints under the `/api/v1/coinly` prefix. It is only available in Development and Staging.
3. For protected endpoints, call `auth/login` first, then paste the access token in the **Authorize** button of Swagger, or send it in the `Authorization: Bearer <token>` header. With the Development settings, access tokens last one minute.
4. Check that the service is up with `GET /alive`, and that it reaches the database with `GET /health`.

## Deployment and Releases

- **CI/CD** (`.github/workflows/build.yml`): every push to `staging` or `main` builds the solution, runs the tests, publishes the image to `ghcr.io/gerardogarnica/aurora-coinly-api` (`:staging` or `:production`, plus `:<commit sha>`), and triggers the Dokploy deploy for that environment. Pull requests only build and test.
- **Releases**: the version lives in `Directory.Build.props` (`<Version>`). Pushing a matching `vX.Y.Z` tag on a commit already deployed from `main` tags that same image as `:X.Y.Z` and `:X.Y`, without rebuilding or deploying.
- **Migrations**: applied on startup in every environment, so deploying a release also changes its database. Back up the production database first. The API doesn't start if a migration fails. To apply them by hand, set `Database__ApplyMigrationsOnStartup` to `false` and use a script that you can review first:

  ```bash
  dotnet ef migrations script --idempotent --project src/Aurora.Coinly.Infrastructure --startup-project src/Aurora.Coinly.Api --output migrations.sql
  ```

- **Configuration**: `appsettings.json` has no environment values, so each deployed environment sets these variables:

  | Variable | Value |
  |----------|-------|
  | `ASPNETCORE_ENVIRONMENT` | `Staging` or `Production` |
  | `ConnectionStrings__AuroraCoinlyConnection` | PostgreSQL connection string |
  | `Jwt__Key` | Random value of at least 32 bytes, different in each environment |
  | `Jwt__Issuer`, `Jwt__Audience` | Token issuer and audience |
  | `Jwt__LifeTimeInMinutes` | Access token lifetime |
  | `Jwt__RefreshTokenExpirationDays` | Refresh token lifetime |
  | `Bootstrap__FirstUserEmail`, `Bootstrap__FirstUserPassword` | First user, created on startup if it doesn't exist. The password can be removed afterwards |
  | `Bootstrap__FirstUserFirstName`, `Bootstrap__FirstUserLastName` | Optional: name of the first user |
  | `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | `true` behind a reverse proxy, so the rate limit sees the real client IP |
  | `Database__ApplyMigrationsOnStartup` | Optional: `false` to not migrate on startup |
  | `Outbox__IntervalInSeconds`, `Outbox__BatchSize` | How often the outbox runs and how many messages it takes each time |
  | `Outbox__MaxAttempts` | Optional: attempts for each message (5) |
  | `RateLimiting__Auth__PermitLimit`, `RateLimiting__Auth__WindowInSeconds` | Optional: login and refresh limit for each IP (10 requests in 60 seconds) |
  | `Cors__AllowedOrigins__0` | Frontend origin (`__1`, `__2`... for more) |
  | `OTEL_EXPORTER_OTLP_ENDPOINT`, `OTEL_EXPORTER_OTLP_PROTOCOL` | Optional: where to send telemetry |

  The connection string and the `Jwt`, `Outbox` and `RateLimiting` values are validated on startup: the API doesn't start if one is missing or wrong. The container listens on port 8080.

## Project Structure

Aurora Coinly follows Clean Architecture:

| Layer | Project | Contents |
|-------|---------|----------|
| **Domain** | `Aurora.Coinly.Domain` | Entities, value objects, business rules, domain events, enums (TransactionType, TransactionStatus, BudgetType, SavingsPurpose, WalletType, etc.). |
| **Application** | `Aurora.Coinly.Application` | Use cases, DTOs, FluentValidation validators, infrastructure interfaces. |
| **Infrastructure** | `Aurora.Coinly.Infrastructure` | DbContext, EF configurations, migrations, JWT, password hashing, Outbox implementation, time services. |
| **API** | `Aurora.Coinly.Api` | Minimal endpoints, middlewares, Swagger, observability, global exception handling. |
| **Tests** | `Aurora.Coinly.Domain.UnitTests` | Entity behavior, value objects, and domain events. |
| **Tests** | `Aurora.Coinly.ArchitectureTests` | Layer dependencies and project conventions. |

## Roadmap and Upcoming Releases

Planned features and improvements for future versions:

### Upcoming releases

- **Reports**: Income and expenses month by month, period comparisons, and projections.
- **AI integration**: Category suggestions, spending pattern detection, natural-language summaries.
- **Transaction templates**: Recurring templates for income and expenses (subscriptions, payroll, etc.).
- **Data export**: CSV/Excel export of transactions and summaries by date range.
- **Multi-currency**: Explicit support for multiple currencies and conversion in summaries.
- **Reminders and notifications**: API or integration for pending payment reminders and budget alerts.
- **Savings goals**: Goals per wallet or global with progress and target dates.
- **Bank reconciliation**: Import movements (CSV/OFX) and reconcile with transactions.
- **Versioned public API**: Routes already start with `/api/v1`; still missing, support for several versions at once and breaking-change documentation.
- **E2E tests**: End-to-end test suite against the API for regression and contracts.

### Under consideration

- Support for multiple users per “household” or shared accounts.
- Bank or aggregator integrations (Open Banking) when the ecosystem allows.

## Contributing

Contributions are welcome. Please follow the [Code of Conduct](CODE_OF_CONDUCT.md).

1. Fork the repository.
2. Create a branch from `staging` (`git checkout -b feature/your-feature-name origin/staging`).
3. Commit your changes (`git commit -m 'Add some feature'`).
4. Push to the branch (`git push origin feature/your-feature-name`).
5. Open a Pull Request against `staging`.

Before submitting, make sure the solution builds and the tests pass. Warnings are treated as errors.

```bash
dotnet build "Aurora Coinly.slnx"
dotnet test "Aurora Coinly.slnx"
```

## License

This project is licensed under the MIT License. See the `LICENSE` file for details.

## Contact

- **Author**: Gerardo Garnica  
- **Email**: [gerardo.garnica@gmail.com](mailto:gerardo.garnica@gmail.com)  
- **GitHub**: [@gerardogarnica](https://github.com/gerardogarnica)

## Acknowledgements

- [othneildrew's Best-README-Template](https://github.com/othneildrew/Best-README-Template) for inspiration.
- The open-source community for continuous support and contributions.
