# DocVault API

DocVault is a document management API built with **ASP.NET Core** and **.NET 10**.
Companies upload documents, add metadata (title, type, tags), search them and keep a full version history.
Each company sees **only its own documents**. This rule is enforced in one place, in the database layer.

> **Status: in progress.** This is a learning project. The design and plan are done.
> Right now I am learning plain C# with small exercises. The API is the next step.
> See [Progress](#progress) for what is done and what comes next.

---

## Contents

- [Why this project](#why-this-project)
- [Features](#features)
- [Tech stack](#tech-stack)
- [Architecture](#architecture)
- [API endpoints](#api-endpoints)
- [Key design choices](#key-design-choices)
- [Progress](#progress)
- [Run the C# exercises](#run-the-c-exercises)
- [Project structure](#project-structure)
- [Documentation](#documentation)
- [What I would add next](#what-i-would-add-next)

---

## Why this project

I have backend experience with Laravel/PHP, FastAPI, Next.js and PostgreSQL.
I am new to C# and .NET. I build this project to learn .NET properly and to show a clean, tested API.

My rules for the project:

- I must be able to explain every line.
- Keep the architecture simple. No extra layers that hide simple logic.
- Tests must **prove** that one company cannot see another company's documents.
- No secrets in git.

## Features

Planned features of the API:

| Feature | Details |
|---|---|
| Login | JWT (a signed login token). Each user belongs to one company. |
| Upload | Upload a file with title, type (`Invoice`, `Contract`, `Report`) and tags. The file goes to disk, the details go to PostgreSQL. |
| Metadata | Change title, type and tags later. |
| Search | Filter by type, tag and title. Filters can be combined. |
| Download | Download the latest version or any older version. |
| Version history | A new upload keeps the old file. List all versions of a document. |
| Tenant separation | Each company (a "tenant") sees only its own documents. |

## Tech stack

| Part | Choice |
|---|---|
| Language / runtime | C#, .NET 10 (LTS) |
| Web framework | ASP.NET Core Web API with controllers |
| Database | PostgreSQL with EF Core 10 (Npgsql provider) and migrations |
| Auth | JWT, passwords hashed with `PasswordHasher<T>` |
| API docs | Swagger UI |
| Tests | xUnit v3, `WebApplicationFactory`, Testcontainers (real PostgreSQL in Docker) |
| Run | Docker Compose (API + database) |
| CI | GitHub Actions (build and test on every push) |

## Architecture

```mermaid
flowchart LR
    Client["Client<br/>(Swagger UI, curl)"] --> Controllers
    subgraph API["DocVault.Api"]
        Controllers --> Services
        Services --> DbContext["AppDbContext<br/>(+ tenant query filter)"]
        Services --> Storage["IFileStorage<br/>(LocalDiskFileStorage)"]
        Tenant["ICurrentTenant<br/>(reads company_id from JWT)"] --> DbContext
    end
    DbContext --> DB[("PostgreSQL")]
    Storage --> Disk[("Local disk")]
```

- **Controllers** are thin. They read the request, call a service and return the result.
- **Services** hold the logic.
- **AppDbContext** adds the company filter to every query on its own.
- **IFileStorage** saves and reads files. Tests use a fake version.

## API endpoints

All endpoints except login need a valid JWT.

| Method | Path | What it does |
|---|---|---|
| POST | `/api/auth/login` | Email + password → JWT |
| POST | `/api/documents` | Upload a file with metadata → version 1 |
| GET | `/api/documents?type=&tag=&title=` | Search documents |
| GET | `/api/documents/{id}` | Details of one document |
| PUT | `/api/documents/{id}/metadata` | Change title, type and tags |
| GET | `/api/documents/{id}/download` | Download the latest version |
| POST | `/api/documents/{id}/versions` | Upload a new version |
| GET | `/api/documents/{id}/versions` | List all versions |
| GET | `/api/documents/{id}/versions/{n}/download` | Download version `n` |

## Key design choices

**1. Tenant separation with an EF Core global query filter**
The login token holds a `company_id` claim. `AppDbContext` adds `WHERE CompanyId = @current` to every
query on `Document` and `DocumentVersion`. A developer cannot forget it in a new query.
This works like a global scope in Laravel.

| Option | Why not chosen |
|---|---|
| `.Where(CompanyId == ...)` in every service | One forgotten line is a data leak. |
| PostgreSQL row-level security | Strongest option, but too much to learn for this project. Listed under next steps. |

**2. `404 Not Found`, not `403 Forbidden`, for other companies' documents**
The API does not even say that the document exists.

**3. The client never sends `CompanyId`**
The server always takes it from the login token.

**4. Guid ids**
Ids in URLs cannot be guessed (`/documents/1`, `/documents/2`, ...).

**5. Safe file paths**
Files are stored as `{root}/{companyId}/{documentId}/v{n}-{guid}{ext}`.
The original file name is never used in the path. This blocks path tricks like `../../`.
The original name is kept in the database and sent back on download.

**6. Simple structure**
One API project with folders, not a 4–5 layer "Clean Architecture". The API is small, so folders give the same order with less code.

**7. Integration tests on real PostgreSQL**
EF Core's in-memory database does not support PostgreSQL arrays (`text[]`) and does not test query filters well.
So the tests start a real PostgreSQL with Testcontainers.

## Progress

| # | Step | Status |
|---|---|---|
| 0 | Setup: .NET 10 SDK, solution, `.gitignore` | ✅ Done |
| E1 | C# exercise: classes, records, enums, exceptions | ✅ Done |
| E2 | C# exercise: LINQ and lambdas | 🔄 In progress |
| E3 | C# exercise: async/await and file I/O | ⏳ Planned |
| 1 | API skeleton, Swagger, health endpoint | ⏳ Planned |
| 2 | Database, entities, migrations, seed data | ⏳ Planned |
| 3 | Login with JWT | ⏳ Planned |
| 4 | Tenant separation + first integration tests | ⏳ Planned |
| 5 | Upload and file storage | ⏳ Planned |
| 6 | Search and metadata update | ⏳ Planned |
| 7 | Versions and download | ⏳ Planned |
| 8 | Docker and GitHub Actions | ⏳ Planned |
| 9 | Final README | ⏳ Planned |

When step 8 is done, the whole app will start with one command: `docker compose up`.

## Run the C# exercises

Before the API, I learn plain C# with small console programs in `csharp-exercises/`.
They use documents and tags, so they lead into the API.

**You need:** the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/AliAlTaweel/doc-vault-api-donet.git
cd doc-vault-api-donet

dotnet run --project csharp-exercises/01-classes
```

| Exercise | Topic | Task |
|---|---|---|
| `01-classes` | Classes, properties, constructors, enums, records, null safety, exceptions | A `Document` with title, type and tags that refuses bad data |
| `02-linq` | `List<T>`, lambdas, LINQ (`Where`, `Select`, `OrderBy`, `GroupBy`) | Search and group a list of documents |
| `03-async` | `Task`, `async`/`await`, file I/O, `Task.WhenAll`, `CancellationToken` | Save documents as files and read them back |

## Project structure

Now:

```
doc-vault-api/
├── DocVault.slnx                 solution file
├── global.json                   pins the .NET SDK version
├── csharp-exercises/             plain C# learning exercises
└── docs/superpowers/
    ├── specs/                    design document
    └── plans/                    step-by-step plan
```

Planned:

```
├── src/DocVault.Api/
│   ├── Controllers/              read request, call service, return result
│   ├── Services/                 the logic
│   ├── Data/                     AppDbContext, migrations, seed data
│   ├── Domain/                   Company, User, Document, DocumentVersion
│   ├── Contracts/                request and response classes (DTOs)
│   ├── Storage/                  IFileStorage + LocalDiskFileStorage
│   └── Tenancy/                  ICurrentTenant
├── tests/DocVault.UnitTests/
├── tests/DocVault.IntegrationTests/
├── Dockerfile
├── docker-compose.yml
└── .github/workflows/ci.yml
```

## Documentation

- [Design document](docs/superpowers/specs/2026-12-12-docvault-design.md) — goals, data model, design choices
- [Implementation plan](docs/superpowers/plans/2026-12-12-docvault-api.md) — every step in order

## What I would add next

- PostgreSQL row-level security, as a second safety line for tenant separation
- Cloud storage (S3 or Azure Blob)
- User roles (admin / member)
- Full-text search inside files
- Virus scan on upload
- Refresh tokens
