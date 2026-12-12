# DocVault API — Design

Date: 2026-12-12
Status: waiting for approval

## 1. Why we build this

- The owner is applying for a developer job at M-Files (a document management company).
- The owner knows backend work well (Laravel/PHP, FastAPI, Next.js, PostgreSQL) but is new to C# and .NET.
- The project must show recruiters and the interviewer that the owner can build a clean .NET API.
- It is a **learning project**. The owner must understand every line, because the interviewer will ask about it.

**Success looks like:**
- A recruiter clones the repo, runs one command, opens Swagger, logs in and tries the API.
- The owner can explain every design choice in the interview, especially tenant separation.
- Tests prove that company A cannot see company B's documents.
- GitHub Actions is green.

## 2. Goals, non-goals, anti-goals

**Goals**
1. Login with JWT. Each user belongs to one company.
2. Upload a document. The file is stored on local disk. The details are stored in PostgreSQL.
3. Metadata: title, type (`Invoice`, `Contract`, `Report`) and tags. Set at upload, can be changed later.
4. Search by type, tag or title. Filters can be combined.
5. Download a document (latest version).
6. Tenant separation: each company sees only its own documents.
7. Version history: a new upload to an existing document keeps the old file. Users can list versions and download any version.

**Non-goals (we say no to these)**
- Register endpoint. Companies and users come from seed data.
- User roles (admin/member). All users in a company have the same rights.
- Delete documents or files.
- Restore an old version.
- Cloud storage (S3/Azure Blob), full-text search inside files, a frontend, refresh tokens.

**Anti-goals (this would be a failure, even if the code works)**
- Code the owner cannot explain.
- A data leak between companies, or a test suite that does not prove there is none.
- Secrets in git.
- A project that grows past ~2 weeks of evenings.
- Heavy architecture (many layers, many libraries) that hides simple logic.

## 3. Constraints

- **.NET 10** (current LTS, supported until 2028-11-14). Checked with Context7 on 2026-12-12. .NET 11 is STS, so we do not use it.
- ASP.NET Core Web API with **controllers**. Reason: controllers are closest to Laravel controllers, and most company code bases (likely M-Files too) use them.
- EF Core 10 with PostgreSQL (Npgsql provider) and migrations.
- xUnit (v3) for tests. Unit tests plus integration tests with `WebApplicationFactory`.
- Swagger UI page, so a recruiter can try the API in the browser.
- Docker Compose starts the API and the database with one command.
- GitHub Actions builds and runs all tests on every push.
- One feature per git branch. Small commits with clear messages.
- Every library version and API is checked with Context7 at the step where it is used.
- The .NET SDK is not installed on the owner's Mac yet. Docker and git are installed.

## 4. Approaches we considered (tenant separation)

| Approach | Trade-off | Chosen? |
|---|---|---|
| **A. EF Core global query filter** | One rule in the `DbContext`. EF adds `WHERE CompanyId = @current` to every query on its own. Like a Laravel global scope. Cannot be forgotten in new queries. Risk: `IgnoreQueryFilters()` turns it off. | **Yes** |
| B. Manual `.Where(CompanyId == …)` in every service | Simple to read, but one forgotten line is a leak. | No |
| C. PostgreSQL row-level security | Strongest, but too much to learn in 2 weeks. | No. Listed under "what I would add next". |

The owner picked A.

**Second safety line:** a document from another company gives `404 Not Found`, not `403 Forbidden`. The API does not even say the document exists.

## 5. The design

### 5.1 Project structure

```
doc-vault-api/
├── DocVault.slnx                      (solution file; format to confirm with Context7 in step 0)
├── src/DocVault.Api/
│   ├── Controllers/                   thin: read request, call service, return result
│   ├── Services/                      the logic (DocumentService, AuthService, ...)
│   ├── Data/                          AppDbContext, entity configs, migrations, seed data
│   ├── Domain/                        entities: Company, User, Document, DocumentVersion
│   ├── Contracts/                     request and response classes (DTOs)
│   ├── Storage/                       IFileStorage + LocalDiskFileStorage
│   ├── Tenancy/                       ICurrentTenant + implementation that reads the JWT
│   └── Program.cs                     DI setup and the middleware pipeline
├── tests/DocVault.UnitTests/          services tested alone, with fakes
├── tests/DocVault.IntegrationTests/   real HTTP calls + real PostgreSQL (Testcontainers)
├── Dockerfile
├── docker-compose.yml
├── .github/workflows/ci.yml
└── README.md
```

Three projects, not a 4–5 layer "Clean Architecture". Reason: the API is small. Folders give the same order with less code to explain.

### 5.2 Data model

| Entity | Fields |
|---|---|
| `Company` | `Id` (Guid), `Name` |
| `User` | `Id`, `Email` (unique), `PasswordHash`, `CompanyId` |
| `Document` | `Id`, `CompanyId`, `Title`, `Type` (enum), `Tags` (PostgreSQL `text[]`), `CurrentVersion` (int), `CreatedAt`, `UpdatedAt` |
| `DocumentVersion` | `Id`, `DocumentId`, `CompanyId`, `VersionNumber`, `OriginalFileName`, `StoredPath`, `ContentType`, `SizeBytes`, `UploadedAt`, `UploadedByUserId` |

- `DocumentVersion` also has `CompanyId`. So the query filter works on it directly, without a join.
- Unique index on (`DocumentId`, `VersionNumber`).
- `Tags` as a PostgreSQL array (my call). It is one column, easy to search. A separate `Tag` table would teach many-to-many relations, but it costs more code.
- Ids are `Guid`. Reason: ids in URLs cannot be guessed (`/documents/1`, `/documents/2`).

### 5.3 Tenant separation (the most important part)

1. At login, the JWT gets a `company_id` claim (a claim is one piece of data inside the token).
2. `ICurrentTenant` reads `company_id` from the current HTTP request.
3. `AppDbContext` gets `ICurrentTenant` through dependency injection.
4. `AppDbContext` adds a named query filter on `Document` and `DocumentVersion`: `CompanyId == currentCompanyId`.
5. When a document is created, the service sets `CompanyId` from `ICurrentTenant`. The client never sends `CompanyId`.
6. No code in `src/` calls `IgnoreQueryFilters()`, except the seeder in `Data/Seeding/` (it runs at start, with no logged-in user, and must check if sample documents exist). A test checks this rule. The login query on `User` runs without a tenant (users are not filtered).

### 5.4 Endpoints

All endpoints except login need a valid JWT.

| Method | Path | What it does |
|---|---|---|
| POST | `/api/auth/login` | Email + password → JWT |
| POST | `/api/documents` | Upload (multipart form: file, title, type, tags) → version 1 |
| GET | `/api/documents?type=&tag=&title=` | Search. Filters combine with AND. Title: contains, ignores upper/lower case |
| GET | `/api/documents/{id}` | Details of one document |
| PUT | `/api/documents/{id}/metadata` | Change title, type, tags |
| GET | `/api/documents/{id}/download` | Download latest version |
| POST | `/api/documents/{id}/versions` | Upload a new file → new version |
| GET | `/api/documents/{id}/versions` | List all versions |
| GET | `/api/documents/{id}/versions/{n}/download` | Download version n |

### 5.5 Input checks and errors

- Built-in checks with data annotations (`[Required]`, `[MaxLength]`) on request classes. With `[ApiController]`, ASP.NET Core returns `400` with clear messages on its own. No extra library (my call; FluentValidation would add a library to learn).
- File checks in the service: not empty, max 10 MB, allowed extensions `.pdf .docx .txt .png .jpg .jpeg`.
- Title: required, max 200 chars. Tags: max 10, each max 50 chars.
- All errors use the standard `ProblemDetails` JSON format (a standard error shape from RFC 9457).
- Wrong login → `401`. Not found or other company → `404`.

### 5.6 File storage

- `IFileStorage` interface with `SaveAsync`, `OpenReadAsync`. One implementation: `LocalDiskFileStorage`.
- Path on disk: `{root}/{companyId}/{documentId}/v{n}-{guid}{ext}`. The original file name is **never** used in the path (protects against path tricks like `../../`).
- The original file name is stored in the database and sent back in the download response.
- The root folder comes from configuration. In Docker it is a named volume.
- Unit tests use a fake `IFileStorage`.

### 5.7 Login and passwords

- Passwords hashed with ASP.NET Core's `PasswordHasher<T>` (my call; no full ASP.NET Identity, which is too big for this).
- JWT signed with HMAC-SHA256. Lifetime 60 minutes. Claims: user id, email, `company_id`.
- Swagger UI has an "Authorize" button for the token.

### 5.8 Seed data

- 2 companies: "Acme Corp" and "Globex Ltd". 2 users each.
- Passwords are demo-only and written in the README.
- **Sample documents (owner's choice):** 2 small `.txt` documents per company, with a title, type and tags. At start, the app writes the files to the storage folder and saves their details. One sample document has 2 versions, so the version history can be tried at once.
- The seed code sets `CompanyId` itself. There is no logged-in user at start, and the query filter only works on reads, not on inserts. The seed only adds data when the tables are empty, so a restart does not add copies.
- Seeding method (EF Core `UseSeeding` or `HasData`) is checked with Context7 in that step.
- Companies and users are seeded in step 2. Sample documents are seeded in step 7, because they need the file storage from step 5.

### 5.9 Configuration and secrets

- `appsettings.json`: settings with no secrets.
- Secrets (`Jwt__Key`, connection string password) come from environment variables.
- For local `dotnet run`: .NET User Secrets (stored outside the repo).
- For Docker Compose: values in `docker-compose.yml` that are clearly marked **demo only**, so one command works. The README says that a real deployment uses real secrets from the environment. (Owner's choice.)
- .NET does not read `.env` files on its own. Settings come from `appsettings.json`, User Secrets (Development only) and environment variables (`Jwt__Key` → `Jwt:Key`). No `DotNetEnv` package.
- `appsettings.json` has no secret values, not even empty demo ones.

### 5.10 Tests

**Unit tests** (`DocVault.UnitTests`): only pure logic, with no database. Examples: file checks, the next version number, metadata rules, JWT creation. (My call.) Services use `AppDbContext` directly, with no repository layer. Reason: EF Core's in-memory database does not support PostgreSQL `text[]` and does not test query filters well, and a repository layer is the extra layer the anti-goals warn about. All code that uses the database is tested in the integration tests.

**Integration tests** (`DocVault.IntegrationTests`): `WebApplicationFactory` starts the real API in memory. Testcontainers starts a real PostgreSQL in Docker. Reason: the query filter and `text[]` must be tested on real PostgreSQL, not a fake database.

**Tenant tests (must have).** A user of company A, with a document of company B:
- Search does not return B's document.
- `GET /documents/{bId}` → 404
- `GET .../download` → 404
- `PUT .../metadata` → 404, and B's document is unchanged
- `POST .../versions` → 404, and no new version
- `GET .../versions` and `.../versions/{n}/download` → 404
- A call without a token → 401

### 5.11 Docker and CI

- `Dockerfile`: multi-stage build (one stage builds, a small stage runs).
- `docker-compose.yml`: `db` (PostgreSQL) + `api`. The API applies migrations at start (fine for a demo; noted in README).
- Swagger is on in the Docker setup, because the demo needs it.
- `.github/workflows/ci.yml`: install .NET 10, restore, build, run all tests (GitHub's Linux runners have Docker, so Testcontainers works).

### 5.12 README

- What it does in 3 sentences.
- Run: `docker compose up`, then open Swagger.
- Demo users.
- Diagram (Mermaid, which GitHub shows as a picture): Client → API (Controllers → Services → DbContext / FileStorage) → PostgreSQL / disk.
- Design choices and why (tenant filter, 404 instead of 403, Guid ids, file paths).
- What I would add next: PostgreSQL row-level security, cloud storage, roles, full-text search, virus scan, refresh tokens.

## 6. Steps in order

Each step is one git branch. For each step: explain the .NET idea, compare to Laravel, show the code, the owner types or reviews it, then commit.

The plan is a **teaching plan**: every task holds the decisions (files, names, signatures, exact tests), the .NET idea, a Laravel comparison when it helps, and a short "what the interviewer may ask" note. The code itself is written live in each task, after a Context7 check, so it is not based on memory. Tasks are split by idea, small enough to type and understand in one sitting.

| # | Branch | What we build | What you learn | Evenings |
|---|---|---|---|---|
| 0 | `main` | Install .NET 10 SDK, `git init`, solution, `.gitignore`, empty README | `dotnet` CLI, `.csproj` vs `composer.json`, solution files | 0.5 |
| E | `feature/csharp-exercises` | 3 console exercises in `csharp-exercises/` (see 6.1) | Plain C# before the frameworks | 2.5 |
| 1 | `feature/skeleton` | Web API with controllers, a health endpoint, Swagger UI, appsettings | `Program.cs`, middleware pipeline (like Laravel middleware), dependency injection basics, configuration | 1 |
| 2 | `feature/database` | Entities, `AppDbContext`, first migration, Postgres in Docker Compose, seed data | EF Core vs Eloquent, migrations, `DbContext` lifetime | 1.5 |
| 3 | `feature/auth` | Login, password hash, JWT, `[Authorize]`, Swagger "Authorize" button | Authentication middleware, claims, options pattern | 1.5 |
| 4 | `feature/tenant-isolation` | `ICurrentTenant`, query filter, integration test setup (WebApplicationFactory + Testcontainers), first tenant tests | Global query filters, scoped services, integration testing in .NET | 1.5 |
| 5 | `feature/upload` | `IFileStorage`, upload with metadata, get by id, file checks, ProblemDetails | `IFormFile`, interfaces + DI, validation, async/await | 1.5 |
| 6 | `feature/search-metadata` | Search endpoint, update metadata, tests | LINQ queries (like the query builder), query string binding | 1 |
| 7 | `feature/versions-download` | Download, new version, list versions, download version, all tenant tests, sample document seed | File streaming, `FileResult`, transactions | 2 |
| 8 | `feature/docker-ci` | Dockerfile, full compose, GitHub Actions | Multi-stage builds, CI for .NET | 1 |
| 9 | `feature/readme` | README with diagram, choices, next steps | Explaining design to recruiters | 0.5 |

Total: about 14 evenings (11.5 for the API + 2.5 for the exercises).

Tenant tests come in step 4, early on purpose. Every later feature then adds its own tenant test.

### 6.1 Step E: plain C# exercises (owner's request, added 2026-12-12)

The owner learns plain C# before the API. The API starts only after all 3 exercises are done.

- Folder `csharp-exercises/` in this repository. One console project per exercise. They are **not** part of the API solution, so CI does not build them.
- For each exercise: Claude explains the idea and gives the task. **The owner writes the code alone.** Then Claude reviews it and explains what to improve.
- The exercises use documents and tags, so they lead into the API.

| # | Folder | Topic | Task in short |
|---|---|---|---|
| E1 | `01-classes` | classes, properties, constructors, enums, records, null safety, exceptions | A `Document` with title, type and tags that refuses bad data |
| E2 | `02-linq` | `List<T>`, lambdas, LINQ (`Where`, `Select`, `OrderBy`, `GroupBy`), `IEnumerable` | Search and group a list of documents |
| E3 | `03-async` | `Task`, `async`/`await`, file I/O, `Task.WhenAll`, `CancellationToken` | Save documents as files and read them back |

## 7. Left to the builder / to check during the work

- Exact package versions: checked with Context7 at each step.
- Solution file format (`.sln` or the newer `.slnx`): checked in step 0.
- Seeding method: checked in step 2.
- Small details the builder decides: tag match rules (exact, ignore case), search paging, two new-version uploads at the same moment (unique index → `409 Conflict`), cleaning up a file when the database save fails, PUT replaces all metadata, which Swagger UI package.
