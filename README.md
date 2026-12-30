# Employee Digital Wallet

## Stack used
- .NET SDK 10.0.405
- ASP.NET Core / EF Core 10.0.4
- Npgsql EF provider 10.0.1
- PostgreSQL 17.12
- Angular CLI 21.2.34, Angular 21.2.28
- Node.js 25.6.1, npm 11.9.0
- xUnit 2.9.3

Node.js 24 LTS is recommended.

## Local database
Create and start PostgreSQL. The local setup used in this workspace is:

- Host: `localhost`
- Port: `5432`
- Database: `employee_wallet`
- Username: `postgres`
- Password: `postgres`

Docker alternative:

```powershell
docker compose up -d postgres
```

Create the database once:

```powershell
$env:PGPASSWORD="postgres"
& "C:\Program Files\PostgreSQL\17\bin\psql.exe" -h localhost -U postgres -d postgres -c "CREATE DATABASE employee_wallet;"
```

Apply the included migrations:

```powershell
cd backend\Wallet.Api
dotnet ef database update
```

The migration history contains the initial tables, the wallet status column, and the daily transaction summary table.

## Run the API

```powershell
cd backend\Wallet.Api
dotnet run
```

Run two instances for concurrency testing:

```powershell
dotnet run --no-launch-profile --urls http://localhost:5001
dotnet run --no-launch-profile --urls http://localhost:5002
```

Swagger is available at `http://localhost:<port>/swagger`.

## Run Angular

```powershell
cd frontend\wallet-ui
npm install
npm start
```

Open `http://localhost:4200`.

## Test logins

| Username | Password | Role |
|---|---|---|
| admin | Admin@123 | Admin |
| rahul | Emp@123 | Employee, ₹15,000 |
| priya | Emp@123 | Employee, ₹10,000 |
| amit | Emp@123 | Employee, ₹5,000 |

## Unit tests

```powershell
dotnet test backend\EmployeeWallet.slnx
```

The daily-summary test verifies counts and amounts grouped by transaction type.

## Concurrency/load test

With two API instances running, execute:

```powershell
cd backend\Wallet.LoadTest
dotnet run -- http://localhost:5001 http://localhost:5002
```

The console app creates fresh employees and runs all four required scenarios. Set `WALLET_DB` to use a different PostgreSQL connection string.

## Safety and design decisions
- PostgreSQL `SELECT ... FOR UPDATE` locks both wallet rows in ascending wallet ID order.
- Read-committed transactions and row locks prevent overspending and deadlocks across API instances.
- `RequestId` is unique per initiating user and request ID, so retries move money once.
- Wallet status is checked for sends, receives, top-ups and reversals.
- Daily transfer limits use the calendar day in `Asia/Kolkata`, converted to UTC boundaries.
- Top-ups do not count toward the daily limit.
- Reversals do not count toward the limit and do not restore transferred limit usage.
- Debit, credit, wallet balances and transaction rows are committed atomically.
- Seed data is idempotent.
- Admin users do not have wallets.
- Amounts use `decimal`, PostgreSQL `numeric(18,2)`, and reject more than two decimal places.
- The hosted daily summary service backfills completed India/IST calendar days and runs again at midnight.
- Daily summaries store transaction counts and amount totals by type; each IST date has a unique summary row.

## Incomplete / not implemented
No incomplete items.
