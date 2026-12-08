# Campus Events & Activities Platform

A web application where a university or student community can publish, discover and
register for events: workshops, competitions, meetups, seminars.

Built for the DEPI Full-Stack .NET capstone.

**Stack:** C# / ASP.NET Core 8 MVC · Entity Framework Core 8 · Microsoft SQL Server · xUnit ·
plain HTML5 + CSS3 + JavaScript for the pages (no framework, no build step).

## The problem

Student events are announced in scattered group chats and paper posters. A student cannot
see what is happening this week, how many seats are left, or whether they are already
registered. An organizer cannot see who is coming, and nobody can give back a seat they no
longer need. Everything ends up in a spreadsheet or a group chat, and people show up to a
full room or miss an event they wanted.

## Target users

| Role | What they can do |
|---|---|
| **Guest** | Browse and search published events, open the details, see the remaining seats |
| **Student** | Everything a guest can do, plus register for an event, cancel a registration, and see "My registrations" with the status of each one |
| **Organizer** | Create events, edit them, publish them, cancel them, and see the attendee list of their own events |
| **Admin** | The dashboard with the numbers, the user list (change a role, activate or deactivate an account), and adding categories. Can also moderate any event |

## Features

- Sign up (student or organizer), log in, log out. Passwords are hashed, the login is a cookie.
- Browse and search published events: text search, category, date range, "available only", paging.
- Event details: cover photo, description, start and end, venue, seats left.
- Register for an event, cancel, and see the status on "My registrations".
- Organizer: manage events, create, edit, publish, cancel, attendee list.
- Admin: dashboard (users, events, registrations, most popular events, events by category),
  user list with role and active changes, add a category.
- Every page works on a phone: below 760px the layout becomes one column and a wide table
  scrolls inside its own box instead of breaking the page.
- The rules are enforced in the service layer and, where the database can, in the database
  (unique email, unique category name, one registration per student and event, capacity above
  zero, end date after start date).

## Project layout

```
CampusEvents.sln
front/                          the pages: plain HTML, CSS, JavaScript and photos
  index.html, events.html, event.html, login.html, register.html,
  my-registrations.html, organizer.html, event-form.html,
  registrations.html, admin.html, admin-users.html
  css/style.css, js/app.js, images/, favicon.ico
backend/
  CampusEvents.Core/            the problem itself, and the rules
    Models/                     the five entities, the request models, the DTOs
    Services/                   AuthService, EventService, RegistrationService, AdminService,
                                plus Actor, ServiceResult, Passwords and CoverImages
  CampusEvents.Data/            everything that talks to SQL Server
    AppDbContext.cs             the mapping: keys, indexes, check constraints
    DbInitializer.cs            the seed data (roles, categories, admin, sample events)
    Migrations/                 InitialCreate
    DemoDataSettings.cs         what the Web project passes in from appsettings.json
  CampusEvents.Web/             the HTTP layer
    Program.cs                  the wiring: front folder, database, services, login, routes
    Controllers/                one class per file, thin
    appsettings.json            connection string and demo data settings
tests/                          the xUnit project
docs/                           test report, decisions, traceability, screenshots, diagrams
```

### Why three projects

The dependencies point one way only, and nothing points back:

```
CampusEvents.Web  ->  CampusEvents.Data  ->  CampusEvents.Core
```

| Project | What lives there | Why there |
|---|---|---|
| **Core** | The entities, the request models, the DTOs, `Actor` and `ServiceResult`, and the four services with the business rules | It is the part that describes the problem. It uses EF Core for its queries and the framework's `PasswordHasher` for hashing, but it has no controllers, no SQL Server provider and no configuration, so a test or a console tool can use it without a web server |
| **Data** | `AppDbContext` (the mapping, the indexes, the check constraints), the migrations, the seed data, and the demo data settings object | These are the only files that know a database exists, and the migration belongs to the project that owns the mapping |
| **Web** | `Program.cs`, the controllers, `appsettings.json`, the cookie login, Swagger, and serving the `front` folder | It is the only project that speaks HTTP. It reads the configuration and passes a plain `DemoDataSettings` object down to Data |

Two details worth knowing when someone reads the code:

- The services take the EF Core `DbContext` (the base class), not `AppDbContext`, because Core
  must not reference Data. Each service has a few one-line accessors at the top
  (`private DbSet<Event> Events => _db.Set<Event>();`) so the queries still read plainly, and
  `Program.cs` has one line that says which context the services receive.
- There are no interfaces and no repository classes. Each service is a class the controllers
  call directly. That is deliberate: an interface per service would add a layer with no second
  implementation, and the direct call is easier to follow.

`Program.cs` serves the `front` folder as static files with a physical file provider
(`PhysicalFileProvider`), so the pages stay plain files: `/` opens `front/index.html`, and
`/css/style.css` or `/images/hero/graduates.jpg` come from the same folder. The pages call
the controllers with `fetch()` and the controllers answer JSON. There is no Razor.

## How to run

Requirements: **.NET 8 SDK** and **SQL Server** (LocalDB is installed with Visual Studio on Windows).

```bash
git clone <repo-url>
cd CampusEvents
dotnet run --project backend/CampusEvents.Web
```

Open http://localhost:5080 (the port is set in `backend/Properties/launchSettings.json`).
The endpoint list is at http://localhost:5080/swagger.

Start it from the repository root, as above: the app looks for the `front` folder two levels
above `backend/CampusEvents.Web`. On the first start it creates the database from the
migrations and inserts the rows described under Demo data.

### Connection string

In `backend/appsettings.json`:

```
Server=(localdb)\\MSSQLLocalDB;Database=CampusEventsDb;Trusted_Connection=True;TrustServerCertificate=True
```

LocalDB is the default on Windows. For a normal SQL Server instance:

```
Server=localhost;Database=CampusEventsDb;User Id=sa;Password=YOUR_PASSWORD;TrustServerCertificate=True
```

### Migrations

The migration `InitialCreate` is in `backend/Migrations`. The app runs it at startup, so
`dotnet run` is all you need. To create the database by hand instead:

```bash
dotnet tool install --global dotnet-ef          # once
dotnet ef database update --project backend/CampusEvents.Data --startup-project backend/CampusEvents.Web
```

After changing an entity, add a new migration:

```bash
dotnet ef migrations add AddSomething --project backend/CampusEvents.Data --startup-project backend/CampusEvents.Web
```

## Configuration

Everything lives in `backend/appsettings.json`. Any value can be overridden with an
environment variable that uses `__` as the separator.

| Key | What it is | Default |
|---|---|---|
| `ConnectionStrings:DefaultConnection` | The SQL Server connection string | LocalDB, database `CampusEventsDb` |
| `DemoData:Enabled` | Insert the sample organizer and the four sample events on an empty database | `true` |
| `DemoData:AdminEmail` / `DemoData:AdminPassword` | The first admin account, created when the database has no admin | `admin@campus.test` / `Admin12345` |
| `DemoData:OrganizerEmail` / `DemoData:OrganizerPassword` | The organizer who owns the sample events | `organizer@campus.test` / `Organizer123` |

Example: `DemoData__Enabled=false dotnet run --project backend`

## Demo data

The app inserts these rows itself on the first start, so the site is usable immediately:

| What | How many | Notes |
|---|---|---|
| Roles | 3 | Admin, Organizer, Student. The app cannot work without them |
| Categories | 6 | Workshop, Competition, Meetup, Seminar, Sports, Culture. The event form needs them |
| Admin account | 1 | From `appsettings.json`, created only when the database has no admin |
| Organizer account | 1 | Owns the sample events |
| Events | 4 | Three published and one draft, with Egyptian campus venues and dates a few weeks ahead |

There are **no sample students and no registrations**: the register and cancel flows are
meant to be done live during the demo. Sign up from the Sign up page to try them.

Demo accounts:

| Role | Email | Password |
|---|---|---|
| Admin | admin@campus.test | Admin12345 |
| Organizer | organizer@campus.test | Organizer123 |

To remove the demo data: set `DemoData:Enabled` to `false` and start with a fresh database
(`dotnet ef database update 0 --project backend` then `dotnet ef database update --project backend`,
or drop the database in SSMS). The app then creates only the roles, the six categories and the
admin account. Delete or change the admin credentials in `appsettings.json` before using this
anywhere real.

## Tests

```bash
dotnet test
```

14 tests, all about the rules a student has to explain:

**Registration rules** (`tests/RegistrationServiceTests.cs`)
1. `Student_Can_Register_When_Seats_Are_Left`
2. `Register_Is_Rejected_When_Event_Is_Full`
3. `Register_Is_Rejected_When_Student_Is_Already_Registered`
4. `Cancel_Frees_A_Seat`
5. `Register_Is_Rejected_When_Event_Is_Not_Published`
6. `Register_Is_Rejected_When_Event_Is_Cancelled`
7. `Register_Is_Rejected_When_Event_Has_Already_Started`
8. `Register_Is_Rejected_When_Event_Does_Not_Exist`
9. `Organizer_Cannot_Register_For_An_Event`

**Event rules** (`tests/EventServiceTests.cs`)
10. `New_Event_Is_Saved_As_A_Draft`
11. `Event_Is_Rejected_When_End_Date_Is_Before_Start_Date`
12. `Organizer_Cannot_Edit_An_Event_They_Do_Not_Own`
13. `Admin_Cannot_Deactivate_Their_Own_Account`

**Sign-up rules** (`tests/AuthServiceTests.cs`)
14. `Password_Must_Contain_A_Letter_And_A_Digit`

The tests use SQLite in memory, so they run without SQL Server. The application always uses
SQL Server. The output of the last run is saved in `docs/test-report.txt`.

## Pages

| Page | File in `front/` | Who can open it |
|---|---|---|
| Home | `index.html` | everyone |
| Events (search, filters, paging) | `events.html` | everyone |
| Event details, register, cancel | `event.html?id=1` | everyone (registering needs a student account) |
| Log in / Sign up | `login.html`, `register.html` | everyone |
| My registrations | `my-registrations.html` | student |
| Manage events | `organizer.html` | organizer, admin |
| New / edit event | `event-form.html`, `event-form.html?id=1` | organizer, admin |
| Attendees | `registrations.html?id=1` | the event's organizer, admin |
| Admin dashboard | `admin.html` | admin |
| Users (role, activate) | `admin-users.html` | admin |

## API

The pages are plain JavaScript, so the controllers answer JSON. Swagger lists all of them at
`/swagger`.

| Method and route | Controller |
|---|---|
| `GET /api/auth/me`, `POST /api/auth/login`, `POST /api/auth/register`, `POST /api/auth/logout` | `AuthController` |
| `GET /api/categories`, `GET /api/events`, `GET /api/events/{id}` | `EventsController` |
| `POST /api/events/{id}/registration`, `DELETE /api/events/{id}/registration`, `GET /api/my-registrations` | `RegistrationsController` |
| `GET /api/manage/events`, `POST /api/manage/events`, `PUT /api/manage/events/{id}`, `POST /api/manage/events/{id}/publish`, `POST /api/manage/events/{id}/cancel`, `GET /api/manage/events/{id}/registrations` | `ManageEventsController` |
| `GET /api/admin/dashboard`, `GET /api/admin/users`, `PUT /api/admin/users/{id}/role`, `PUT /api/admin/users/{id}/active`, `POST /api/admin/categories` | `AdminController` |

Errors come back as `{ "error": "message" }`. Form errors add the field names:
`{ "error": "Please fix the highlighted fields.", "fieldErrors": { "Capacity": "Capacity must be a positive number." } }`.
A signed-out request to a protected route answers `401`, a wrong role answers `403`.

## Business rules

- title, description, venue, start date, end date, capacity and category are required
- a new event starts as a **Draft**; publishing needs the owner (or an admin), and an event
  that already ended cannot be published
- registration is blocked when the event is a draft, cancelled, already ended, or full
- a student cannot register twice for the same event (check in `RegistrationService` + unique index)
- cancelling keeps the row and frees the seat; registering again reuses that row
- only the event's organizer or an admin can edit, publish, cancel it, or see its attendees
- an admin cannot deactivate or re-role their own account
- a cancelled event cannot be edited

## Screenshots

In `docs/screenshots/`:

| File | What it shows |
|---|---|
| `01-home.jpg` | Home page on the first run, with the sample events |
| `02-events.jpg` | Events page with the filters |
| `03-new-event-form.jpg` | The organizer's New event form |
| `04-manage-events.jpg` | Manage events after publishing |
| `05-event-details.jpg` | Event details as a student |
| `06-registered.jpg` | The same page after registering |
| `07-my-registrations.jpg` | My registrations |
| `08-registration-cancelled.jpg` | The same list after cancelling |
| `09-attendees.jpg` | The attendee list as the organizer |
| `10-admin-dashboard.jpg` | The admin dashboard |
| `11-admin-users.jpg` | The user list |
| `12-manage-events-sample.jpg` | Manage events of the demo organizer: the draft and the three published sample events |
| `13-mobile-manage-events.png` | Manage events at 390 x 844 (phone width): the table scrolls inside its box |
| `14-mobile-attendees.png` | Attendees at 390 x 844 |
| `15-mobile-admin-users.png` | Admin users at 390 x 844 |

## Known limitations

- Dates are stored and shown in the server's local time; there is no time zone column.
- No email or push notifications: cancelling an event does not notify the registered students,
  they see the new state the next time they open the page.
- No attendance or check-in (open decision OD-03), and no password reset or email confirmation.
- No email notifications: cancelling an event does not email the registered students.
- The demo admin password is in `appsettings.json` so the app works on the first run. Change it
  (or the whole demo data section) before using the project anywhere real.
