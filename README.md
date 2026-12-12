# Robert Hotel – Hotel Management

![.NET 9](https://img.shields.io/badge/.NET-9-512BD4)
![SQL Server](https://img.shields.io/badge/SQL%20Server-2025-CC2927)
[![CI](https://github.com/Robert-Andries/Hotel-Management/actions/workflows/pipeline.yml/badge.svg?branch=main)](https://github.com/Robert-Andries/Hotel-Management/actions/workflows/pipeline.yml)

[![Quality gate status](https://sonarcloud.io/api/project_badges/measure?project=Robert-Andries_Hotel-Management&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=Robert-Andries_Hotel-Management)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=Robert-Andries_Hotel-Management&metric=coverage)](https://sonarcloud.io/summary/new_code?id=Robert-Andries_Hotel-Management)

A hotel management system built with **Clean Architecture** and **Domain-Driven Design** in .NET 9. It has two
front ends that share one domain and one application layer:

- an **ASP.NET Core MVC website** where guests find the best room for their dates and book it;
- a **WPF desktop app** where staff manage rooms, clients and bookings, and check guests in and out.

The project goes beyond CRUD. Business rules live in the domain, bookings that overlap are prevented even when
two requests arrive at the same moment, side effects run through domain events, and a CI pipeline with quality
gates checks every change.

**Web interface (guests)**

| Home | Room search | Confirm booking | Booking confirmed |
|---|---|---|---|
| ![Home](docs/images/web-home.png) | ![Room search](docs/images/web-search.png) | ![Confirm booking](docs/images/web-confirm.png) | ![Booking confirmed](docs/images/web-success.png) |

**Desktop interface (staff)**

| Bookings | Rooms | Clients |
|---|---|---|
| ![Bookings](docs/images/wpf-bookings.png) | ![Rooms](docs/images/wpf-rooms.png) | ![Clients](docs/images/wpf-clients.png) |

| Add room | Add client |
|---|---|
| ![Add room](docs/images/wpf-add-room.png) | ![Add client](docs/images/wpf-add-client.png) |

## Features

- **Online booking (web)**: a guest enters their details, dates, room type and the features they want. The site
  finds the cheapest available room that matches, shows the full price, and books it. A guest account is created
  automatically the first time an email is used.
- **Booking management (desktop)**: staff see all bookings, filter out completed ones and move a booking through
  its lifecycle (check-in, check-out).
- **Room management (desktop)**: rooms with type, floor and number, nightly price and currency, amenities, status
  and rating. Staff add rooms and take a room out of maintenance once it is ready again.
- **Client management (desktop)**: search clients with paging, add clients, see a client's details and create a
  booking for them from the rooms available in the chosen period.
- **Pricing**: the price is the nightly rate times the number of nights, plus a percentage for each amenity
  (for example +5% for a mountain or garden view, +3% for pet friendly).
- **Reviews**: adding or updating a review recalculates the room's rating summary (domain and application layers).

## Tech Stack

**Backend**
- .NET 9, C#
- EF Core 9 with SQL Server
- MediatR (CQRS commands, queries and domain event handlers)
- Serilog, AspNetCoreRateLimit

**Front ends**
- ASP.NET Core MVC with Razor views and Bootstrap (guests)
- WPF with MVVM, dependency injection and a dialog service (staff)

**Testing**
- xUnit, FluentAssertions, Moq
- NetArchTest (architecture rules)
- Reqnroll (BDD scenarios in Gherkin)
- `WebApplicationFactory` with the EF Core in-memory provider (integration tests)
- Microsoft Playwright (end-to-end tests of the website)
- Coverlet, ReportGenerator

**Infrastructure**
- Docker and Docker Compose (website and SQL Server 2025)
- GitHub Actions, SonarQube Cloud, Snyk

## Architecture

```mermaid
flowchart LR
    GUEST["Guest<br/>browser"]
    STAFF["Staff<br/>desktop"]

    subgraph PRES["Presentation"]
        direction TB
        WEB["HM.Presentation.WebUI<br/>ASP.NET Core MVC"]
        WPF["HM.Presentation.WPF<br/>MVVM"]
    end

    subgraph CORE["Core"]
        direction TB
        APP["HM.Application<br/>commands · queries · event handlers"]
        DOM["HM.Domain<br/>entities · value objects · domain events"]
        APP --> DOM
    end

    INF["HM.Infrastructure<br/>EF Core · repositories"]
    DB[("SQL Server")]

    GUEST --> WEB
    STAFF --> WPF
    WEB -- "MediatR" --> APP
    WPF -- "MediatR" --> APP
    INF --> APP
    INF --> DB
```

- **Dependencies point inwards.** The domain depends on nothing; the application layer depends only on the
  domain; infrastructure implements the interfaces the inner layers define (`IBookingRepository`,
  `IUnitOfWork`, `ITime`, …).
- **Both front ends use the same use cases.** The website and the desktop app send the same MediatR commands and
  queries, so a rule written once applies to both.
- **Boundaries are checked by tests.** NetArchTest architecture tests fail the CI run if a layer references a layer
  it must not, or if naming conventions are broken.

### Booking lifecycle

Allowed transitions are defined once in the `Booking` aggregate; any other transition returns an error.

```mermaid
stateDiagram-v2
    [*] --> Reserved
    Reserved --> CheckedIn
    Reserved --> Cancelled
    CheckedIn --> Completed
    Completed --> [*]
    Cancelled --> [*]
```

### Room status

The room follows its bookings through domain events: reserving a booking reserves the room, check-in occupies it,
check-out sends it to maintenance, and staff make it available again when it is ready.

```mermaid
stateDiagram-v2
    [*] --> Available
    Available --> Reserved: booking reserved
    Reserved --> Occupied: guest checked in
    Available --> Occupied: guest checked in
    Occupied --> Maintenance: guest checked out
    Maintenance --> Available: maintenance finished
    Reserved --> Available: booking cancelled
```

## Engineering Highlights

**Overlapping bookings are impossible, even under concurrency**
Checking for an overlap before saving is not enough: two requests can both pass the check before either one saves.
Each `Room` carries a `Version` concurrency token that changes whenever a booking is made for it. When two bookings
for the same room are saved at the same time, the second save fails with a `DbUpdateConcurrencyException` and its
insert is rolled back. Because the token guards the whole room rather than specific dates, the losing request is
not necessarily an overlap: it reloads the room and repeats the overlap check once, then either retries the save or
fails with `Booking.Overlapping` (see `NewBookingSaver`).

**Rules live in the domain**
Business rules are enforced inside the aggregates and value objects, so every entry point goes through them.
For example, `Booking.Reserve` rejects a stay that starts in the past, `DateRange` rejects an end date before the
start date, `Room.Create` rejects a non-positive price, and `Booking.CheckOut` is only possible after a check-in.
Value objects such as `Money`, `Email`, `PhoneNumber` and `DateRange` validate themselves when created.

**Errors are values, not exceptions**
Domain and application operations return a `Result` or `Result<T>` with a typed `Error`
(`BookingErrors.Overlapping`, `RoomErrors.NoneAvailable`, …) instead of throwing, so expected failures are part of
each method's signature and the caller decides how to show them.

**Side effects through domain events**
Aggregates raise domain events (`BookingReserved`, `BookingCheckedIn`, `BookingCheckedOut`, `BookingCanceled`,
`ReviewCreated`, …). `ApplicationDbContext` publishes them through MediatR before saving, and their handlers update
the room's status or rating with the same `DbContext`, so the change and its side effects are saved together.

**Best room search**
`FindBestRoomQuery` excludes rooms under maintenance and rooms with a booking that overlaps the requested dates,
keeps only those that have every requested feature, and returns the cheapest one with its full price for the stay.

**Rate limiting**
The website limits each IP address to 100 requests every 15 minutes and answers **429 Too Many Requests** beyond
that. The rules are in `appsettings.json` (`IpRateLimiting` section).

**Testing**

| Suite | Tests |
|---|---|
| Unit (domain and application handlers, Moq) | 70 |
| Integration (`WebApplicationFactory`, EF Core in-memory) | 23 |
| Architecture (layer dependencies, domain rules, naming) | 9 |
| BDD (Reqnroll scenarios) | 2 |
| End-to-end (Playwright, website) | 2 |

**CI and code quality**
Every push and pull request to `main` builds the solution in Debug and Release, runs the tests with coverage, sends
the analysis to SonarQube Cloud, fails if line coverage drops below 50% and scans the NuGet dependencies with Snyk.

## Getting Started

### Prerequisites
- .NET 9 SDK
- Docker Desktop
- Windows, for the WPF desktop app
- An IDE (Visual Studio, JetBrains Rider or VS Code)

### 1. Clone the repository

```bash
git clone https://github.com/Robert-Andries/Hotel-Management.git
cd Hotel-Management
```

### 2. Start the website and the database

The compose file in `HM/Hotel Management App` starts the website and SQL Server. The website serves HTTPS with a
development certificate that it expects at `%USERPROFILE%\.aspnet\https\hotelcertification.pfx` with the password
`123ABC`. Create it once:

```powershell
dotnet dev-certs https -ep "$env:USERPROFILE\.aspnet\https\hotelcertification.pfx" -p 123ABC
dotnet dev-certs https --trust
```

Then start the containers:

```powershell
cd "HM/Hotel Management App"
docker compose up -d --build
```

| Service    | Address                  |
|------------|--------------------------|
| Website    | http://localhost:5000 and https://localhost:5001 |
| SQL Server | localhost:1433 (sa / Password123!, database `HotelManagementDb`) |

Database migrations are applied automatically when the website starts in the Development environment, so no manual
migration step is needed. The database starts empty: add rooms from the desktop app before searching on the
website.

To run the website outside Docker, start only the database with `docker compose up -d sqlserver` and point the
connection string at `localhost`:

```powershell
$env:ConnectionStrings__Database = "Server=localhost,1433;Database=HotelManagementDb;User Id=sa;Password=Password123!;TrustServerCertificate=True;"
dotnet run --project "HM.Presentation.WebUI"
```

### 3. Start the desktop app

From `HM/Hotel Management App`: the desktop app connects to the same database (`localhost,1433`, set in `HM.Presentation.WPF/appsettings.json`).
With the SQL Server container running:

```powershell
dotnet run --project "HM.Presentation.WPF"
```

Or open `Hotel Management App.sln` and set `HM.Presentation.WPF` as the startup project.

## Testing

Unit, integration, architecture and BDD tests need no external services (integration tests use the EF Core
in-memory provider):

```powershell
dotnet test "HM/Hotel Management App/Hotel Management App.sln" --filter "FullyQualifiedName!~HM.Tests.Playwright"
```

The Playwright tests need the website running at `https://localhost:7003` and the Playwright browsers installed:

```powershell
dotnet test "HM/Hotel Management App/HM.Tests.Playwright"
```

Coverage report:

```powershell
dotnet test "HM/Hotel Management App/Hotel Management App.sln" --collect:"XPlat Code Coverage"
reportgenerator -reports:"**/coverage.cobertura.xml" -targetdir:"coverage" -reporttypes:Html
```

## Repository Layout

```
.github/workflows/          CI pipeline (pipeline.yml)
docs/images/                Screenshots used in this README
HM/Hotel Management App/    .NET solution (Hotel Management App.sln), compose.yaml
```

## Solution Structure

| Project | Responsibility |
|---|---|
| `HM.Domain` | Entities (`Booking`, `Room`, `User`, `RoomReview`), value objects (`DateRange`, `Money`, `Email`, …), domain events, the pricing service and repository interfaces. Depends on nothing. |
| `HM.Application` | Use cases with CQRS through MediatR: commands (`CreateBookingForGuest`, `AddBooking`, `CheckInGuest`, `CheckOutGuest`, `AddRoom`, `FinishMaintenance`, `AddUser`, `AddReview`, …), queries (`FindBestRoom`, `GetAvailableRooms`, `GetAllBookings`, `GetUsers`, …) and domain event handlers. |
| `HM.Infrastructure` | EF Core `ApplicationDbContext` (also the unit of work), entity configurations, migrations, repositories and the system clock. |
| `HM.Presentation.WebUI` | ASP.NET Core MVC website for guests: room search, booking confirmation, rate limiting, automatic migrations. |
| `HM.Presentation.WPF` | WPF desktop app for staff, built with MVVM: navigation store, view models, dialog service, async commands. |
| `HM.Tests.UnitTests` | Unit tests for the domain and the application handlers. |
| `HM.Tests.IntegrationTests` | Integration tests for handlers and repositories through the real dependency injection setup. |
| `HM.Tests.ArchitecturalTests` | NetArchTest rules for layer dependencies, domain design and naming. |
| `HM.Tests.Bdd` | Reqnroll feature files and step definitions. |
| `HM.Tests.Playwright` | End-to-end browser tests of the website. |

## CI Pipeline

The GitHub Actions workflow (`.github/workflows/pipeline.yml`) runs on pushes and pull requests to `main`.

**Build and test** (Windows, Debug and Release):
- Restores and builds the solution.
- Runs all tests except the Playwright ones and collects code coverage (the infrastructure and presentation
  projects are excluded from coverage).
- In Release, sends the results to SonarQube Cloud.
- Merges the coverage reports and fails if line coverage is below 50%.

**Snyk** (Linux):
- Scans the NuGet dependencies and fails on vulnerabilities of medium severity or higher.
