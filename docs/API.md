# JSON API (every frontend page calls it with `fetch`)

Base path `/api`. Bodies are JSON (camelCase). Auth is a cookie (`HttpOnly`, `SameSite=Strict`) set by `POST /api/auth/login`; `fetch` sends it automatically on the same origin. Interactive docs: `/swagger` (Development).

| Method | Path | Auth | Purpose |
|---|---|---|---|
| POST | `/api/auth/register` | none | Create a Student or Organizer account and sign in |
| POST | `/api/auth/login` | none | Sign in (sets the cookie) |
| POST | `/api/auth/logout` | any | Sign out |
| GET | `/api/auth/me` | none | `{ signedIn, id, name, email, role }` |
| GET | `/api/categories` | none | Category list |
| GET | `/api/events` | none | Search published events: `search, categoryId, from, to, availableOnly, page, pageSize` |
| GET | `/api/events/{id}` | none (drafts only for owner/admin) | One event + `canManage`, `ended`, `myRegistration` |
| POST | `/api/events/{id}/registration` | Student | Register the signed-in student |
| DELETE | `/api/events/{id}/registration` | Student | Cancel own registration |
| GET | `/api/my-registrations` | Student | My registrations with status |
| GET | `/api/manage/events` | Organizer, Admin | Events I manage (admin: all) |
| POST | `/api/manage/events` | Organizer, Admin | Create a draft event |
| PUT | `/api/manage/events/{id}` | owner, Admin | Edit an event |
| POST | `/api/manage/events/{id}/publish` | owner, Admin | Publish |
| POST | `/api/manage/events/{id}/cancel` | owner, Admin | Cancel the event |
| GET | `/api/manage/events/{id}/registrations` | owner, Admin | Attendee list |
| GET | `/api/admin/dashboard` | Admin | Counts, top events, events per category |
| GET | `/api/admin/users` | Admin | All users |
| PUT | `/api/admin/users/{id}/active` | Admin | `{ "active": true/false }` |
| PUT | `/api/admin/users/{id}/role` | Admin | `{ "role": "Organizer" }` |
| POST | `/api/admin/categories` | Admin | `{ "name": "Sports" }` |

## Examples
`GET /api/events?search=sql&availableOnly=true`
```json
{ "total": 1, "page": 1, "totalPages": 1,
  "items": [ { "id": 7, "title": "SQL Server Performance Tuning", "venue": "Lab 1",
    "startDate": "2026-12-02T11:00:00", "endDate": "2026-12-02T13:00:00",
    "category": "Workshop", "capacity": 3, "remainingSeats": 1, "status": "Published", "coverImage": "/images/events/database.jpg" } ] }
```
`POST /api/events/1/registration` -> `200`
```json
{ "status": "Registered", "remainingSeats": 27, "message": "You are registered. See you there!" }
```
## Error codes
| Code | When | Body |
|---|---|---|
| 400 | Invalid input | `{ "error": "...", "fieldErrors": { "Title": "Title is required." } }` |
| 401 | Not signed in | empty |
| 403 | Signed in but wrong role (e.g. organizer registering) | `{ "error": "Only students can register for events." }` |
| 404 | Event missing, or a draft you may not see | `{ "error": "Event not found." }` |
| 409 | Event full / cancelled / ended / already registered | `{ "error": "This event is full." }` |
