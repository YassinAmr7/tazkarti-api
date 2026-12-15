# Tazkarti API

Backend for Tazkarti, a ticket reservation system.
Built with ASP.NET Core (.NET 11), EF Core and PostgreSQL, with JWT authentication.

The React frontend is in a separate repo (tazkarti-web).

See [API_CONTRACT.md](API_CONTRACT.md) for the endpoint list, or open Swagger at `http://localhost:5248/swagger`.

## Requirements

- .NET SDK 11
- PostgreSQL 15 or newer (we use pgAdmin 4)

## Running locally

```bash
git clone https://github.com/YassinAmr7/tazkarti-api.git
cd tazkarti-api/Tazkarti.API
```

Set your local connection string. It is kept in user-secrets so passwords don't end up in the repo:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TazkartiDb;Username=postgres;Password=<your-password>"
```

Then run:

```bash
dotnet restore
dotnet tool restore
dotnet run --launch-profile http
```

In Development the app applies pending migrations and seeds the database on startup.
To apply migrations manually instead, run `dotnet ef database update`.

Swagger opens at `http://localhost:5248/swagger`. To test protected endpoints, log in, click Authorize, and paste the token.

### Seeded accounts (development only)

| Role | Email | Password |
|---|---|---|
| Admin | admin@tazkarti.com | Admin@123 |
| Client | client@tazkarti.com | Client@123 |

Three sample events with seats are also created.

### Adding a migration

```bash
dotnet ef migrations add <Name> --output-dir Data/Migrations
```

### Testing double booking

With the API running, this sends 20 booking requests for the same seat at once. Exactly one must succeed:

```bash
./scripts/race-test.sh <eventId> <seatId> [requests]
```

## Configuration

| Key | Location | Notes |
|---|---|---|
| ConnectionStrings:DefaultConnection | user-secrets | |
| Jwt:Key | appsettings.Development.json | Dev key only, at least 32 characters. Override it in production. |
| Jwt:Issuer, Jwt:Audience, Jwt:ExpiryMinutes | appsettings.json | |
| Cors:AllowedOrigins | appsettings.json | Default is http://localhost:5173 |

## Project structure

```
Tazkarti.API/
  Controllers/        API endpoints
  Services/           business logic (Interfaces/ and Implementations/)
  Data/               AppDbContext, seeding, migrations
  Models/Entities/    User, Event, Seat, Booking, BookingSeat
  Models/Enums/       UserRole, BookingStatus
  DTOs/               request and response models
  Middleware/         global exception handling
  Common/Exceptions/  custom exceptions
  Program.cs
```

## Branches

- `main` should always build and run.
- Create a branch for each task (`feature/...` or `fix/...`) and open a PR into `main`.
- Each PR needs one review before merging.
- If you change a DTO or a route, tell the team first.

## Team decisions

| Question | Decision |
|---|---|
| Database | PostgreSQL |
| Can a client cancel after the event has started? | No |
| Max seats per booking | 10 |
| What happens to bookings when an event is deactivated? | They stay confirmed. The event is hidden from the catalog and can't take new bookings. |
| Can the seat layout be edited after bookings exist? | No |
| Seat layout limits | 1 to 26 rows (A to Z), 1 to 100 seats per row |
| Page size | 10 by default, 50 max |
| Token lifetime | 120 minutes |
