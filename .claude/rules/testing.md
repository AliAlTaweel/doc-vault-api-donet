---
paths:
  - "tests/**"
---

# Tests

- Framework: xUnit v3.
- Write the test first when it helps the owner learn (red → green → refactor).

## Unit tests (`tests/DocVault.UnitTests`)

- Only pure logic with no database: file checks, next version number, metadata rules, JWT creation.
- Use a fake `IFileStorage`.

## Integration tests (`tests/DocVault.IntegrationTests`)

- `WebApplicationFactory` + Testcontainers with a **real PostgreSQL**.
- Never use the EF Core in-memory database. It does not support `text[]` and does not test query filters well.

## Tenant tests (must have)

Every feature that touches documents adds a tenant test. A user of company A, with a document of company B:

- Search does not return B's document.
- Get, download, update metadata, new version, list versions, download version → `404`.
- After a blocked write, B's data is unchanged.
- A call without a token → `401`.
