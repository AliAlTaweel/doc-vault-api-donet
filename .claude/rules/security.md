# Security

- No secrets in git. Not even empty or demo secrets in `appsettings.json`.
- Secrets (`Jwt__Key`, database password) come from environment variables.
- Local `dotnet run`: use .NET User Secrets.
- Docker Compose: demo values are allowed only in `docker-compose.yml`, clearly marked **demo only**.
- Passwords are hashed with `PasswordHasher<T>`. Never store or log a plain password.
- Never log tokens or passwords.
- File paths on disk: `{root}/{companyId}/{documentId}/v{n}-{guid}{ext}`.
  Never use the original file name in a path. Keep it only in the database.
