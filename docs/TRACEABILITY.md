# Requirements traceability

Where each requirement of the SRS is implemented and how it was checked. Requirement ids are
the ones in the SRS: FR (section 5), NFR (6), BR (7), AC (9).

Screenshots are in `docs/screenshots/`. Test names are in `tests/`; the last run is saved in
`docs/test-report.txt`.

Paths follow the three projects: business rules and services in `backend/CampusEvents.Core`,
the database in `backend/CampusEvents.Data`, the HTTP layer in `backend/CampusEvents.Web`.

## Functional requirements

| Id | Requirement | Where it is implemented | Evidence |
|---|---|---|---|
| FR-01 | Registration, login, logout | `CampusEvents.Web/Controllers/AuthController.cs`, `CampusEvents.Core/Services/AuthService.cs`, `front/login.html`, `front/register.html` | AC-01 steps 1-2 in `test-report.txt`; `Password_Must_Contain_A_Letter_And_A_Digit` |
| FR-02 | Three roles, actions restricted by role | `RoleNames`, `[Authorize(Roles = ...)]` on the controllers, `ApiControllerBase.CurrentActor`, ownership checks in `EventService.CanManage` and `RegistrationService` | `Organizer_Cannot_Register_For_An_Event`, `Organizer_Cannot_Edit_An_Event_They_Do_Not_Own`, `Admin_Cannot_Deactivate_Their_Own_Account`; the 401/403 answers listed in `README.md` |
| FR-03 | Browse the events on offer | `EventsController.Search` returns published events only; `front/index.html`, `front/events.html` | `01-home.jpg`, `02-events.jpg` |
| FR-04 | Search and filter by category, date, availability | `EventQuery` (search, category, from, to, available only, page), filters in `front/events.html` | `02-events.jpg`; manual step 3 |
| FR-05 | Event details with capacity and remaining seats | `EventsController.Details`, `EventDto.RemainingSeats`, `front/event.html` | `05-event-details.jpg` |
| FR-06 | An organizer creates an event | `ManageEventsController.Create`, `EventService.CreateAsync`, `front/event-form.html` | `New_Event_Is_Saved_As_A_Draft`; `03-new-event-form.jpg` |
| FR-07 | The owner or an admin edits an event | `ManageEventsController.Update`, `EventService.UpdateAsync` + `CanManage` | `Organizer_Cannot_Edit_An_Event_They_Do_Not_Own` |
| FR-08 | An organizer publishes an event | `EventService.PublishAsync`; direct publication, see `decisions.md` OD-02 | `08-event-published.jpg`, `04-manage-events.jpg` |
| FR-09 | An organizer cancels an owned event | `EventService.CancelAsync` (registrations kept), confirmation dialog in `front/js/app.js` | `12-manage-events-sample.jpg` |
| FR-10 | An organizer views the registrations of an owned event | `ManageEventsController.Attendees`, `front/registrations.html` | `09-attendees.jpg` |
| FR-11 | A student registers; capacity, status, end date and duplicates are validated | `RegistrationService.RegisterAsync` | `Student_Can_Register_When_Seats_Are_Left`, `Register_Is_Rejected_When_Event_Is_Full`, `Register_Is_Rejected_When_Student_Is_Already_Registered`, `Register_Is_Rejected_When_Event_Is_Not_Published`, `Register_Is_Rejected_When_Event_Is_Cancelled`, `Register_Is_Rejected_When_Event_Has_Already_Started`, `Register_Is_Rejected_When_Event_Does_Not_Exist` |
| FR-12 | A student cancels a registration | `RegistrationService.CancelAsync`, `front/my-registrations.html`, confirmation dialog | `Cancel_Frees_A_Seat`; `08-registration-cancelled.jpg` |
| FR-13 | The registration status is visible | `GET /api/my-registrations` returns Registered or Cancelled; the badge is rendered in `front/my-registrations.html` and `front/event.html` | `07-my-registrations.jpg`, `08-registration-cancelled.jpg` |
| FR-14 | An administrator manages user accounts | `AdminController` (`/users`, `/users/{id}/active`, `/users/{id}/role`), `AdminService`, `front/admin-users.html` | `Admin_Cannot_Deactivate_Their_Own_Account`; `11-admin-users.jpg` |
| FR-15 | An administrator oversees all events | `EventService.ListManagedAsync` returns every event to an admin, `CanManage` lets an admin edit, publish or cancel any event | `12-manage-events-sample.jpg` (the admin account sees all four sample events) |
| FR-16 | The dashboard shows basic counts | `AdminService.GetDashboardAsync` (ten counts, top five events, events per category), `front/admin.html` | `10-admin-dashboard.jpg` |
| FR-17 | Attendance recording | **Not implemented** - open decision OD-03 resolved as out of scope | `decisions.md` OD-03 |

## Non-functional requirements

| Id | Requirement | Where it is implemented | Evidence |
|---|---|---|---|
| NFR-01 | Secure passwords, no hard-coded secrets, server-side validation | `Passwords` (the framework's `PasswordHasher`) used by `AuthService` and the seed; the only credential in the repository is the documented demo admin in `appsettings.json`, which the brief asks for; every rule is re-checked in the services | `Password_Must_Contain_A_Letter_And_A_Digit`; `decisions.md` OD-01 |
| NFR-02 | Role-based authorization and ownership checks | `[Authorize]` attributes plus `CanManage` and the student checks in `RegistrationService` | the three permission tests listed under FR-02 |
| NFR-03 | Clear navigation, page titles, validation and success messages | every page has a `<title>`; field errors come back as `fieldErrors` and are shown under the input; every action answers with a toast | `test-report.txt`, manual steps 1-6 |
| NFR-04 | Usable on mobile, tablet and desktop | `front/css/style.css` media queries at 1100px and 760px; below 760px tables scroll inside their own box | `13-mobile-manage-events.png`, `14-mobile-attendees.png`, `15-mobile-admin-users.png` (390 x 844) |
| NFR-05 | Accessible labels, readable contrast, keyboard controls, confirmation for destructive actions | every input has a `<label>`; focus outlines kept; `confirm()` before cancelling a registration or an event | `front/js/app.js`; screenshots |
| NFR-06 | Server-side validation and database constraints prevent duplicates and over-capacity | unique indexes (email, category name, EventId + StudentId), check constraints (`Capacity > 0`, `EndDate >= StartDate`), the service checks, and a serializable transaction with a row lock in `RegisterAsync` | `Register_Is_Rejected_When_Event_Is_Full`, `Register_Is_Rejected_When_Student_Is_Already_Registered`; `AppDbContext.OnModelCreating` |
| NFR-07 | Clear responsibilities, consistent names and folders | `front/`, the three projects under `backend/` (Core, Data, Web), `tests/`, `docs/`; one controller class per file; no business logic in the controllers; the dependencies run Web to Data to Core and never back | the layout and the table under "Why three projects" in `README.md` |
| NFR-08 | Unit tests cover the rules, invalid input, missing records, permissions and edge cases | 14 xUnit tests in `tests/` | `docs/test-report.txt` |
| NFR-09 | Pages load efficiently | server-side paging (9 events per page), `AsNoTracking` on read-only queries, indexes on `Status + StartDate` and on the foreign keys. The SRS defines no numeric target, so none is claimed | `EventQuery`, `AppDbContext.OnModelCreating` |

## Business rules

| Id | Rule | Where it is enforced | Evidence |
|---|---|---|---|
| BR-01 | Title, description, date and venue are required | `EventService.ValidateAsync` (plus capacity and category), mirrored in `front/event-form.html` | `Event_Is_Rejected_When_End_Date_Is_Before_Start_Date`; the form rejects an empty field |
| BR-02 | No second registration for the same event | `RegistrationService.RegisterAsync` check plus the unique index on (EventId, StudentId) | `Register_Is_Rejected_When_Student_Is_Already_Registered` |
| BR-03 | No registration when the event is full | `RegisterAsync` capacity check, under the row lock | `Register_Is_Rejected_When_Event_Is_Full` |
| BR-04 | No registration for a cancelled event | `RegisterAsync` status check | `Register_Is_Rejected_When_Event_Is_Cancelled` |
| BR-05 | No registration for an event that already ended | `RegisterAsync` end date check | `Register_Is_Rejected_When_Event_Has_Already_Started` |
| BR-06 | Only the owner or an admin may modify an event | `EventService.CanManage` on update, publish, cancel, attendees | `Organizer_Cannot_Edit_An_Event_They_Do_Not_Own` |
| BR-07 | Capacity is never exceeded | serializable transaction + event row lock + count check, before the insert | `Register_Is_Rejected_When_Event_Is_Full`; `decisions.md`, "Other decisions" |
| BR-08 | Decisions are validated on the server, not only in the browser | all rules live in `CampusEvents.Core/Services`; the browser checks are a convenience | every test above calls the service directly, with no browser involved |
| BR-09 | Whether an event needs administrator approval | decided: no approval, see OD-02 | `decisions.md` OD-02 |
| BR-10 | Whether attendance is recorded | decided: not in the MVP, see OD-03 | `decisions.md` OD-03 |

## Acceptance criteria

| Id | Criterion | How it was demonstrated |
|---|---|---|
| AC-01 | Registration, login and logout work | manual steps 1 and 2 of the end-to-end run (`test-report.txt`), `03-signed-up-organizer.png`, `10-signed-up-student.png` |
| AC-02 | Users are constrained to their role | a student calling an organizer or admin route gets 403; the permission tests |
| AC-03 | A student browses, searches and filters | `02-events.jpg`, manual step 3 |
| AC-04 | The detail page shows description, venue, date, capacity, seats left | `05-event-details.jpg` |
| AC-05 | An organizer creates and edits an event, required fields validated | `03-new-event-form.jpg`, `07-event-saved-draft.jpg`, `New_Event_Is_Saved_As_A_Draft` |
| AC-06 | An organizer publishes; an administrator oversees events | `08-event-published.jpg`; the admin sees all events on Manage events |
| AC-07 | Only the owner or an admin can modify; others are rejected | `Organizer_Cannot_Edit_An_Event_They_Do_Not_Own` |
| AC-08 | A student registers when eligible, and the status is visible | `06-registered.jpg`, `07-my-registrations.jpg`, manual step 4 |
| AC-09 | A second registration is rejected | `Register_Is_Rejected_When_Student_Is_Already_Registered`; the button is hidden after registering |
| AC-10 | Registration is rejected when full, cancelled or ended; capacity is never exceeded | the three tests (full, cancelled, ended) plus the row lock for the last seat |
| AC-11 | A student cancels and sees the new status | `08-registration-cancelled.jpg`, manual step 5, `Cancel_Frees_A_Seat` |
| AC-12 | An organizer views the registrations of an owned event; attendance only if OD-03 is in scope | `09-attendees.jpg`; attendance is out of scope by OD-03 |
| AC-13 | The admin manages users, oversees events and sees the counts | `10-admin-dashboard.jpg`, `11-admin-users.jpg`, `12-manage-events-sample.jpg` |
| AC-14 | Core pages stay usable on mobile, tablet and desktop with clear feedback | `13-mobile-manage-events.png`, `14-mobile-attendees.png`, `15-mobile-admin-users.png` at 390 x 844, plus the desktop screenshots |
| AC-15 | Unit tests cover the rules; the team completes the journeys by hand | `docs/test-report.txt` (14 tests) and the six-step end-to-end run in the same file |
