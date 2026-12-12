# Hiram — Specification

**Hiram** ("borrow" in Filipino) is a web app for keeping track of shared equipment in a school or office: projectors, laptops, speakers, extension cords, cameras. It answers three questions the person in charge asks every day: *Who has it? When is it due back? What's overdue?*

Status: foundations (M0) in progress. See [PROGRESS.md](PROGRESS.md).

## 1. Problem

In most Philippine schools and small offices, borrowed equipment is tracked on paper or in a shared spreadsheet. Items go missing, nobody knows who had the projector last, and overdue items are only noticed when someone else needs them.

## 2. Users

| User | Needs |
|---|---|
| **Custodian** (property custodian, IT staff, office admin) | Record check-outs and returns in seconds, see what's overdue, see an item's history |
| **Borrower** (teacher, employee) | v1: no account. The custodian records loans for them. |
| **Admin** (v2) | Manage custodians and settings |

## 3. Features

| # | Feature | Version |
|---|---|---|
| F1 | Item catalogue: name, asset tag, category, condition, notes | v1 |
| F2 | Borrowers list: name, department, contact | v1 |
| F3 | Check out an item to a borrower with a due date | v1 |
| F4 | Return an item, with a condition note | v1 |
| F5 | Overdue list and dashboard counts (available, out, overdue) | v1 |
| F6 | Item history: every loan, newest first | v1 |
| F7 | Search and filter items by name, tag, category, status | v1 |
| F8 | Sign-in for custodians (ASP.NET Core Identity) | v1 |
| F9 | Printable QR labels for asset tags | v2 |
| F10 | Email reminders before and after the due date | v2 |
| F11 | CSV export of items and loans | v2 |

## 4. Functional requirements

- **FR-01** An asset tag is unique (ignoring case and surrounding spaces), 1–30 characters.
- **FR-02** An item name is 1–80 characters.
- **FR-03** An item has one condition: `Good`, `NeedsRepair` or `Retired`. Retired and needs-repair items can't be checked out.
- **FR-04** An item can have at most one open loan. Checking out an item that's already out is refused with a clear message.
- **FR-05** A due date must be later than the check-out time and at most 90 days after it.
- **FR-06** A loan is overdue when it's still open and its due date has passed.
- **FR-07** Returning an item closes its open loan and records the return time and an optional condition note. An item can't be returned twice.
- **FR-08** Items and borrowers with loan history are archived, not deleted.
- **FR-09** All times are stored in UTC and shown in Philippine time (UTC+8).
- **FR-10** Every API error returns RFC 7807 problem details with a message a custodian can act on.

## 5. Non-functional requirements

| Area | Target |
|---|---|
| Speed | A check-out takes at most 3 taps/fields after choosing the item |
| Accessibility | Keyboard usable, labelled form controls, colour never the only signal for "overdue" |
| Security | Custodian sign-in required for every write (from M2); no secrets in the repo |
| Testing | Unit tests for loan rules; API integration tests against a real SQL Server database; component tests for key screens |

## 6. Tech stack

| Layer | Choice | Why |
|---|---|---|
| API | ASP.NET Core 10 Web API (controllers) | The stack most PH .NET job posts ask for |
| Data | Entity Framework Core 10 + SQL Server | EF Core migrations, LINQ queries |
| Front end | Angular 22 (standalone components, signals) | Asked for alongside .NET in job posts |
| Tests | xUnit + `WebApplicationFactory` (API), Vitest (Angular) | |
| CI | GitHub Actions with a SQL Server service container | |

## 7. Data model

```
items      id, asset_tag (unique), name, category, condition, notes,
           archived, created_at, updated_at
borrowers  id, name, department, contact, archived, created_at        (M1)
loans      id, item_id → items, borrower_id → borrowers,
           checked_out_at, due_at, returned_at, return_note           (M1)
```

## 8. API (v1)

| Method | Endpoint | Purpose | Milestone |
|---|---|---|---|
| GET | `/api/items?search=&status=` | List items | M0 |
| GET | `/api/items/{id}` | One item | M0 |
| POST | `/api/items` | Add an item | M0 |
| PUT | `/api/items/{id}` | Edit an item | M1 |
| GET/POST | `/api/borrowers` | List / add borrowers | M1 |
| POST | `/api/loans` | Check out | M1 |
| POST | `/api/loans/{id}/return` | Return | M1 |
| GET | `/api/loans?overdue=true` | Overdue list | M1 |
| GET | `/api/items/{id}/loans` | Item history, newest first | M1 |
| GET | `/api/dashboard` | Counts | M1 |

## 9. Milestones

| # | Milestone | Scope |
|---|---|---|
| M0 | Foundations | Repo, spec, API + Angular skeletons, items table and migration, list and add items end to end, tests, CI |
| M1 | Loans | Borrowers, check-out, return, overdue, item history, dashboard |
| M2 | Sign-in | Custodian accounts, protected writes |
| M3 | Polish and release | Search/filter, accessibility pass, deploy, README screenshots |
