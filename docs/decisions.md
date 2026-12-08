# Decisions taken against the SRS open decisions

Section 8 of the SRS leaves six decisions open (OD-01 to OD-06), and section 10.1 asks the
team to record what was chosen. This file does that: for every open decision, what the
project chose, why, and where the choice lives in the code.

---

## OD-01 - Authentication approach: custom cookie authentication

**Chosen:** a cookie authentication scheme, with passwords hashed by
`PasswordHasher<User>` from `Microsoft.AspNetCore.Identity`.

**Why:** the pages are plain HTML, CSS and JavaScript calling JSON controllers, so the
Identity stack (Razor pages, its own tables, its own UI) adds nothing here. Using the
framework's hasher keeps the password handling framework-supported as NFR-01 asks: PBKDF2
with a random salt, iterations handled by the framework, no password ever stored or logged.

**Where:** `backend/CampusEvents.Web/Program.cs` (`AddAuthentication().AddCookie(...)`, the 401/403 answers),
`backend/CampusEvents.Core/Services/AuthService.cs` (register, login, hash and verify), `backend/CampusEvents.Web/Controllers/AuthController.cs`.

**Roles:** a person registers as a Student or an Organizer from the Sign up page. The
Administrator account is created from `appsettings.json` (the `DemoData` section), so no
public form can create an admin.

**Not implemented, and out of scope:** email confirmation, password reset, lockout after
failed attempts, two-factor, external sign-in.

---

## OD-02 - Event approval workflow: organizers publish directly

**Chosen:** direct publication. An event has three states: **Draft**, **Published**,
**Cancelled**. The owner moves Draft to Published with the Publish button. No administrator
approval step exists.

**Why:** it is the smaller, complete workflow, and it keeps the demo honest: an organizer
creates an event and it is on the public site in the same session. An approval queue would
need a review screen, a notification and a fourth state, which the MVP does not need.

**Where:** `backend/CampusEvents.Core/Services/EventService.cs` (`CreateAsync` saves a Draft, `PublishAsync`,
`CancelAsync`), `backend/CampusEvents.Web/Controllers/ManageEventsController.cs`, `front/organizer.html`.

**Administrator oversight (FR-15) instead of approval:** an administrator sees every event,
not only their own, and can edit, publish or cancel any of them. That covers "oversee and
moderate" without putting the admin in the normal publishing path.

---

## OD-03 - Attendance tracking: not in the MVP

**Chosen:** no attendance recording and no check-in. A registration has two states,
Registered and Cancelled. The organizer sees the list of registered students and nothing
about whether they came.

**Why:** the SRS marks FR-17 "Decision pending" and AC-12 makes attendance conditional on
this decision. Adding a check-in screen would need an extra column, an extra page and an
extra role rule, and it was not asked for in the conversation.

**Where:** the decision is visible in the code by its absence: `Models/EventRegistration.cs`
has `Status`, `RegisteredAt`, `CancelledAt` and no attendance field.

**Consequence:** FR-17 is not implemented. AC-12 is met for the part that is in scope
(an organizer can view the registrations of an owned event).

---

## OD-04 - Dashboard metrics: ten counts, the five most popular events, events per category

**Chosen:**

- counts: users, students, organizers, admins, events, drafts, published, cancelled, upcoming
  published events, active registrations
- the five events with the most active registrations
- the number of events in each category

**Why:** these are the numbers an administrator can act on, they come from data the app
already has, and each one is a single `COUNT` or `GROUP BY`, so the dashboard stays fast.

**Where:** `backend/CampusEvents.Core/Services/AdminService.cs` (`GetDashboardAsync`), `front/admin.html`,
`GET /api/admin/dashboard`.

---

## OD-05 - User management: view, activate or deactivate, change role, add a category

**Chosen:** the administrator gets the full user list (the page filters it in the browser),
can deactivate or reactivate an account, can change a user's role, and can add a category.
Deactivating is how a user is removed: the row and its registrations are kept for the record.
An admin cannot deactivate or re-role their own account.

**Why:** deactivation is reversible and keeps history, unlike a delete. Changing a role
covers the "promote a student to organizer" case without a separate screen.

**Where:** `backend/CampusEvents.Core/Services/AdminService.cs`, `backend/CampusEvents.Web/Controllers/AdminController.cs`,
`front/admin-users.html`, `backend/CampusEvents.Core/Services/AuthService.cs` (a deactivated account cannot log in).

**Not implemented:** delete a user, reset another user's password, create a user from the
admin screens.

---

## OD-06 - Event fields and the effect of a cancellation

**Chosen fields:** title, description, venue, start date, end date, capacity and category are
required (BR-01 plus capacity and category). There is no optional field on the form. The
cover photo is not a field: `Services/CoverImages.cs` picks a bundled photo from a keyword in
the title, then from the category, then a fixed fallback, so the database needs no image
column and the organizer uploads nothing.

**Cancelling an event:** the event becomes Cancelled and stays visible with a "Cancelled"
label. Existing registrations are **kept** with their status unchanged, so the record of who
had registered survives; registration is closed from then on, and a cancelled event cannot be
edited.

**Notifications:** none. There is no email channel, so cancelling an event does not notify
the registered students; they see the state the next time they open the event or "My
registrations". This is a documented limitation, not an oversight.

**Where:** `backend/CampusEvents.Core/Models/EventRequest.cs`, `backend/CampusEvents.Core/Services/EventService.cs`
(`ValidateAsync`, `CancelAsync`), `front/event-form.html`.

---

## Other decisions worth recording

**Capacity under two simultaneous clicks (BR-07).** `RegistrationService.RegisterAsync` opens
a serializable transaction and locks the event row (`UPDATE Events SET Capacity = Capacity
WHERE Id = @id`) before it counts the seats. The second request waits, then reads the count
after the first one committed, so the last seat cannot be sold twice. The unique index on
(EventId, StudentId) is the second line of defence and catches a double click by the same
student.

**Tables on a phone (AC-14).** A five column table cannot shrink to 390px. Instead of breaking
the page, tables keep their columns and scroll inside their own box below 760px
(`front/css/style.css`, section 11). Verified with 390px screenshots of Manage events,
Attendees and Admin users.

**Unit tests use SQLite in memory.** The application always runs on SQL Server (the provider
and the migration are SQL Server only). The tests swap the provider for SQLite so they run
anywhere, including a machine without a database server; they exercise the same service code
and the same constraints.

**Search and paging.** Event search is done on the server (`EventQuery`: text, category, date
range, available only, page, page size 9) so the page never loads the whole table.
