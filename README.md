# Campus Events & Activities Platform

A web application where a university or student community can **publish, discover and register for events** (workshops, competitions, meetups). Built for the DEPI Full-Stack .NET capstone (Project 1).

**Stack:** HTML5 + CSS3 + JavaScript (no CSS framework) · C# / ASP.NET Core 8 Web API (JSON, with Swagger) · Entity Framework Core 8 · Microsoft SQL Server · xUnit.

## The problem
Student events are announced in scattered chats and posters. Students can't see what is on, how many seats are left, or whether they are registered. Organizers can't see who is coming.

## Target users (roles)
| Role | Can do |
|---|---|
| **Student** | Browse/search/filter events, view details and remaining seats, register, cancel, see "My registrations" with clear status |
| **Organizer** | Create, edit, publish, cancel **their own** events; see the attendee list |
| **Administrator** | Dashboard with counts, moderate (edit/cancel) **any** event, manage users (role, activate/deactivate), add categories |

## Features (MVP from the brief)
- Register, log in, log out (passwords hashed with ASP.NET Core `PasswordHasher`, cookie auth, role-based authorization)
- Browse & search events; filter by category, date range and availability; pagination
- Event details: venue, date, capacity, **remaining seats**
- Organizer: create / edit / publish / cancel / view registrations
- Student: register / cancel, status shown clearly
- Admin dashboard: user & event counts, popular events, events by category, moderation
- Business rules (enforced in the service layer **and** the database):
  - title, description, date and venue are required
  - registration blocked when the event is **full, cancelled or already ended**
  - a student cannot register for the same event twice (service check + unique index)
  - only the event **owner or an admin** can modify an event
- UX: simple consistent design, responsive (mobile/tablet/desktop), loading/empty/success/error states, field-level validation (HTML5 attributes in the browser + server messages), confirmation before destructive actions, labelled controls

## Project layout
```
/frontend                  FRONTEND: plain HTML5 pages + CSS + JavaScript (fetch) + photos, all in public/ (index.html, events.html, ..., css/style.css, js/app.js, images/)
/backend/CampusEvents.Web  BACKEND: ASP.NET Core Web API (Controllers, Services, Data/EF Core, Models)
/backend/CampusEvents.Tests xUnit tests (77)
/tests-e2e                 Browser end-to-end checks (Puppeteer, 31 checks)
/docs                      diagrams, wireframes, schema.sql, test report, screenshots, API and testing notes
```
The frontend is plain static files. It has no build step and no framework: every page is a complete `.html` file, with its header, nav, form and footer written in the HTML, that calls the backend with `fetch()` and fills the data-driven parts from JSON. `js/app.js` holds the shared helpers and one function per page. For convenience the backend also serves the static files from `frontend/public` (`UseDefaultFiles` + `UseStaticFiles` in `Program.cs`), so `dotnet run` starts everything on one URL. You can also open the same files from any static web server, as long as it forwards `/api` to the backend.

Mapping to the brief's suggested layout: `backend/CampusEvents.Web` = `/src`, `backend/CampusEvents.Tests` = `/tests`, `docs/` = `/docs`.

Architecture: **Frontend (HTML/CSS/JS)** → **Backend (one ASP.NET Core Web API)** → **SQL Server**. Inside the backend the code is still split into folders (`Controllers/` thin API endpoints, `Services/` business rules with no HttpContext, `Data/` EF Core) so the rules can be unit-tested, but it is one backend block in the architecture diagram.

## Setup
Requirements: .NET 8 SDK, SQL Server (LocalDB or full) .

```bash
git clone <your-repo-url> && cd CampusEvents
# 1. Configure the connection string (never commit secrets)
cd backend/CampusEvents.Web
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=CampusEvents;User Id=sa;Password=<your-password>;TrustServerCertificate=True"
# 2. Run - the database is created by migrations and seeded with sample data on first start
dotnet run
```
Open the URL printed in the terminal (e.g. http://localhost:5165).
Alternative to step 2's auto-migration: run `docs/database/schema.sql` in SSMS/Azure Data Studio.

### Environment variables / configuration
See `appsettings.example.json`. Any key can be overridden with an environment variable using `__` (e.g. `ConnectionStrings__DefaultConnection`).
| Key | Purpose | Default |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | SQL Server connection | LocalDB |
| `DatabaseProvider` | `SqlServer` (default). `Sqlite` is only a convenience for quick demos | `SqlServer` |
| `Seed:SampleData` | Insert fictional demo data on first run | `true` |
| `Seed:AdminPassword` | Password for the seeded admin. Set it with `dotnet user-secrets`; the app refuses to start without it outside Development | `Admin12345` in `appsettings.Development.json` (demo only) |

### Demo accounts (fictional, seeded)
| Role | Email | Password |
|---|---|---|
| Admin | admin@campus.test | Admin12345 |
| Organizer | nour@campus.test / omar@campus.test | Organizer123 |
| Student | salma@campus.test (and youssef, mariam, ahmed, hana @campus.test) | Student123 |

## Tests
```bash
dotnet test
```
77 unit tests cover successful paths, invalid input, missing records, permission failures and edge cases. See `docs/test-report.txt` (full output) and `docs/TESTING.md`.

## API documentation
Swagger UI at `/swagger` (Development). Endpoints, examples and error codes: `docs/API.md`.

## Documentation
- `docs/diagrams/` use case, ERD (Chen notation) + `schema.png` (tables, PK/FK), class, architecture, 3 sequence diagrams (PNG + source)
- `docs/database/schema.sql` full SQL Server schema script (generated from the EF migration)
- `docs/wireframes/` low-fidelity wireframes; `docs/screenshots/` high-fidelity UI screens
- `docs/USER_STORIES.md`, `docs/TESTING.md`
- `docs/REQUIREMENTS-CHECKLIST.md` every line of the DEPI brief mapped to where it is done
- Repository: https://github.com/kh7iuop/Campus-Events-Activities-Platform (public). Branch, collaborator and Pull Request steps: `docs/REQUIREMENTS-CHECKLIST.md` section 5.4
- UI/UX design: the wireframes and the exported high-fidelity screens are what exists today. No Figma file has been created yet.

## Screenshots
| | |
|---|---|
| ![Home](docs/screenshots/01-home.jpg) | ![Events](docs/screenshots/02-events.jpg) |
| ![Event details](docs/screenshots/03-event-details.jpg) | ![Admin dashboard](docs/screenshots/10-admin.jpg) |

## Known limitations
- Development and automated checks here ran on SQLite (same EF model). The SQL Server migration/script is generated from the same model but was not executed on a live SQL Server in the build environment: run it once on your machine before the demo and tell your team if anything differs.
- Two students registering for the *last* seat at exactly the same moment: the unique index stops duplicates, but a strict seat-count lock (row versioning / serializable transaction) is a documented next step.
- No email notifications, payments, chat or AI features (out of scope per the brief).
- Cancelling an event keeps registrations for the record; students are not notified.
- Time zone: dates are stored and shown as local server time.
- Figma: the design is delivered as wireframes (`docs/wireframes/`) and exported high-fidelity screens (`docs/screenshots/`). No Figma file has been created yet; that needs the team's own Figma account.
