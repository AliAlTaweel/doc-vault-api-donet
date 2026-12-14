---
paths:
  - "src/**"
---

# API design

## Structure

- One project, `src/DocVault.Api`, with folders: `Controllers`, `Services`, `Data`, `Domain`, `Contracts`, `Storage`, `Tenancy`.
- Controllers are thin: read the request, call a service, return the result. No logic in controllers.
- Services use `AppDbContext` directly. No repository layer.
- Request and response classes live in `Contracts/`. Never return entities from controllers.

## Tenant separation (most important)

- `AppDbContext` has a query filter on `Document` and `DocumentVersion`: `CompanyId == current company`.
- Never call `IgnoreQueryFilters()` in `src/`, except in `Data/Seeding/`.
- The client never sends `CompanyId`. The server takes it from `ICurrentTenant` (the `company_id` claim in the JWT).
- A document of another company returns `404 Not Found`, never `403 Forbidden`.

## Errors and input

- All errors use `ProblemDetails`.
- Use data annotations (`[Required]`, `[MaxLength]`) on request classes. No FluentValidation.
- Wrong login → `401`. Not found or other company → `404`.
- File checks: not empty, max 10 MB, extensions `.pdf .docx .txt .png .jpg .jpeg`.
- Title: required, max 200 chars. Tags: max 10, each max 50 chars.

## Other

- Ids are `Guid`.
- Every endpoint except `POST /api/auth/login` needs `[Authorize]`.
