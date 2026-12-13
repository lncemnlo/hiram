# Hiram — Progress

Last updated: 2026-12-13

## Milestones

| # | Milestone | Status | Done on | Notes |
|---|---|---|---|---|
| M0 | Foundations | Done | 2026-12-01 | ASP.NET Core 10 Web API with EF Core 10 and SQL Server; `items` table and first migration (unique asset tag, check constraints); list, search, get and add items with problem-details errors; Angular 22 app with the items list and add form, showing the API's field messages. 10 API integration tests run against a real SQL Server database; 6 Angular tests (Vitest). CI for both. Checked in the browser: add item, duplicate tag refused, phone width. |
| M1 | Loans | In progress | | Borrowers API done (2026-12-05): `borrowers` table and migration (name and department can't be blank, enforced by SQL Server too); list sorted by name with search and archived filter, get, add. 8 new integration tests (18 in all). Loans API done (2026-12-10): `loans` table and migration (one open loan per item enforced by a filtered unique index; due after check-out by a check constraint); check out (good-condition, unarchived items only; due date within 90 days), return with an optional condition note (not twice), list with `overdue`, `open`, `itemId` and `borrowerId` filters (overdue sorted most overdue first). Conflict messages say who has the item and when it's due, in Philippine time. 14 new tests (32 in all), including 3 unit tests for the loan rules. Item history and dashboard API done (2026-12-12): `GET /api/items/{id}/loans` and `GET /api/dashboard` (available, out, overdue). 4 new tests (36 in all). Borrowers screen (2026-12-12): list, search and add, with navigation between Items and Borrowers; 6 new web tests (12 in all); checked against the real API on desktop and phone sizes. Loans screen (2026-12-13): check out an item in three fields (due at 5:00 PM, Philippine time), see what's out with the soonest due first, and record a return with a note; 13 new web tests (25 in all); checked against the real API on desktop and phone sizes. Dashboard counts and an "Only overdue" filter on the loans screen (2026-12-13); 2 new web tests (27 in all). Item history screen (2026-12-13), opened from the item's name: who had it, when it came back, late returns and notes; 4 new web tests (31 in all). Still to do: editing an item, archiving items and borrowers. |
| M2 | Sign-in | Pending | | |
| M3 | Polish and release | Pending | | |

## Decisions log

- 2026-12-01 — Chose an equipment-borrowing log to show C#/.NET, EF Core, SQL Server and Angular, the stack in most of the .NET job posts being tracked.
- 2026-12-01 — Asset tags are stored trimmed and in upper case, and the database has a unique index on them, so "proj-001 " and "PROJ-001" can't both exist.
- 2026-12-01 — Integration tests use `WebApplicationFactory` against a real SQL Server database created from the migrations and dropped afterwards (local SQL Express; a SQL Server container in CI), so constraints are tested, not mocked.
- 2026-12-01 — The Angular dev server proxies `/api` to the API, so no CORS setup is needed in development.

## Known issues / limitations

- No sign-in yet (M2): anyone who can reach the API can add items.
- A field's error message stays until the form is submitted again.
- Not deployed yet.
