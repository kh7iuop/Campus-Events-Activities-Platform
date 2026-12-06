# Testing
## Automated unit tests (xUnit) - `dotnet test`
77 tests, all passing (`docs/test-report.txt`). Services are tested against a **real relational schema** (SQLite in-memory created from the same EF model, so unique indexes and constraints are active) with a fake clock for time-dependent rules.
| File | What it proves |
|---|---|
| `RegistrationServiceTests` | register OK; duplicate blocked; full / cancelled / ended / draft blocked; non-students forbidden; cancel frees seat and re-registration reuses the row; cannot cancel others'; DB unique index backs the rule |
| `EventServiceTests` | required fields, date and capacity validation; owner/admin-only edit/publish/cancel; other organizer/student forbidden; drafts hidden; search by text/category/date/availability; pagination order |
| `AuthServiceTests` | password hashed (never stored plain, different salts); duplicate email (case-insensitive); weak password/invalid email rejected; admin role cannot be self-assigned; generic login error; deactivated user blocked |
| `AdminServiceTests` | dashboard numbers; admin-only access; cannot deactivate/change own role; unknown role/user; category validation |
| `MockingTests` | the injected `IClock` is mocked with Moq: `CreatedAt` comes from it, and the availability filter uses it to hide ended events |

## Manual / end-to-end (scripted in a real browser, 31 checks - `docs/e2e-results.txt`)
The pages are plain HTML + fetch. Checks: anonymous browse/filter/search, API 401 for protected endpoints, sign-up server messages, student register + cancel (confirm dialog), duplicate registration (409), full event blocked, role walls (student sees Access denied; API 403), wrong-password message, organizer create (validation, then success) + publish + attendees, another organizer's event forbidden (403), admin dashboard, add category, users list, logout, and no JavaScript console errors. Screenshots in `docs/screenshots/`.

## Mock dependencies
Services depend on `IClock` (replaced by `FakeClock`, or mocked with Moq in `MockingTests`) and `AppDbContext` (real EF over in-memory SQLite). This is deliberate: it tests real constraints rather than mocking them away.

## Known limitations
See README. Concurrency on the very last seat is guarded by the unique index for duplicates but not by a seat lock.

## Running the browser checks yourself
```bash
cd backend/CampusEvents.Web
DatabaseProvider=Sqlite ConnectionStrings__DefaultConnection="Data Source=e2e.db" ASPNETCORE_URLS=http://localhost:5199 dotnet run --no-launch-profile   # fresh database
# in another terminal (needs Node 18+ and Google Chrome):
cd tests-e2e && npm install && CHROME_PATH="C:/Program Files/Google/Chrome/Application/chrome.exe" node e2e.js http://localhost:5199
```
