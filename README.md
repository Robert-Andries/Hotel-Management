# Robert Hotel – Hotel Management

![.NET 9](https://img.shields.io/badge/.NET-9-512BD4)
![SQL Server 2025](https://img.shields.io/badge/SQL%20Server-2025-CC2927)
[![CI](https://github.com/Robert-Andries/Hotel-Management/actions/workflows/pipeline.yml/badge.svg?branch=main)](https://github.com/Robert-Andries/Hotel-Management/actions/workflows/pipeline.yml)
[![Quality gate](https://sonarcloud.io/api/project_badges/measure?project=Robert-Andries_Hotel-Management&metric=alert_status)](https://sonarcloud.io/summary/new_code?id=Robert-Andries_Hotel-Management)
[![Coverage](https://sonarcloud.io/api/project_badges/measure?project=Robert-Andries_Hotel-Management&metric=coverage)](https://sonarcloud.io/summary/new_code?id=Robert-Andries_Hotel-Management)

A hotel booking system in .NET 9, built with **Clean Architecture** and **Domain-Driven Design**. It has two apps that share the same business rules and database:

- a **website** (ASP.NET Core MVC) where guests find and book a room;
- a **desktop app** (WPF) where staff manage rooms, clients and bookings.

**Website for guests**

| Home | Room search | Booking confirmation |
|---|---|---|
| ![Website home page](docs/images/web-home.png) | ![Search form with guest details, dates, room type and features](docs/images/web-search.png) | ![Reservation summary with the total price](docs/images/web-confirm.png) |

**Desktop app for staff**

| Bookings | Rooms | Clients |
|---|---|---|
| ![List of bookings with their status](docs/images/wpf-bookings.png) | ![List of rooms with amenities, status and price](docs/images/wpf-rooms.png) | ![List of clients with search and paging](docs/images/wpf-clients.png) |

**Contents:** [Features](#features) · [Tech stack](#tech-stack) · [Architecture](#architecture) · [Engineering highlights](#engineering-highlights) · [Getting started](#getting-started) · [Testing](#testing) · [CI](#ci) · [Current limitations](#current-limitations)

## Features

**Website**

- **Room search:** guests choose their dates, a room type and the features they want. The site offers the matching room with the lowest nightly rate and shows the total price.
- **Booking:** guests book without creating an account. Their client record is created on the first booking and reused for later ones with the same email.

**Desktop app**

- **Bookings:** see all bookings, hide or show the finished ones, and check guests in and out.
- **Rooms:** add rooms, see their status, and make a room available again after maintenance.
- **Clients:** search, add and view clients, and book a room for them.

The total price is the nightly rate times the number of nights, plus a percentage for each amenity the room has, such as 5% for a mountain view or 1% for WiFi.

## Tech Stack

| Area | Technologies |
|---|---|
| Application | .NET 9, MediatR, Serilog |
| Website | ASP.NET Core MVC, Razor, Bootstrap, AspNetCoreRateLimit |
| Desktop app | WPF with MVVM |
| Data | EF Core 9, SQL Server 2025 |
| Testing | xUnit, FluentAssertions, Moq, NetArchTest, Reqnroll, Playwright |
| DevOps | Docker Compose, GitHub Actions, SonarQube Cloud, Snyk |

## Architecture

```mermaid
flowchart LR
    GUEST["Guest"] --> WEB["WebUI<br/>ASP.NET Core MVC"]
    STAFF["Staff"] --> WPF["WPF<br/>desktop app"]

    subgraph CORE["Core"]
        direction LR
        APP["Application<br/>commands and queries"] --> DOM["Domain<br/>business rules"]
    end

    WEB -- "MediatR" --> APP
    WPF -- "MediatR" --> APP
    INF["Infrastructure<br/>EF Core"] --> APP
    INF --> DB[("SQL Server")]
```

Arrows between projects show which one depends on the other. Both apps call the application layer directly, so there is no separate web API between the desktop app and the database.

| Project | Contains |
|---|---|
| `HM.Domain` | Entities, value objects, domain events, pricing and repository interfaces. References no other project. |
| `HM.Application` | Commands, queries and domain event handlers (CQRS with MediatR) |
| `HM.Infrastructure` | EF Core `DbContext`, entity configurations, migrations and repositories |
| `HM.Presentation.WebUI` | The website |
| `HM.Presentation.WPF` | The desktop app |

### Booking and room status

The `Booking` aggregate defines the allowed status changes and rejects all others:

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Reserved
    Reserved --> CheckedIn
    Reserved --> Cancelled
    CheckedIn --> Completed
    Completed --> [*]
    Cancelled --> [*]
```

Each change raises a domain event, and a handler updates the room to match:

| When | The room becomes |
|---|---|
| A booking is made | Reserved |
| The guest checks in | Occupied |
| The guest checks out | In maintenance |
| Staff finish the maintenance | Available |

## Engineering Highlights

### No double bookings

Checking for an overlap before saving is not enough: two requests can both pass the check before either one saves.

To prevent this, every `Room` has a `Version` that changes with each new booking and that EF Core uses as a concurrency token. If two bookings for the same room are saved at the same time, the second save fails and nothing from it is stored.

The two bookings may still be for different dates, so the second request reloads the room and checks the overlap again. It then either saves or returns an "overlapping" error. The logic is in `NewBookingSaver`.

### Business rules in the domain

The rules live in the entities and value objects, so both apps follow them. For example:

- a booking cannot start in the past;
- a stay must end after it starts;
- a guest can check out only after checking in;
- a client must be at least 18 years old.

### Side effects through domain events

Making a booking and changing the room status are separate steps, connected by a domain event. `ApplicationDbContext` publishes the events just before saving, and the handlers use the same `DbContext`. The booking and the room status are therefore saved together or not at all.

### Errors as return values

Expected failures, such as "no room available", are returned as a `Result` with a typed error instead of being thrown as exceptions. The calling code sees that an operation can fail and decides what to show the user.

### Rate limiting

The website accepts 100 requests per IP address every 15 minutes, static files included, and answers `429 Too Many Requests` after that. The limit is set in `appsettings.json`.

## Getting Started

You need Windows (for the desktop app), the [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) and [Docker Desktop](https://www.docker.com/products/docker-desktop/). The commands are for PowerShell.

1. Clone the repository and open the solution folder. All later commands run from here:

   ```powershell
   git clone https://github.com/Robert-Andries/Hotel-Management.git
   cd "Hotel-Management/HM/Hotel Management App"
   ```

2. Create the development certificate that the website container uses for HTTPS (only once):

   ```powershell
   New-Item -ItemType Directory -Force "$env:USERPROFILE\.aspnet\https"
   dotnet dev-certs https -ep "$env:USERPROFILE\.aspnet\https\hotelcertification.pfx" -p 123ABC
   dotnet dev-certs https --trust
   ```

3. Start the website and SQL Server:

   ```powershell
   docker compose up -d --build
   ```

   The website creates the database and applies the migrations when it starts.

4. Start the desktop app and add a few rooms, because the database starts empty:

   ```powershell
   dotnet run --project HM.Presentation.WPF
   ```

5. Open https://localhost:5001 and book a room.

SQL Server listens on `localhost:1433`, with the user `sa` and the password `Password123!`. These credentials are for local development only.

<details>
<summary>Run the website without Docker</summary>

Start only the database, then point the website to it:

```powershell
docker compose up -d sqlserver
$env:ConnectionStrings__Database = "Server=localhost,1433;Database=HotelManagementDb;User Id=sa;Password=Password123!;TrustServerCertificate=True;"
dotnet run --project HM.Presentation.WebUI -- --urls "https://localhost:7003"
```

</details>

## Testing

| Project | What it checks |
|---|---|
| `HM.Tests.UnitTests` | Domain rules and application handlers |
| `HM.Tests.WPF` | View models, commands and converters of the desktop app |
| `HM.Tests.IntegrationTests` | Handlers and repositories together, on an in-memory database |
| `HM.Tests.ArchitecturalTests` | Sealed entities and domain events, naming conventions |
| `HM.Tests.Bdd` | Client creation, as Gherkin scenarios |
| `HM.Tests.Playwright` | The website in a real browser |

All tests except Playwright run without Docker or a database:

```powershell
dotnet test --filter "FullyQualifiedName!~HM.Tests.Playwright"
```

For the Playwright tests, first start the website at `https://localhost:7003`, as shown in *Run the website without Docker*. Then, in a second terminal, install the browser (only once) and run them:

```powershell
dotnet build HM.Tests.Playwright
powershell -ExecutionPolicy Bypass -File HM.Tests.Playwright/bin/Debug/net9.0/playwright.ps1 install chromium
dotnet test HM.Tests.Playwright
```

## CI

GitHub Actions runs on every push and pull request to `main`:

- builds the solution in Debug and Release and runs all tests except Playwright;
- fails if line coverage is below 50%;
- sends the code and the coverage to SonarQube Cloud;
- fails if Snyk finds a NuGet vulnerability of medium severity or higher.

## Current Limitations

- Cancelling a booking and reviewing a room exist in the code, but neither app has a screen for them yet.
- The desktop app has no sign-in, so it is meant for a trusted computer.
- Room prices can be in RON, EUR or USD, but they are not converted when rooms are compared.
