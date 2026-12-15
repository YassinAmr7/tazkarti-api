# Tazkarti API

Backend for Tazkarti, a ticket reservation system. Guests browse events, clients pick seats on a seat map and book them, and admins manage events and follow sales.

Built with ASP.NET Core (.NET 11), EF Core and PostgreSQL, with JWT authentication.

Request and response details for every endpoint are in [API_CONTRACT.md](API_CONTRACT.md).

## Features

- Registration (always as Client), login with JWT, and a profile endpoint
- Public events catalog with search by title or location, category and date filters, and server-side paging
- Seat map per event, generated automatically from the number of rows and seats per row
- Booking one or more seats, with the total calculated on the server
- Double-booking protection: two people booking the same seat at the same moment cannot both succeed
- Booking history and cancellation, which frees the seats again
- Admin portal: create, edit and deactivate events, list every booking, and revenue and occupancy statistics
- Role-based protection on every endpoint (Guest, Client, Admin)

## Tech stack

| Part | Used |
|---|---|
| Framework | ASP.NET Core Web API, .NET 11 |
| Database | PostgreSQL, accessed with Entity Framework Core (code-first migrations) |
| Authentication | JWT bearer tokens, passwords hashed with BCrypt |
| API documentation | Swagger (Swashbuckle) |

## Requirements

- .NET SDK 11: https://dotnet.microsoft.com/download
- PostgreSQL 15 or newer (we use pgAdmin 4 to look at the data)

## Quick setup

Clone the repository, then run the setup script from the repository root. It checks the .NET SDK, restores the packages and tools, asks for your PostgreSQL password, saves the connection string in user-secrets and creates the database.

Windows (PowerShell):

```powershell
git clone https://github.com/YassinAmr7/tazkarti-api.git
cd tazkarti-api
powershell -ExecutionPolicy Bypass -File .\scripts\setup.ps1 -Run
```

macOS, Linux or Git Bash:

```bash
git clone https://github.com/YassinAmr7/tazkarti-api.git
cd tazkarti-api
./scripts/setup.sh --run
```

Without `-Run` / `--run` the script only sets things up. The database name, user, host and port can be changed: run `Get-Help .\scripts\setup.ps1` or read the top of `scripts/setup.sh`.

The API then runs at `http://localhost:5248`, and Swagger opens at `http://localhost:5248/swagger`. To try protected endpoints in Swagger, log in, click Authorize and paste the token.

## Manual setup

The same steps as the script, by hand:

```bash
cd Tazkarti.API
dotnet restore
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=TazkartiDb;Username=postgres;Password=<your-password>"
dotnet run --launch-profile http
```

The connection string is kept in user-secrets so passwords never end up in the repository. In Development the app applies pending migrations and seeds the database on startup. To apply migrations by hand instead, run `dotnet ef database update`.

### Seeded accounts and demo data

| Role | Email | Password |
|---|---|---|
| Admin | admin@tazkarti.com | Admin@123 |
| Client | client@tazkarti.com | Client@123 |

The seed also adds 19 demo events across all 8 categories, each with an image and its seats.

### Adding a migration

```bash
cd Tazkarti.API
dotnet ef migrations add <Name> --output-dir Data/Migrations
```

### Testing double booking

With the API running, this sends 20 booking requests for the same seat at once. Exactly one must succeed:

```bash
./scripts/race-test.sh <eventId> <seatId> [requests]
```

## API endpoints

All routes start with `/api`. Protected routes need the header `Authorization: Bearer <token>`.

| Method | Route | Access | Description |
|---|---|---|---|
| POST | /api/auth/register | Public | Create a Client account and receive a token |
| POST | /api/auth/login | Public | Log in and receive a token |
| GET | /api/auth/profile | Logged in | The current user's profile |
| GET | /api/events | Public | Upcoming active events: search, category, date range, paging |
| GET | /api/events/{id} | Public | Event details with total and available seats |
| GET | /api/events/{id}/seats | Public | Seat map of an event |
| POST | /api/bookings | Client | Book one or more seats |
| GET | /api/bookings/my | Client | The client's bookings, newest first, with paging and a status filter |
| GET | /api/bookings/{id} | Client (own) or Admin | One booking |
| PATCH | /api/bookings/{id}/cancel | Client (own) or Admin | Cancel a booking and free its seats |
| GET | /api/admin/events | Admin | All events, including inactive ones |
| GET | /api/admin/events/{id} | Admin | One event, for the edit form |
| POST | /api/admin/events | Admin | Create an event and generate its seats |
| PUT | /api/admin/events/{id} | Admin | Edit an event |
| PATCH | /api/admin/events/{id}/status | Admin | Deactivate or reactivate an event |
| GET | /api/admin/bookings | Admin | All bookings with the client's name and email, with filters and paging |
| GET | /api/admin/stats | Admin | Revenue, bookings, tickets sold and occupancy per event |

Common rules:

- List endpoints take `pageNumber` (default 1) and `pageSize` (default 10, max 50) and return `{ items, totalItems, pageNumber, pageSize, totalPages }`.
- Errors use the ProblemDetails format `{ status, title, detail }`. Validation errors also include `errors` per field.
- Status codes: 400 invalid input, 401 not logged in, 403 wrong role or not your booking, 404 not found, 409 conflict (for example a seat that is already booked).

## Configuration

| Key | Location | Notes |
|---|---|---|
| ConnectionStrings:DefaultConnection | user-secrets | Set by the setup script |
| Jwt:Key | appsettings.Development.json | Dev key only, at least 32 characters. Override it in production. |
| Jwt:Issuer, Jwt:Audience, Jwt:ExpiryMinutes | appsettings.json | Tokens last 120 minutes |
| Cors:AllowedOrigins | appsettings.json | Browser origins allowed to call the API. Default is http://localhost:5173 |
| InitializeDatabase | appsettings.json | `true` applies migrations and seeds demo data on startup. Always on in Development |
| EnableSwagger | appsettings.json | `true` serves Swagger outside Development |

Any of these can also be set as an environment variable, with `__` in place of `:` (for example `Jwt__Key`).

## Package manifests

| File | Contents |
|---|---|
| `Tazkarti.API/Tazkarti.API.csproj` | Target framework (.NET 11) and NuGet packages: EF Core with the Npgsql PostgreSQL provider, EF Core design tools, JWT bearer authentication, BCrypt.Net-Next and Swashbuckle |
| `dotnet-tools.json` | Local .NET tools, pinned versions: `dotnet-ef` for migrations |
| `Tazkarti.slnx` | Solution file that opens the project in Visual Studio or Rider |

`dotnet restore` and `dotnet tool restore` install everything listed in these files; the setup scripts run both.

## Project structure

```
tazkarti-api/
  Tazkarti.API/
    Controllers/        API endpoints: Auth, Events, Bookings, AdminEvents, Admin
    Services/           business logic (Interfaces/ and Implementations/)
    Data/               AppDbContext, seeding, sample events, migrations
    Models/Entities/    User, Event, Seat, Booking, BookingSeat
    Models/Enums/       UserRole, BookingStatus, EventCategory
    DTOs/               request and response models
    Middleware/         global exception handling
    Common/             JWT settings, paging and filter helpers, custom exceptions
    Program.cs          startup: services, authentication, CORS, Swagger, pipeline
  scripts/              setup scripts and the double-booking test
  API_CONTRACT.md       request and response details for every endpoint
```

## Database

Five tables, created by EF Core migrations:

| Table | Holds |
|---|---|
| Users | accounts with a role (Client or Admin) and a BCrypt password hash |
| Events | event details, price, category, image, seat layout and an active flag |
| Seats | one row per seat of an event, with a booked flag |
| Bookings | a reservation by a user for an event, with its total and status (Confirmed or Cancelled) |
| BookingSeats | which seats belong to which booking |

Main rules enforced by the database: unique email, unique seat position per event, non-negative prices, valid layout sizes, and no cascading deletes, so booking history is never lost. Concurrent bookings of the same seat are detected with PostgreSQL's `xmin` row version.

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
| Which events does the public catalog show? | Active events that haven't started yet |
| Event categories | Cinema, Concerts, Sports, Theatre, Conferences, Festivals, Workshops, Exhibitions |
| Event images | Optional http or https link per event |
| Page size | 10 by default, 50 max |
| Token lifetime | 120 minutes |
