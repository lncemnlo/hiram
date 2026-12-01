# Hiram

A web app for keeping track of shared equipment in a school or office: who has the projector, when it's due back, and what's overdue.

> **Status: foundations done (M0).** You can add and search items. Borrowing and returning arrive in M1. See [docs/PROGRESS.md](docs/PROGRESS.md).

## What works now

- **Items:** add equipment with an asset tag, name, category, condition and notes; list and search by name, tag or category.
- **Rules enforced by the API and the database:** asset tags are unique (ignoring case and spaces), required fields can't be blank, lengths are limited, and errors come back as RFC 7807 problem details with a message a person can act on.
- **Quality:** API integration tests against a real SQL Server database built from the EF Core migrations; Angular component tests with Vitest; CI on GitHub Actions for both.

## Stack

| Part | Tech |
|---|---|
| API | ASP.NET Core 10 Web API, C#, Entity Framework Core 10 |
| Database | SQL Server (Express locally, a container in CI) |
| Front end | Angular 22 (standalone components, signals, reactive forms) |
| Tests | xUnit + WebApplicationFactory, Vitest |

## Project structure

```
hiram/
├── api/
│   ├── src/Hiram.Api/         Controllers, domain, EF Core context and migrations
│   └── tests/Hiram.Api.Tests/ Integration tests (real SQL Server)
├── web/                       Angular app
└── docs/                      Spec and progress log
```

## Run it locally

Requirements: .NET SDK 10, SQL Server Express (instance `SQLEXPRESS`), Node.js 22+.

```bash
cd api
dotnet tool restore
dotnet ef database update --project src/Hiram.Api
dotnet run --project src/Hiram.Api --launch-profile http    # API on http://localhost:5284

cd ../web
npm install
npm start                                                   # app on http://localhost:4200
```

## Tests

```bash
cd api && dotnet test          # needs SQL Server; set HIRAM_TEST_SQL to use another server
cd web && npm run test:ci
```

## Docs

- [Specification](docs/SPEC.md)
- [Progress and decisions](docs/PROGRESS.md)
