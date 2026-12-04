# NexaStore backend

The backend is a .NET 10 modular monolith split into Domain, Application,
Infrastructure, and API projects. PostgreSQL is the transactional source of
truth for catalog, customer, cart, order, and inventory data.

## Configuration

Set the connection string outside source control:

```powershell
$env:ConnectionStrings__NexaStore = "Host=localhost;Port=5432;Database=nexastore;Username=nexastore;Password=NexaStore_Local_2026!"
```

The Docker API profile can apply committed EF Core migrations and idempotent seed
data when `Database__ApplyMigrationsOnStartup=true`. The Visual Studio profile
keeps automatic migration application disabled. Neither profile generates
migration source files.

After an intentional EF model change, create the migration first:

```powershell
dotnet ef migrations add <MigrationName> --project backend/NexaStore.Infrastructure --startup-project backend/NexaStore.Api
```

Inspect and commit the generated migration, designer, and model snapshot. Apply
them separately with `dotnet ef database update`; see the
[local development guide](local-development.md).

## Run with .NET

```powershell
dotnet restore NexaStore.sln
dotnet run --project backend/NexaStore.Api/NexaStore.Api.csproj
```

Swagger is available at `http://localhost:5175/swagger` in Development.

Health endpoints:

- `/health/live` verifies that the process is running.
- `/health/ready` verifies PostgreSQL connectivity.
- `/health` retains the combined health endpoint.

## Run locally with PostgreSQL in Docker

Copy `.env.example` to `.env`, replace the development password, start only
PostgreSQL, and run the API with the Visual Studio `api` profile:

```powershell
docker compose up -d postgres
```

The local API is exposed at `http://localhost:5175`. PostgreSQL data is retained
in the `nexastore-postgres` named volume. See the
[local development guide](local-development.md) for secrets and migrations.

## Verification

```powershell
dotnet build NexaStore.sln
dotnet test NexaStore.sln
dotnet ef migrations has-pending-model-changes `
  --project backend/NexaStore.Infrastructure `
  --startup-project backend/NexaStore.Api
```

Order creation and cancellation run within resilient database transactions.
Inventory and orders use PostgreSQL's `xmin` system column for optimistic
concurrency. No credentials are stored in committed configuration files.
