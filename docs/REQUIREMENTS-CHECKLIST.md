# DEPI brief → project checklist

Every line of the brief the team pasted, matched to where it is done in this repository.
Statuses: **Done** = implemented and tested here · **Team action** = needs the team's own
GitHub/Figma account or a live demo; the steps are in section 5.4 and section 7 of this file.

---

## 1. General project expectations

| Requirement | Status | Where / how |
|---|---|---|
| Target level beginner to intermediate | Done | 5 entities, 3 roles, one complete workflow; no advanced extras |
| Authentication | Done | `AuthController` (`/api/auth/*`) + `AuthService`; cookie auth; `[Authorize]` |
| Role-aware screens | Done | every page carries the same nav in its own HTML, and `renderNav()` in `js/app.js` adds the links for the signed-in role, marks the active page and wires Log out; `[Authorize(Roles=…)]` on `AdminApiController`, the `/api/manage/*` endpoints and `/api/my-registrations`; pages show "Access denied" for the wrong role |
| CRUD where relevant | Done | Events: create / edit / publish / cancel (organizer) · registrations: create / cancel (student) · users: role change + activate/deactivate (admin) · categories: add (admin) |
| Validation | Done | rule checks in the services return per-field errors (`EventService.ValidateAsync`, `AuthService.RegisterAsync`), and the HTML5 attributes on the form fields stop empty or malformed input before the request is sent |
| Dashboard or summary view | Done | `/Admin` dashboard: users by role, events by status, active registrations, top events, events by category |
| At least one complete end-to-end business workflow | Done | Organizer creates a draft → publishes → student registers → organizer opens the attendee list → admin moderates. Automated in `tests-e2e/e2e.js` (31 checks) |

## 2. Technology track

| Requirement | Status | Where / how |
|---|---|---|
| Frontend HTML5 + CSS3 + JavaScript | Done | `frontend/public/*.html` (plain HTML5 pages), `frontend/public/css/style.css` (hand-written CSS, no framework), `frontend/public/js/app.js` (plain JavaScript) |
| Responsive pages | Done | the layout collapses to one column at 760 px (`style.css`); verified at 390 px wide by the browser checks (no horizontal overflow) |
| fetch/AJAX with a separate API | Done | The whole frontend uses `fetch()` against the JSON API in `Controllers/Api.cs` (`/api/events`, `/api/auth`, `/api/manage`, `/api/admin`); the backend is separate from the HTML files |
| Bootstrap only if approved | Done | Bootstrap is **not** used |
| Backend C# / ASP.NET Core | Done | `backend/CampusEvents.Web` — ASP.NET Core 8 Web API (JSON controllers + Swagger) |
| Controllers, services, data access organized clearly | Done | One backend project with `Controllers/` (thin API endpoints) → `Services/` (business rules, no `HttpContext`) → `Data/AppDbContext` (EF Core) |
| Database: Microsoft SQL Server | Done | `UseSqlServer` by default; `docs/database/schema.sql` is the generated SQL Server script; `Data/Migrations` |
| Relational tables, PK/FK, constraints, normalization | Done | 5 tables with primary keys, foreign keys with explicit delete behaviour, unique indexes (`Users.Email`, `Roles.Name`, `Categories.Name`, `EventRegistrations(EventId, StudentId)`), check constraints (`Capacity > 0`, `EndDate >= StartDate`). Roles and categories are separate tables (no repeating groups) |
| Data access taught in class (EF Core if covered) | Done | EF Core 8 with migrations and a seeder |
| Security: hash passwords with a framework mechanism | Done | `PasswordHasher<User>` (ASP.NET Core Identity hasher, PBKDF2) — plain passwords are never stored |
| Role-based authorization | Done | Role claims + `[Authorize(Roles = …)]`; ownership rule in `EventService.CanManage` |
| Server-side input validation | Done | Every service validates before saving; the API maps results to 400 (with `fieldErrors`) / 401 / 403 / 404 / 409 |
| Secrets in configuration / user-secrets | Done | No credential in code. `Seed:AdminPassword` must come from user-secrets or an env var (the app refuses to start without it outside Development); connection string from configuration; `appsettings.example.json` provided |
| Testing with xUnit | Done | `backend/CampusEvents.Tests` — 77 tests, all passing (`docs/test-report.txt`) |
| API documentation, examples, error codes, Swagger | Done | Swagger at `/swagger` (Development) + `docs/API.md` with request/response examples and the error-code table |
| Suggested layout `/src`, `/tests`, `/docs` | Done (equivalent) | `backend/CampusEvents.Web` = `/src`, `backend/CampusEvents.Tests` = `/tests`, `docs/` = `/docs`. The split is documented in `README.md` |

## 3. Scope boundaries

| Requirement | Status | Where / how |
|---|---|---|
| No online payment | Done | Not implemented |
| No real-time chat | Done | Not implemented |
| No AI recommendations | Done | Not implemented |
| No complex third-party integrations | Done | Only static assets: photos from Unsplash (free licence, credited in `frontend/public/images/CREDITS.md`). No third-party scripts, fonts or CDN; the type is the system font stack |
| Realistic sample data, no real personal data | Done | `Data/DbSeeder.cs` — fictional students/organizers on `@campus.test` addresses |
| Polished, fully tested MVP | Done | 77 unit tests + 31 browser checks |
| Team can explain DB design, controller flow, rules and tests | Done | the diagrams in `docs/diagrams/`, `docs/API.md`, `docs/TESTING.md` and the tables in section 5.5 cover the DB design, the controller flow, the rules and the tests |

## 4. Project 1 — Campus Events & Activities Platform

### Roles

| Requirement | Status | Where / how |
|---|---|---|
| Administrator: manages users, oversees all events | Done | `admin.html` dashboard, `admin-users.html` (role, activate/deactivate), `organizer.html` (admin sees and moderates every event), add categories |
| Organizer: creates and manages their own events | Done | `/Organizer` — create, edit, publish, cancel, attendee list; blocked from other organizers' events (403, tested) |
| Student: browses and registers or cancels | Done | `events.html`, `event.html?id=`, `my-registrations.html` |

### Core features (MVP)

| Requirement | Status | Where / how |
|---|---|---|
| Register, log in, log out | Done | `AuthController` Register / Login / Logout (`register.html`, `login.html`) |
| Browse and search; filter by category, date, availability | Done | `EventService.SearchPublishedAsync` — text search over title/description/venue, category, `From`/`To`, `AvailableOnly`, pagination |
| Event details: venue, date, capacity, remaining seats | Done | `event.html?id=` (filled from `GET /api/events/{id}`), `Event.RemainingSeats` |
| Organizer: create, edit, publish, cancel, view registrations | Done | `/api/manage/events/*` + `EventService` + `organizer.html`, `event-form.html`, `registrations.html` |
| Student: register and cancel, clear status | Done | `RegistrationService`, status shown on the event page and in "My registrations" |
| Admin dashboard: basic counts + event moderation | Done | `AdminService.GetDashboardAsync`, `admin.html`, `organizer.html` |

### Business rules

| Rule | Status | Where / how |
|---|---|---|
| Title, description, date, venue required | Done | `required` on those fields in `event-form.html` + `EventService.ValidateAsync` (field errors come back as `fieldErrors`) |
| Registration blocked when full, cancelled or ended | Done | `RegistrationService.RegisterAsync` (three explicit checks); tested |
| A student cannot register twice | Done | Service check + unique index `(EventId, StudentId)`; the index is the backstop for double-clicks |
| Only the event owner or an admin can modify an event | Done | `EventService.CanManage`, used by edit / publish / cancel / registrations; tested for another organizer and for a student |

### Suggested entities

| Entity | Status | Where |
|---|---|---|
| User | Done | `Models/Entities.cs` |
| Role | Done | `Role` table, seeded Admin / Organizer / Student |
| Event | Done | `Event` with status Draft / Published / Cancelled |
| Category | Done | `Category` table, seeded, admin can add more |
| EventRegistration | Done | `EventRegistration` with status Registered / Cancelled and timestamps |

### Example user flow

Sign in → events list → filter → details → register (capacity + duplicate checked) → organizer sees the attendee list and can change the event status. Walked through by the browser checks.

## 5. Shared engineering requirements

### 5.1 UI/UX and frontend quality

| Requirement | Status | Where / how |
|---|---|---|
| Consistent visual system (colour, type, spacing, buttons, fields, tables, status labels) | Done | CSS custom properties in `style.css`; one button/field/table/status-label set used everywhere |
| Low-fidelity wireframes | Done | `docs/wireframes/wireframes.png` (+ `.svg`, generator `wf.py`) |
| Clickable / high-fidelity design in Figma | **Team action** | High-fidelity screens are exported in `docs/screenshots/`. No Figma file exists yet; creating one needs the team's own Figma account |
| Responsive mobile / tablet / desktop | Done | Responsive grid and a media query at 760 px in `style.css` |
| Clear navigation and page titles | Done | Nav per role and a `<title>` on every page |
| Loading states | Done | each data page carries a "Loading..." block in its HTML that `showLoading()` swaps for the content, and submit buttons are disabled while a request runs |
| Empty states | Done | Events list, my registrations, organizer list, attendee list, home |
| Success messages | Done | Toast messages (`toast()` in `js/app.js`) |
| Useful error messages | Done | Field-level messages under each input, service messages ("This event is full."), "Event not found" and "Access denied" states |
| Client + server validation with field-level messages | Done | HTML5 attributes (`required`, `type=email`, `min`) on the fields in each `.html` page + service validation on the server; `showFieldErrors()` puts each message under its field |
| Accessible labels, contrast, keyboard controls | Done | `<label>` on every field, visible focus outline, semantic headings and landmarks (`header`, `main`, `nav`, `footer`) |
| Confirmation before destructive actions | Done | `confirm()` dialog before cancelling a registration or an event |
| Not default-looking CRUD | Done | Hero photo, photo cards, clean tables and stat cards |

### 5.2 Architecture and code quality

| Requirement | Status | Where / how |
|---|---|---|
| Presentation / business logic / data access separated | Done | Inside the one backend: `Controllers/` → `Services/` → `AppDbContext`; services never touch `HttpContext` |
| Reusable components/services, small functions | Done | `eventCard()` and `renderNav()` in `app.js`, service interfaces, `ServiceResult` |
| Meaningful names, consistent formatting, clear folders | Done | See `README.md` > Project layout |
| No hard-coded secrets; example configuration | Done | `Seed:AdminPassword` and the connection string come from configuration; `appsettings.example.json` |
| Authentication and authorization for the roles | Done | Cookie auth, role claims, per-action `[Authorize]` |
| Consistent error handling and server validation | Done | `ServiceResult` with `ErrorKind` mapped once in `ApiBase.Fail`; `UseExceptionHandler` + status page; API returns typed error bodies |

### 5.3 Diagrams and documentation

| Requirement | Status | Where |
|---|---|---|
| Use case diagram | Done | `docs/diagrams/usecase.png` (stick-man actors, source `usecase.py`) |
| ERD with keys and cardinalities | Done | `docs/diagrams/erd.png` (Chen notation) and `docs/diagrams/schema.png` (tables, PK, FK); older table-style version kept as `erd-tables.svg` (+ `.dot`) |
| Class diagram | Done | `docs/diagrams/class.png` (+ `.dot`) |
| Sequence diagram — at least two flows | Done | Three: login, register for an event, create an event (`docs/diagrams/sequence-*.png`) |
| System architecture diagram | Done | `docs/diagrams/arch.png` (+ `.dot`) |
| README: problem, users, features, setup, env vars, test commands, screenshots | Done | `README.md` |

### 5.4 GitHub and team workflow

| Requirement | Status | Where / how |
|---|---|---|
| One repository, clear name, all members as collaborators | **Team action** (repository done) | The repository is public at https://github.com/kh7iuop/Campus-Events-Activities-Platform and holds the project on `main`. Adding the team is still to do: Settings > Collaborators > Add people, then choose Read or Write |
| Regular commits with meaningful messages | Done | `main` starts from one clean commit ("Campus Events Platform - DEPI capstone"); each later change is its own commit with a conventional message, e.g. `docs: fix README and requirements checklist` |
| Branches `main`, `develop`, `feature/<name>` | **Team action** | `main` is the only branch today and holds the delivered project. New work goes on a `feature/…` or `docs/…` branch and merges into `main` with a Pull Request; there is no long-lived `develop` branch |
| Merge through Pull Requests with description and reviewer | **Team action** | Push the branch, then on GitHub: Compare & pull request > describe what changed > Create > request a teammate as reviewer > Merge |
| Clean repository: `.gitignore`, no build output, no secrets | Done | `.gitignore` covers `bin/`, `obj/`, user files; no secrets committed |
| Repository URL submitted, instructor can access, final `main` complete | **Team action** | The repository is public at https://github.com/kh7iuop/Campus-Events-Activities-Platform, so the instructor can open it; send that URL with the submission |

### 5.5 Unit testing and QA

| Requirement | Status | Where / how |
|---|---|---|
| Unit tests for business logic and validation rules | Done | 77 tests across `AuthService`, `EventService`, `RegistrationService`, `AdminService`, `CoverImages` |
| Successful cases, invalid input, missing records, permission failures, edge cases | Done | See the table in `docs/TESTING.md` |
| Mock dependencies where practical | Done | `FakeClock` for time; `MockingTests.cs` shows Moq on `IClock` |
| Test report or terminal evidence | Done | `docs/test-report.txt` (command, result line, every test name) |
| Manual end-to-end testing + known limitations | Done | `docs/e2e-results.txt` (31 browser checks) and README > Known limitations |

### 5.6 Minimum delivery package

| Item | Status | Where |
|---|---|---|
| Working application with the MVP features | Done | Run with `dotnet run` from `backend/CampusEvents.Web` |
| GitHub repository with commits, branches/PRs, README | **Team action** (repository and README done) | The public repository with its commits and README exists (https://github.com/kh7iuop/Campus-Events-Activities-Platform); the branch and Pull Request step is still the team's to finish (section 5.4) |
| UI/UX design link or exported screens | Done (screens) / **Team action** (Figma link) | `docs/screenshots/` (11 exported screens) and `docs/wireframes/`; no Figma link yet |
| Required diagrams (PDF/PNG/source) | Done | `docs/diagrams/` (PNG + `.dot`/`.svg` sources) |
| Unit tests and evidence they pass | Done | `docs/test-report.txt` |
| Database schema / seed data or initialisation script | Done | `docs/database/schema.sql`, EF migrations, `DbSeeder.cs` (auto-runs on first start) |
| Final presentation (5–8 min) and short live demo | **Team action** (deliver it) | The slide deck is kept outside this repository. The demo runs on the seeded sample data (`Data/DbSeeder.cs`) |

### 5.7 Suggested implementation phases

| Phase | Evidence in the repository |
|---|---|
| 1 Understand & plan | `docs/USER_STORIES.md` |
| 2 Design | `docs/wireframes/`, `docs/diagrams/` (use case, Chen ERD, schema, class, architecture, three sequence diagrams) |
| 3 Foundation | `CampusEvents.sln`, `.gitignore`, `Models/Entities.cs`, `Data/AppDbContext.cs` with its migration, `Data/DbSeeder.cs`, `Services/AuthService.cs` |
| 4 Core development | `Services/EventService.cs`, `Services/RegistrationService.cs`, `Services/AdminService.cs`, `Controllers/Api.cs`, `frontend/public/*.html` with `css/style.css` and `js/app.js` |
| 5 Testing & refinement | `backend/CampusEvents.Tests` (77 tests), `docs/test-report.txt`, `tests-e2e/e2e.js` (31 browser checks), `docs/e2e-results.txt` |
| 6 Delivery | `README.md`, `docs/API.md`, `docs/TESTING.md`, `docs/screenshots/`, this checklist |

## 6. Assessment rubric

| Area | Weight | Where it is evidenced |
|---|---|---|
| Requirements & completeness | 20% | Section 4 — every MVP feature and business rule above, plus 31 browser checks |
| Code quality & architecture | 20% | Controllers → Services → EF Core inside one backend; interfaces; `ServiceResult`; no duplicated rules; small focused methods |
| Database design & business rules | 15% | `docs/diagrams/erd.png`, `docs/diagrams/schema.png`, `schema.sql`, unique indexes, check constraints, rules enforced in services and backed by the schema |
| UI/UX and responsiveness | 15% | `docs/screenshots/`, `style.css`, responsive layout, empty/loading/error states |
| Unit testing & validation | 15% | 77 xUnit tests, `docs/test-report.txt`, validation at both layers |
| GitHub workflow & documentation | 10% | the public repository with its commits, the branch and Pull Request step (section 5.4), README + diagrams + API and testing docs |
| Demo and team communication | 5% | the 5–8 min deck (kept outside the repository), the seeded demo data, and the diagrams, API and testing docs for Q&A |

## 7. What only the team can do

1. **GitHub** — the repository is public at https://github.com/kh7iuop/Campus-Events-Activities-Platform. Still to do: add the team as collaborators (Settings > Collaborators, Read or Write), push a change on a `feature/…` or `docs/…` branch and open it as a Pull Request so the reviewer step exists, and send the URL to the instructor.
2. **Figma** — create the file from `docs/wireframes/` and `docs/screenshots/`, then paste the link in the README.
3. **SQL Server on your machine** — the app was built and tested here on SQLite (same EF model). Run it once against LocalDB/SQL Server before the demo.
4. **Live demo and presentation** — the deck is kept outside the repository; the demo uses the seeded sample data (`Data/DbSeeder.cs`).
5. **Team names** — add the members' names to the README and the slides.
