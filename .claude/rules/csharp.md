---
paths:
  - "**/*.cs"
  - "**/*.csproj"
---

# C# code style

- Target `net10.0`. Keep `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>` on.
- File-scoped namespaces: `namespace DocVault.Api.Services;`
- One public type per file. The file name is the type name.
- Names: `PascalCase` for types, methods and properties. `camelCase` for locals and parameters.
  `_camelCase` for private fields. Interfaces start with `I`. Async methods end with `Async`.
- Use `var` when the type is clear from the right side.
- Protect object state: `{ get; private set; }`, private lists exposed as `IReadOnlyList<T>`.
- Use `record` for simple data (DTOs, summaries). Use `class` for entities with behavior.
- Bad input: throw `ArgumentException` with a clear message and `nameof(param)`.
- Async all the way: use `await`, never `.Result` or `.Wait()`. Pass `CancellationToken` in the API.
- Comments explain **why**, in simple English. Do not repeat what the code already says.
- No warnings in the build. Fix them, do not hide them.
