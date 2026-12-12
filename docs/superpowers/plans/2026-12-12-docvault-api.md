# DocVault API Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.
>
> **For this project:** it is a teaching project. The owner types or reviews every line. For each task: check the APIs with Context7, explain the "Idea", give the "Laravel" comparison, show the code, wait for the owner, then run the tests and commit.

**Goal:** A small, multi-company document API in ASP.NET Core (.NET 10). Companies upload, tag, search, download and version their documents, and no company can see another company's documents.

**Architecture:** One Web API project with thin controllers and service classes. EF Core 10 talks to PostgreSQL. A named global query filter on `CompanyId` separates companies. Files are stored on local disk behind `IFileStorage`. Errors are thrown as small app exceptions, and one `IExceptionHandler` turns them into `ProblemDetails`.

**Tech Stack:** .NET 10 (LTS), ASP.NET Core controllers, EF Core 10 + Npgsql, JWT bearer auth, built-in OpenAPI + Swashbuckle Swagger UI, xUnit v3, `WebApplicationFactory`, Testcontainers (PostgreSQL), Docker Compose, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-12-docvault-design.md`

## Global Constraints

- Target framework `net10.0` in every project. No .NET 11.
- Every package version and every API is checked with Context7 in the task that adds it.
- Controllers only, no minimal APIs. The only exception: `MapOpenApi()` for the OpenAPI JSON.
- Controllers stay thin: read the request, call one service method, return the result.
- No code in `src/` calls `IgnoreQueryFilters()`, except `src/DocVault.Api/Data/Seeding/`.
- The client never sends `CompanyId`. It always comes from the JWT through `ICurrentTenant`.
- A document of another company gives `404`, never `403`.
- All errors are `ProblemDetails` JSON.
- File limits: max 10 MB (10 × 1024 × 1024 bytes). Extensions `.pdf .docx .txt .png .jpg .jpeg` (case does not matter).
- Title: required, max 200 chars. Tags: max 10, each max 50 chars.
- JWT: HMAC-SHA256, 60 minutes, claims `sub` (user id), `email`, `company_id`.
- No secret values in `appsettings*.json`. Demo values only in `docker-compose.yml`, marked `# demo only`. Locally: User Secrets.
- One branch per task (`feature/...`). Small commits. Every commit message ends with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`.
- Seeded users (README lists them), password `Demo123!` for all:
  `alice@acme.test`, `bob@acme.test` (Acme Corp), `carol@globex.test`, `dave@globex.test` (Globex Ltd).

## Review Focus

1. **Title search with `%` or `_`** (for example `100%`): treated as normal text, not as a wildcard. → test in Task 6.
2. **File name tricks** (`../../etc/passwd.txt`, `REPORT.PDF`, no extension): upper-case extensions are allowed, a missing extension gives `400`, and the disk path never contains the user's file name. → tests in Task 5.
3. **Bad or expired token** (wrong signature, expired, missing): always `401`, never `500`. → test in Task 3.
4. **Version number that does not exist** (`0`, `-1`, `99`): `404`. → test in Task 7.
5. **Tags that differ only in case or repeat** (`Tax`, `tax `, `TAX`): stored once as `tax`, and search for `TAX` finds it. → unit test in Task 5, integration test in Task 6.

---

## File map

```
DocVault.slnx (or .sln — Task 0 decides with Context7)
src/DocVault.Api/
  Program.cs                              DI + middleware pipeline
  appsettings.json, appsettings.Development.json
  Controllers/HealthController.cs         GET /api/health
  Controllers/AuthController.cs           login, me
  Controllers/DocumentsController.cs      upload, search, get, metadata
  Controllers/DocumentVersionsController.cs  versions + downloads
  Contracts/                              request/response records
  Domain/Company.cs, User.cs, Document.cs, DocumentVersion.cs, DocumentType.cs
  Data/AppDbContext.cs                    DbSets + tenant filter
  Data/Configurations/*.cs                one IEntityTypeConfiguration per entity
  Data/Migrations/                        generated
  Data/Seeding/DemoSeeder.cs              companies, users, sample documents
  Auth/JwtOptions.cs, TokenService.cs, AuthService.cs
  Tenancy/ICurrentTenant.cs, HttpCurrentTenant.cs
  Storage/IFileStorage.cs, LocalDiskFileStorage.cs, StorageOptions.cs
  Documents/FileRules.cs, MetadataRules.cs, DocumentService.cs, DocumentVersionService.cs
  Errors/AppExceptions.cs, AppExceptionHandler.cs
tests/DocVault.UnitTests/                 FileRules, MetadataRules, TokenService
tests/DocVault.IntegrationTests/
  DocVaultApiFactory.cs                   WebApplicationFactory + Postgres container
  ApiTestHelpers.cs                       login, upload helpers
  HealthTests.cs, SeedTests.cs, AuthTests.cs, TenantFilterTests.cs,
  UploadTests.cs, SearchAndMetadataTests.cs, VersionsAndDownloadTests.cs
Dockerfile, docker-compose.yml, .dockerignore, .gitignore
.github/workflows/ci.yml
README.md
```

---

### Task 0: Tools and empty solution

**Branch:** `main` (setup only)

**Files:**
- Create: `.gitignore` (from `dotnet new gitignore`), `DocVault.slnx`, `global.json`, `README.md` (title only)

**Idea:** the `dotnet` CLI creates, builds, tests and runs projects. A `.csproj` lists the packages and settings of one project. A solution file groups the projects. `global.json` fixes the SDK version.
**Laravel:** `.csproj` ≈ `composer.json`, `dotnet add package` ≈ `composer require`, `dotnet run` ≈ `php artisan serve`.
**Interview:** "What is the difference between the SDK and the runtime?"

- [ ] **Step 1:** Check with Context7 how to install the .NET 10 SDK on macOS (official installer or Homebrew). Install it.
- [ ] **Step 2:** Run `dotnet --version`. Expected: `10.0.x`.
- [ ] **Step 3:** Check with Context7 whether `dotnet new sln` makes `.slnx` in .NET 10. Create the solution, `.gitignore` and `global.json` (`dotnet new globaljson --sdk-version <installed>`).
- [ ] **Step 4:** Add `.superpowers/` to `.gitignore` (work notes, not project code). Commit: `chore: add solution, gitignore and global.json`.

---

## Phase E: plain C# exercises (before the API)

**Branch:** `feature/csharp-exercises`. **Spec:** section 6.1.

**How these tasks work (different from the API tasks):** Claude explains the idea and gives the task. **The owner writes all the code.** Claude does not show a solution first. When the owner says "done", Claude runs it, reviews it, and explains what to improve. The owner fixes it, then commits. There are no unit tests here; each task has a "Done when" list, and Claude checks it by running the program.

Each exercise is a console project: `dotnet new console -o csharp-exercises/0N-name`. Run with `dotnet run --project csharp-exercises/0N-name`. The projects are not added to `DocVault.slnx`.

### Task E1: Classes — a `Document` that refuses bad data

**Folder:** `csharp-exercises/01-classes/`

**Idea:** a class has **properties** (`public string Title { get; private set; }`) and a **constructor** that checks the input. An `enum` is a fixed list of values. A `record` is a small class compared by value. Nullable reference types (`string?`) make "can be null" part of the type, so the compiler warns you.
**Laravel:** a class with typed properties, like a PHP 8 class with `readonly` and constructor promotion; throwing `ArgumentException` ≈ throwing `InvalidArgumentException`.

**Task for the owner:**
- `enum DocumentType { Invoice, Contract, Report }`
- `class Document` with `Guid Id`, `string Title`, `DocumentType Type`, a read-only list of tags, `DateTimeOffset CreatedAt`.
- The constructor throws `ArgumentException` with a clear message when the title is empty or longer than 200 chars.
- `AddTag(string tag)`: trim, lower case, ignore duplicates, max 10 tags (throw after that).
- `Rename(string newTitle)`: same title rules.
- A `record DocumentSummary(Guid Id, string Title, DocumentType Type)` and a method `ToSummary()`.
- `Program.cs` creates 3 documents, adds tags, prints them, and shows one caught `ArgumentException`.

**Done when:** `dotnet run` prints the 3 documents with their tags; `AddTag("Tax")` then `AddTag(" tax ")` gives one tag `tax`; an empty title prints the error message, not a crash; `dotnet build` has 0 warnings.

- [ ] **Step 1:** Claude explains the idea. The owner writes the code.
- [ ] **Step 2:** Claude runs it, checks "Done when", and reviews. The owner fixes.
- [ ] **Step 3:** Commit: `exercise: add classes exercise (Document)`.

### Task E2: Lists and LINQ — search a list of documents

**Folder:** `csharp-exercises/02-linq/` (copy the `Document` types from E1, or reference that project — owner's choice)

**Idea:** `List<T>` is a typed list. A lambda is a small function: `d => d.Type == DocumentType.Invoice`. LINQ methods (`Where`, `Select`, `OrderBy`, `GroupBy`, `Any`, `Count`, `SelectMany`, `Distinct`) work on any `IEnumerable<T>`. They run **only when you read the result** (deferred execution).
**Laravel:** ≈ Collections: `collect($docs)->where(...)->sortBy(...)->groupBy(...)`.

**Task for the owner:** make a list of 10 documents in code, then write one method for each:
1. All invoices, newest first.
2. All documents with a given tag (ignore case).
3. Titles that contain a word (ignore case).
4. Count per type (`GroupBy`), printed as `Invoice: 4`.
5. All distinct tags, sorted A–Z (`SelectMany` + `Distinct`).
6. Page 2 with page size 3 (`Skip` + `Take`).

**Done when:** each of the 6 results prints with a heading; the owner can explain in their own words why calling `.ToList()` matters and what "deferred execution" means.

- [ ] **Step 1:** Claude explains the idea. The owner writes the code.
- [ ] **Step 2:** Claude runs it, checks "Done when", and reviews. The owner fixes.
- [ ] **Step 3:** Commit: `exercise: add LINQ exercise (document search)`.

### Task E3: async/await — save and read document files

**Folder:** `csharp-exercises/03-async/`

**Idea:** `async`/`await` lets the program wait for disk or network **without blocking a thread**. A method returns `Task` or `Task<T>`. `Task.WhenAll` waits for many tasks at once. A `CancellationToken` lets the caller say "stop". `await using` closes a stream when you are done.
**Laravel:** PHP waits in a blocking way. The closest idea is a queued job, but `await` is inside the same request. In ASP.NET Core, every controller action that uses the database or disk is `async`.

**Task for the owner:**
- `interface IDocumentStore { Task SaveAsync(Guid id, string content, CancellationToken ct); Task<string> ReadAsync(Guid id, CancellationToken ct); }`
- `class FolderDocumentStore : IDocumentStore` writes `{id}.txt` into a temp folder (`Path.GetTempPath()`).
- `Program.cs`: save 5 documents **at the same time** with `Task.WhenAll`, then read them back and print them.
- Reading an id that does not exist throws a clear exception, and `Program` catches it.
- Make a `CancellationTokenSource` that cancels after 1 ms, pass it to a save of 1000 files, and catch `OperationCanceledException`.

**Done when:** the 5 contents print correctly; the missing id prints a clear message; the cancel case prints "cancelled", not a crash; there are no `.Result` or `.Wait()` calls in the code.

- [ ] **Step 1:** Claude explains the idea. The owner writes the code.
- [ ] **Step 2:** Claude runs it, checks "Done when", and reviews. The owner fixes.
- [ ] **Step 3:** Commit: `exercise: add async exercise (document files)`. Merge the branch to `main` only after the owner says all 3 are done.

---

### Task 1: Skeleton with Swagger and a health check

**Branch:** `feature/skeleton`

**Files:**
- Create: `src/DocVault.Api/` (from `dotnet new webapi --use-controllers`), `Controllers/HealthController.cs`
- Create: `tests/DocVault.IntegrationTests/` (xUnit v3), `DocVaultApiFactory.cs`, `HealthTests.cs`
- Create: `tests/DocVault.UnitTests/` (xUnit v3, empty for now)
- Delete: the template's `WeatherForecast` files

**Interfaces:**
- Produces: `DocVaultApiFactory : WebApplicationFactory<Program>` (later tasks extend it). `GET /api/health` → `200 {"status":"ok"}`.

**Idea:** `Program.cs` has two parts. First the **services** are registered (dependency injection: you tell .NET "when a class asks for `IFoo`, give it `Foo`"). Then the **middleware pipeline** runs for each request, in order. Service lifetimes: singleton, scoped (one per request), transient.
**Laravel:** `builder.Services.Add...` ≈ service provider `register()`; middleware pipeline ≈ `Kernel` / `bootstrap/app.php` middleware; scoped ≈ one instance per request in the container.
**Interview:** "What happens if a singleton gets a scoped service?" and "Why controllers and not minimal APIs?"

- [ ] **Step 1:** Check with Context7: the `webapi` template options in .NET 10, `AddOpenApi`/`MapOpenApi`, `Swashbuckle.AspNetCore.SwaggerUi`, xUnit v3 templates/packages, `Microsoft.AspNetCore.Mvc.Testing`, and whether `Program` must be made `public partial` for `WebApplicationFactory` in .NET 10.
- [ ] **Step 2:** Create the three projects and add them to the solution. The test projects reference the API project.
- [ ] **Step 3: Write the failing test** `HealthTests.Health_returns_ok`: `GET /api/health` → status `200`, and the body has `status == "ok"`.
- [ ] **Step 4:** Run `dotnet test`. Expected: FAIL (`404`).
- [ ] **Step 5:** Add `HealthController` with `[ApiController]`, `[Route("api/health")]`, `[HttpGet] Get() → Ok(new { status = "ok" })`.
- [ ] **Step 6:** In `Program.cs`: `AddControllers()` with `JsonStringEnumConverter`, `AddProblemDetails()`, `AddOpenApi()`. In the pipeline: `MapOpenApi()`, Swagger UI at `/swagger` pointing to `/openapi/v1.json`, turned on when config `Swagger:Enabled` is `true` (true in `appsettings.Development.json`).
- [ ] **Step 7:** Run `dotnet test`. Expected: PASS. Run `dotnet run --project src/DocVault.Api` and open `/swagger`. You see the health endpoint.
- [ ] **Step 8:** Commit: `feat: add API skeleton with health check and Swagger UI`.

---

### Task 2: Database, entities and seed users

**Branch:** `feature/database`

**Files:**
- Create: `Domain/*.cs`, `Data/AppDbContext.cs`, `Data/Configurations/*.cs`, `Data/Seeding/DemoSeeder.cs`, `Data/Migrations/` (generated)
- Create: `docker-compose.yml` (only the `db` service for now)
- Modify: `Program.cs`, `appsettings.json` (connection string **without** password), `DocVaultApiFactory.cs`
- Test: `tests/DocVault.IntegrationTests/SeedTests.cs`

**Interfaces:**
- Produces:
  - `enum DocumentType { Invoice, Contract, Report }`
  - `Company { Guid Id; string Name; }`
  - `User { Guid Id; string Email; string PasswordHash; Guid CompanyId; Company Company; }`
  - `Document { Guid Id; Guid CompanyId; string Title; DocumentType Type; List<string> Tags; int CurrentVersion; DateTimeOffset CreatedAt; DateTimeOffset UpdatedAt; List<DocumentVersion> Versions; }`
  - `DocumentVersion { Guid Id; Guid DocumentId; Guid CompanyId; int VersionNumber; string OriginalFileName; string StoredPath; string ContentType; long SizeBytes; DateTimeOffset UploadedAt; Guid UploadedByUserId; }`
  - `AppDbContext` with `DbSet`s `Companies`, `Users`, `Documents`, `DocumentVersions`.
  - `DemoSeeder.SeedUsersAsync(AppDbContext db, IPasswordHasher<User> hasher, CancellationToken ct)`.
  - Config key `Database:MigrateOnStartup` (bool). When true, `Program` runs migrations, then the seeder.
  - `DocVaultApiFactory` starts a `PostgreSqlContainer` once (xUnit collection fixture `"api"`) and sets `ConnectionStrings:Default` to it.

**Idea:** EF Core maps C# classes to tables. `DbContext` is one "unit of work": it tracks changes and saves them with `SaveChangesAsync`. Migrations are C# files that EF makes from your model. `IEntityTypeConfiguration<T>` keeps table rules in one class per entity.
**Laravel:** entity ≈ Eloquent model without the query methods; `DbContext` ≈ the DB connection plus all models; `dotnet ef migrations add` ≈ `php artisan make:migration`, but EF **writes** the migration from your classes; seeder ≈ `DatabaseSeeder`.
**Interview:** "Why is `DbContext` scoped, and not a singleton?" and "Code-first vs database-first?"

- [ ] **Step 1:** Check with Context7: `Npgsql.EntityFrameworkCore.PostgreSQL` for EF Core 10, `text[]` mapping for `List<string>`, `UseSeeding`/`UseAsyncSeeding` vs `HasData`, `dotnet-ef` tool install, `Testcontainers.PostgreSql` with xUnit v3 `IAsyncLifetime`.
- [ ] **Step 2: Write the failing test** `SeedTests.Seed_creates_two_companies_with_two_users_each`: through a scope from the factory, `Companies` has `Acme Corp` and `Globex Ltd`; each has 2 users with the emails from Global Constraints; no `PasswordHash` equals `Demo123!`.
- [ ] **Step 3:** Run it. Expected: FAIL (no `AppDbContext` / no tables).
- [ ] **Step 4:** Write the entities and configurations. Rules: `Email` unique, max 256; `Title` max 200; `Type` stored as a string; unique index on (`DocumentId`, `VersionNumber`); index on `Documents.CompanyId`.
- [ ] **Step 5:** Write `AppDbContext` (no tenant filter yet — Task 4) and `DemoSeeder.SeedUsersAsync`. Add the seed only when `Companies` is empty.
- [ ] **Step 6:** Register `AppDbContext` with Npgsql in `Program.cs`. Add `docker-compose.yml` with `postgres` and a demo password marked `# demo only`. Set the local connection password with User Secrets.
- [ ] **Step 7:** `dotnet ef migrations add InitialCreate -o Data/Migrations`. Read the migration file together.
- [ ] **Step 8:** Run `dotnet test`. Expected: PASS (both tests).
- [ ] **Step 9:** Commit: `feat: add EF Core model, first migration and demo users`.

---

### Task 3: Login with JWT

**Branch:** `feature/auth`

**Files:**
- Create: `Auth/JwtOptions.cs`, `Auth/TokenService.cs`, `Auth/AuthService.cs`, `Controllers/AuthController.cs`, `Contracts/Auth.cs`
- Modify: `Program.cs`, `appsettings.json` (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiresMinutes = 60`; **no** `Jwt:Key`), `DocVaultApiFactory.cs` (test key)
- Test: `tests/DocVault.UnitTests/TokenServiceTests.cs`, `tests/DocVault.IntegrationTests/AuthTests.cs`, `ApiTestHelpers.cs`

**Interfaces:**
- Consumes: `User`, `AppDbContext`, `IPasswordHasher<User>`.
- Produces:
  - `record LoginRequest([Required, EmailAddress] string Email, [Required] string Password)`
  - `record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt)`
  - `record MeResponse(Guid UserId, string Email, Guid CompanyId)`
  - `class JwtOptions { string Issuer; string Audience; string Key; int ExpiresMinutes; }` bound from section `Jwt`, checked at start (`ValidateOnStart`, key at least 32 chars).
  - `interface ITokenService { LoginResponse CreateToken(User user); }`
  - `interface IAuthService { Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct); }` — `null` means wrong email or password.
  - `POST /api/auth/login` (anonymous), `GET /api/auth/me` (needs token).
  - Claim name constant `AppClaims.CompanyId = "company_id"`.
  - `ApiTestHelpers.LoginAsAsync(this DocVaultApiFactory f, string email) → Task<HttpClient>` (client with the bearer header).
  - Authorization **fallback policy** = authenticated user. `Health` and `login` have `[AllowAnonymous]`.

**Idea:** the **options pattern**: a config section becomes a typed class (`IOptions<JwtOptions>`). The JWT bearer middleware checks the token on every request and fills `User` (a `ClaimsPrincipal`). The fallback policy makes **every** endpoint need login, unless it says `[AllowAnonymous]` — the same "safe by default" idea as the tenant filter. `TimeProvider` is injected, so tests can control the clock.
**Laravel:** `IOptions<T>` ≈ `config('jwt.key')`, but typed and checked at start; JWT bearer ≈ Sanctum/Passport guard; `[Authorize]` ≈ `auth` middleware; claims ≈ data inside the token.
**Interview:** "Why the same error for wrong email and wrong password?" and "Where is the signing key stored, and why not in `appsettings.json`?"

`GET /api/auth/me` is my call: it is a tiny endpoint, it proves the claims work, and it helps the recruiter. It is not a product feature.

- [ ] **Step 1:** Check with Context7: `Microsoft.AspNetCore.Authentication.JwtBearer` for .NET 10, `JsonWebTokenHandler` vs `JwtSecurityTokenHandler`, `AddOptions<T>().BindConfiguration().ValidateDataAnnotations().ValidateOnStart()`, Swagger UI bearer "Authorize" button with the built-in OpenAPI (document transformer).
- [ ] **Step 2: Write failing unit tests** in `TokenServiceTests`:
  - `CreateToken_contains_user_email_and_company_claims`: read the token back; `sub`, `email`, `company_id` match the user.
  - `CreateToken_expires_after_configured_minutes`: with a fake `TimeProvider` at `2026-01-01T10:00Z` and 60 minutes, `ExpiresAt == 2026-01-01T11:00Z`.
- [ ] **Step 3: Write failing integration tests** in `AuthTests`:
  - `Login_with_correct_password_returns_token` → `200`, `AccessToken` not empty.
  - `Login_with_wrong_password_returns_401` and `Login_with_unknown_email_returns_401` → both `401` with the same `ProblemDetails.Title`.
  - `Login_with_invalid_email_format_returns_400` → `400`, the errors name `Email`.
  - `Me_returns_company_of_logged_in_user` → Alice's `CompanyId` is Acme's id.
  - `Me_without_token_returns_401`, `Me_with_tampered_token_returns_401` (change one char of the signature), `Me_with_expired_token_returns_401` (make a token with a past time through `TokenService` and a fake `TimeProvider`).
- [ ] **Step 4:** Run `dotnet test`. Expected: FAIL.
- [ ] **Step 5:** Implement `JwtOptions`, `TokenService`, `AuthService` (use `PasswordHasher<User>.VerifyHashedPassword`), `AuthController`, and the auth setup in `Program.cs` (`ClockSkew` = 0, so the expired-token test is exact).
- [ ] **Step 6:** Run `dotnet test`. Expected: PASS. Try login in Swagger and use the Authorize button.
- [ ] **Step 7:** Commit: `feat: add JWT login and me endpoint`.

---

### Task 4: Tenant separation in the DbContext

**Branch:** `feature/tenant-isolation`

**Files:**
- Create: `Tenancy/ICurrentTenant.cs`, `Tenancy/HttpCurrentTenant.cs`
- Modify: `Data/AppDbContext.cs`, `Program.cs`
- Test: `tests/DocVault.IntegrationTests/TenantFilterTests.cs`

**Interfaces:**
- Produces:
  - `interface ICurrentTenant { Guid? CompanyId { get; } Guid? UserId { get; } }` — `null` when no one is logged in.
  - Extension `Guid RequireCompanyId(this ICurrentTenant t)` — throws `InvalidOperationException` when `null` (a bug, not a user error).
  - `HttpCurrentTenant` reads the claims through `IHttpContextAccessor`. Registered **scoped**.
  - `AppDbContext(DbContextOptions<AppDbContext>, ICurrentTenant)`, filter name constant `AppDbContext.TenantFilter = "TenantFilter"`, on `Document` and `DocumentVersion`: `e.CompanyId == CurrentCompanyId` where `CurrentCompanyId` is a property of the context.

**Idea:** a global query filter is added by EF to every query of that entity. It must use a **property of the `DbContext`**, so EF reads the value fresh for each context (each request). With no tenant (`null`), the filter matches no rows: safe by default. The filter works on reads, not on inserts — so services set `CompanyId` themselves.
**Laravel:** ≈ a global scope `addGlobalScope('company', fn($q) => $q->where('company_id', auth()->user()->company_id))`.
**Interview:** "What can break a global query filter?" (`IgnoreQueryFilters`, raw SQL, a filter that captures a fixed value instead of a context property).

- [ ] **Step 1:** Check with Context7: EF Core 10 named query filters, filters that use a `DbContext` property, `IHttpContextAccessor` registration.
- [ ] **Step 2: Write failing tests** in `TenantFilterTests` (real Postgres; each test makes its own `AppDbContext` with a fake `ICurrentTenant`, and inserts documents with `CompanyId` set directly):
  - `Company_A_does_not_see_company_B_documents`: insert one doc for A and one for B; as A, `Documents.ToListAsync()` returns only A's.
  - `Company_A_does_not_see_company_B_versions`: same for `DocumentVersions`.
  - `No_tenant_sees_no_documents`: tenant `null` → 0 rows.
  - `Find_by_id_of_other_company_returns_null`: as A, `FirstOrDefaultAsync(d => d.Id == bDocId)` → `null`.
- [ ] **Step 3:** Run. Expected: FAIL (A sees both).
- [ ] **Step 4:** Implement `ICurrentTenant`, `HttpCurrentTenant`, the filter, and DI registration.
- [ ] **Step 5:** Run `dotnet test`. Expected: PASS (all tests, also earlier ones).
- [ ] **Step 6:** Add a test `Src_does_not_call_IgnoreQueryFilters_outside_seeding`: it reads all `.cs` files under `src/DocVault.Api` (path from the test's base directory) and fails if `IgnoreQueryFilters` appears outside `Data/Seeding/`. Run: PASS.
- [ ] **Step 7:** Commit: `feat: add tenant query filter with isolation tests`.

---

### Task 5: Upload and get a document

**Branch:** `feature/upload`

**Files:**
- Create: `Documents/FileRules.cs`, `Documents/MetadataRules.cs`, `Documents/DocumentService.cs`, `Storage/IFileStorage.cs`, `Storage/LocalDiskFileStorage.cs`, `Storage/StorageOptions.cs`, `Errors/AppExceptions.cs`, `Errors/AppExceptionHandler.cs`, `Contracts/Documents.cs`, `Controllers/DocumentsController.cs`
- Modify: `Program.cs`, `appsettings.json` (`Storage:RootPath`), `DocVaultApiFactory.cs` (temp folder per test run)
- Test: `tests/DocVault.UnitTests/FileRulesTests.cs`, `MetadataRulesTests.cs`; `tests/DocVault.IntegrationTests/UploadTests.cs`

**Interfaces:**
- Consumes: `AppDbContext`, `ICurrentTenant.RequireCompanyId()`, `ICurrentTenant.UserId`, `TimeProvider`.
- Produces:
  - `static class FileRules { const long MaxSizeBytes = 10 * 1024 * 1024; static string? Validate(string fileName, long sizeBytes); static string ContentTypeFor(string extension); }` — `Validate` returns an error message, or `null` when OK.
  - `static class MetadataRules { static string? Validate(string title, IReadOnlyList<string>? tags); static List<string> NormalizeTags(IEnumerable<string>? tags); }` — normalize = trim, lower case, drop empty, distinct.
  - `interface IFileStorage { Task<string> SaveAsync(Guid companyId, Guid documentId, int version, string extension, Stream content, CancellationToken ct); Task<Stream> OpenReadAsync(string storedPath, CancellationToken ct); Task DeleteAsync(string storedPath, CancellationToken ct); }` — returns a path **relative** to `Storage:RootPath`: `{companyId}/{documentId}/v{n}-{guid}{ext}`.
  - Exceptions: `NotFoundException(string message)` → 404, `ValidationFailedException(string field, string message)` → 400 (`ValidationProblemDetails`), `ConflictException(string message)` → 409.
  - `AppExceptionHandler : IExceptionHandler` maps them to `ProblemDetails`. Other exceptions → 500 with no details.
  - `record UploadDocumentRequest([Required] IFormFile File, [Required, MaxLength(200)] string Title, [Required] DocumentType Type, List<string>? Tags)` (from form)
  - `record DocumentResponse(Guid Id, string Title, DocumentType Type, IReadOnlyList<string> Tags, int CurrentVersion, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)`
  - `interface IDocumentService { Task<DocumentResponse> UploadAsync(UploadDocumentRequest r, CancellationToken ct); Task<DocumentResponse> GetAsync(Guid id, CancellationToken ct); }` (Task 6 adds more methods).
  - `POST /api/documents` → `201 Created` with `Location: /api/documents/{id}`. `GET /api/documents/{id}` → `200` or `404`.
  - `ApiTestHelpers.UploadAsync(HttpClient c, string fileName, string content, string title = "Test", DocumentType type = DocumentType.Report, params string[] tags) → Task<HttpResponseMessage>`.

**Idea:** `IFormFile` is the uploaded file. Interfaces + DI let the service use `IFileStorage` without knowing it is the local disk. `async`/`await` frees the thread while waiting for disk or database. `IExceptionHandler` is one central place that turns errors into HTTP answers, so controllers have no `try/catch`. The content type comes from the extension list, not from the client.
**Laravel:** `IFormFile` ≈ `UploadedFile`; `IFileStorage` ≈ the `Storage` facade with a disk; `IExceptionHandler` ≈ `App\Exceptions\Handler::render()`; data annotations ≈ `FormRequest` rules.
**Interview:** "Why do you never use the user's file name on disk?" and "What happens if the file is saved but the database save fails?" (answer: we delete the file in a `catch`, then throw again).

- [ ] **Step 1:** Check with Context7: `IExceptionHandler` + `AddExceptionHandler`, `[FromForm]` with `IFormFile` and a list in a record, `RequestSizeLimit`, Swagger UI file upload form with the built-in OpenAPI, `FileExtensionContentTypeProvider`.
- [ ] **Step 2: Write failing unit tests:**
  - `FileRulesTests`: `Accepts_allowed_extensions` (theory: `a.pdf`, `a.docx`, `a.txt`, `a.png`, `a.jpg`, `a.jpeg`, `REPORT.PDF` → `null`); `Rejects_other_extensions` (`a.exe`, `a.pdf.exe` → message names the allowed list); `Rejects_missing_extension` (`README` → message); `Rejects_empty_file` (size 0); `Rejects_file_over_10_MB` (`MaxSizeBytes + 1` → message has "10 MB"); `Accepts_file_of_exactly_10_MB`.
  - `MetadataRulesTests`: `Rejects_empty_title`, `Rejects_title_over_200_chars`, `Rejects_more_than_10_tags`, `Rejects_tag_over_50_chars`, `NormalizeTags_trims_lowercases_and_removes_duplicates` (`["Tax", "tax ", "TAX", " "]` → `["tax"]`).
- [ ] **Step 3:** Run. Expected: FAIL (types do not exist).
- [ ] **Step 4:** Implement `FileRules` and `MetadataRules`. Run unit tests: PASS. Commit: `feat: add file and metadata rules`.
- [ ] **Step 5: Write failing integration tests** in `UploadTests`:
  - `Upload_returns_201_with_version_1` → `201`, `CurrentVersion == 1`, tags normalized, `Location` header set.
  - `Upload_then_get_returns_same_document` (as Alice).
  - `Upload_with_bad_extension_returns_400_with_message`, `Upload_without_title_returns_400`, `Upload_with_unknown_type_returns_400`.
  - `Upload_does_not_use_original_file_name_on_disk`: upload `../../evil.txt`; the DB `StoredPath` has no `..` and no `evil`, and the file exists under `Storage:RootPath`. `OriginalFileName` keeps the name only as data.
  - `Get_document_of_other_company_returns_404` (Carol uploads, Alice gets).
  - `Get_unknown_id_returns_404`, `Upload_without_token_returns_401`.
- [ ] **Step 6:** Run. Expected: FAIL.
- [ ] **Step 7:** Implement storage, exceptions, handler, `DocumentService.UploadAsync/GetAsync`, controller. Upload order: check rules → new `Document` (id now, `CompanyId` from tenant) → `SaveAsync` file → add `Document` + `DocumentVersion` → `SaveChangesAsync`; on error, `DeleteAsync` the file and throw again. `[RequestSizeLimit]` = 11 MB, so files from 10 MB to 11 MB get our clear `400`.
- [ ] **Step 8:** Run `dotnet test`. Expected: PASS (all).
- [ ] **Step 9:** Commit: `feat: add document upload and get by id`.

---

### Task 6: Search and change metadata

**Branch:** `feature/search-metadata`

**Files:**
- Modify: `Documents/DocumentService.cs`, `Controllers/DocumentsController.cs`, `Contracts/Documents.cs`
- Test: `tests/DocVault.IntegrationTests/SearchAndMetadataTests.cs`

**Interfaces:**
- Consumes: `IDocumentService`, `MetadataRules`, `DocumentResponse`.
- Produces:
  - `record DocumentSearchQuery(DocumentType? Type, string? Tag, string? Title, int Page = 1, int PageSize = 20)` — `Page >= 1`, `PageSize` 1–100 (`[Range]`).
  - `record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)`
  - `record UpdateMetadataRequest([Required, MaxLength(200)] string Title, [Required] DocumentType Type, List<string>? Tags)` — PUT replaces all three.
  - `IDocumentService.SearchAsync(DocumentSearchQuery q, CancellationToken ct) → Task<PagedResponse<DocumentResponse>>`
  - `IDocumentService.UpdateMetadataAsync(Guid id, UpdateMetadataRequest r, CancellationToken ct) → Task<DocumentResponse>`
  - `GET /api/documents` (`[FromQuery]`), `PUT /api/documents/{id}/metadata`.

**Idea:** LINQ builds the query step by step; EF turns it into SQL only when you call `ToListAsync`. Filters are added only when the value is given. Order by `UpdatedAt` descending, then `Id`, so paging is stable.
**Laravel:** ≈ `Document::query()->when($type, fn($q) => $q->where(...))->paginate()`.
**Interview:** "How does `IQueryable` differ from `IEnumerable`?" and "Why must paging have a fixed order?"

- [ ] **Step 1:** Check with Context7: Npgsql `EF.Functions.ILike` with an escape character, `List<string>.Contains` translation for `text[]`.
- [ ] **Step 2: Write failing tests** (every test uses a unique tag like `t-{Guid}` so seed data and other tests do not change the counts):
  - `Search_by_type_returns_only_that_type`, `Search_by_tag_ignores_case` (upload with `Tax`, search `TAX`), `Search_by_title_ignores_case_and_matches_part`, `Search_filters_combine_with_and`.
  - `Search_title_with_percent_is_literal`: titles `100% done` and `1000 done`; search `100%` → only the first.
  - `Search_pages_results`: 3 docs, `PageSize=2` → page 1 has 2 items, `TotalCount == 3`; page 2 has 1.
  - `Search_with_page_size_over_100_returns_400`.
  - `Search_never_returns_other_company_documents`: Carol uploads with tag X; Alice searches tag X → 0 items.
  - `Update_metadata_changes_title_type_and_tags` and updates `UpdatedAt`.
  - `Update_metadata_of_other_company_returns_404_and_changes_nothing` (Carol checks her doc after).
  - `Update_metadata_with_11_tags_returns_400`.
- [ ] **Step 3:** Run. Expected: FAIL.
- [ ] **Step 4:** Implement `SearchAsync` (escape `\`, `%`, `_` in title before `ILike`) and `UpdateMetadataAsync`, plus controller actions.
- [ ] **Step 5:** Run `dotnet test`. Expected: PASS.
- [ ] **Step 6:** Commit: `feat: add document search and metadata update`.

---

### Task 7: Versions, downloads and sample documents

**Branch:** `feature/versions-download`

**Files:**
- Create: `Documents/DocumentVersionService.cs`, `Controllers/DocumentVersionsController.cs`
- Modify: `Contracts/Documents.cs`, `Data/Seeding/DemoSeeder.cs`, `Program.cs`
- Test: `tests/DocVault.IntegrationTests/VersionsAndDownloadTests.cs`, `SeedTests.cs`

**Interfaces:**
- Consumes: `IFileStorage`, `FileRules`, `NotFoundException`, `ConflictException`, `ICurrentTenant`, `TimeProvider`.
- Produces:
  - `record VersionResponse(int VersionNumber, string OriginalFileName, string ContentType, long SizeBytes, DateTimeOffset UploadedAt)`
  - `record FileDownload(Stream Content, string ContentType, string FileName)`
  - `interface IDocumentVersionService { Task<DocumentResponse> AddVersionAsync(Guid documentId, IFormFile file, CancellationToken ct); Task<IReadOnlyList<VersionResponse>> ListAsync(Guid documentId, CancellationToken ct); Task<FileDownload> OpenAsync(Guid documentId, int? versionNumber, CancellationToken ct); }` — `null` version = latest.
  - Routes: `POST /api/documents/{id}/versions` → `201`; `GET /api/documents/{id}/versions` → `200`; `GET /api/documents/{id}/download`; `GET /api/documents/{id}/versions/{n:int}/download`.
  - `DemoSeeder.SeedSampleDocumentsAsync(AppDbContext db, IFileStorage storage, TimeProvider time, CancellationToken ct)` — only when no document exists (here, and only here, `IgnoreQueryFilters([AppDbContext.TenantFilter])` is allowed). Per company 2 `.txt` docs; Acme's "Q4 Report" has 2 versions.

**Idea:** a controller returns a file with `File(stream, contentType, fileName)`; ASP.NET Core streams it and closes the stream. A new version changes two rows (new `DocumentVersion` + `Document.CurrentVersion`), saved in one `SaveChangesAsync`, which EF runs in one transaction. The unique index (`DocumentId`, `VersionNumber`) stops two uploads at the same moment from both becoming version 3 — we catch `DbUpdateException` and throw `ConflictException` (409).
**Laravel:** `File(...)` ≈ `Storage::download()`; one `SaveChangesAsync` ≈ `DB::transaction()`.
**Interview:** "How do you stop two users from creating the same version number?" and "Why is the download a stream and not a byte array?"

- [ ] **Step 1:** Check with Context7: `ControllerBase.File` with a stream and download name, `IgnoreQueryFilters` with a filter name list, catching a unique violation from Npgsql (`PostgresException.SqlState == "23505"`).
- [ ] **Step 2: Write failing tests:**
  - `Download_returns_latest_file_with_original_name`: body equals the uploaded text; `Content-Disposition` has the original name; `Content-Type` is `text/plain`.
  - `Add_version_keeps_old_version`: upload "v1", add "v2" → `CurrentVersion == 2`; download → "v2"; download version 1 → "v1".
  - `List_versions_returns_all_in_order` → `[1, 2]`.
  - `Add_version_with_bad_extension_returns_400`.
  - `Download_unknown_version_returns_404` (theory: `0`, `-1`, `99`).
  - Tenant (Carol owns the doc, Alice calls): `Download_other_company_returns_404`, `Download_version_other_company_returns_404`, `List_versions_other_company_returns_404`, `Add_version_other_company_returns_404_and_adds_nothing` (Carol still sees 1 version).
  - `SeedTests.Seed_adds_two_sample_documents_per_company`: Alice searches → sees exactly Acme's 2 sample titles (search by their seed tag `sample`), and Acme's "Q4 Report" has 2 versions. `SeedTests.Seed_runs_twice_without_copies`: run the seeder again → still 2 per company.
- [ ] **Step 3:** Run. Expected: FAIL.
- [ ] **Step 4:** Implement `DocumentVersionService`, the controller, and the sample seed (called after `SeedUsersAsync` at start).
- [ ] **Step 5:** Run `dotnet test`. Expected: PASS (all).
- [ ] **Step 6:** Commit: `feat: add version history, downloads and sample documents`.

---

### Task 8: Docker and GitHub Actions

**Branch:** `feature/docker-ci`

**Files:**
- Create: `Dockerfile`, `.dockerignore`, `.github/workflows/ci.yml`
- Modify: `docker-compose.yml` (add `api`)

**Interfaces:**
- Produces: `docker compose up --build` starts `db` + `api`; Swagger at `http://localhost:8080/swagger`. Compose sets `ConnectionStrings__Default`, `Jwt__Key`, `Database__MigrateOnStartup=true`, `Swagger__Enabled=true`, `Storage__RootPath=/data/files` — every secret line marked `# demo only`. Named volumes `pgdata` and `files`. `api` waits for `db` with a health check (`pg_isready`).

**Idea:** a multi-stage Dockerfile builds with the big SDK image and runs on the small ASP.NET runtime image. CI runs the same `dotnet test` as you do locally; GitHub's Linux runners have Docker, so Testcontainers works.
**Laravel:** ≈ a Sail/Compose setup plus a `phpunit` GitHub workflow.
**Interview:** "Why two stages?" and "Why run migrations at start only in the demo?"

- [ ] **Step 1:** Check with Context7: official .NET 10 SDK and ASP.NET runtime image tags, default container port in .NET 10 (8080), non-root user in the image, `actions/setup-dotnet` current major version.
- [ ] **Step 2:** Write `Dockerfile`, `.dockerignore`, and the `api` service.
- [ ] **Step 3:** Run `docker compose up --build`. Expected: open `/swagger`, log in as `alice@acme.test`, search → 2 sample documents, download one.
- [ ] **Step 4:** Run `docker compose down` then `up` again. Expected: still 2 sample documents (seed did not add copies; files are in the volume).
- [ ] **Step 5:** Write `ci.yml`: on `push` and `pull_request`: checkout → setup .NET (version from `global.json`) → `dotnet restore` → `dotnet build --no-restore` → `dotnet test --no-build`.
- [ ] **Step 6:** Commit: `ci: add Dockerfile, compose API service and GitHub Actions`. Push and check that the workflow is green.

---

### Task 9: README

**Branch:** `feature/readme`

**Files:**
- Modify: `README.md`

**Interfaces:**
- Consumes: everything above.

**Idea:** the README is what a recruiter reads in 2 minutes. It must answer: what is it, how do I run it, why is it built this way.
**Interview:** be ready to talk through every "Design choice" line from memory.

- [ ] **Step 1:** Write the sections in this order:
  1. What it does (3 sentences) + CI badge.
  2. Run it: `docker compose up --build`, then `http://localhost:8080/swagger`.
  3. Demo users table (4 users, password `Demo123!`) and "try this": log in as Alice, open a Globex document id → `404`.
  4. Diagram (Mermaid): `Client → Controllers → Services → AppDbContext (tenant filter) → PostgreSQL` and `Services → IFileStorage → disk volume`.
  5. Design choices and why: tenant query filter + `404` not `403`; fallback auth policy; Guid ids; file names never used on disk; unit tests for pure rules + integration tests on real Postgres; no repository layer; demo secrets in compose only.
  6. Endpoints table (from spec 5.4).
  7. Run the tests: `dotnet test` (needs Docker).
  8. What I would add next: PostgreSQL row-level security, cloud storage (S3/Azure Blob), roles, full-text search in files, virus scan, refresh tokens, migrations as a separate deploy step.
- [ ] **Step 2:** Read the README on GitHub (the Mermaid diagram must show as a picture).
- [ ] **Step 3:** Commit: `docs: add README for recruiters`.
