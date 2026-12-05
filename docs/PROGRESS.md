# Hiram — Progress

Last updated: 2026-12-05

## Milestones

| # | Milestone | Status | Done on | Notes |
|---|---|---|---|---|
| M0 | Foundations | Done | 2026-12-01 | ASP.NET Core 10 Web API with EF Core 10 and SQL Server; `items` table and first migration (unique asset tag, check constraints); list, search, get and add items with problem-details errors; Angular 22 app with the items list and add form, showing the API's field messages. 10 API integration tests run against a real SQL Server database; 6 Angular tests (Vitest). CI for both. Checked in the browser: add item, duplicate tag refused, phone width. |
| M1 | Loans | In progress | | Borrowers API done (2026-12-05): `borrowers` table and migration (name and department can't be blank, enforced by SQL Server too); list sorted by name with search and archived filter, get, add. 8 new integration tests (18 in all). Still to do: loans (check-out, return, overdue), item history, dashboard, the Angular screens. |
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
