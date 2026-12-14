# DocVault API — project instructions

DocVault is a learning project: a document management API in ASP.NET Core and .NET 10.
The owner knows Laravel/PHP, FastAPI and PostgreSQL, and is new to C# and .NET.
The project is for a job application. The owner must be able to explain every line in an interview.

- Design: `docs/superpowers/specs/2026-12-12-docvault-design.md`
- Plan: `docs/superpowers/plans/2026-12-12-docvault-api.md`

Read the design before a new step. Do not change a decision in the design without asking the owner.

## Models

`.claude/settings.json` sets the model to `opusplan`:

- **Plan mode** (Shift+Tab until "plan mode") uses **Opus**. Use it to design a step, compare options and write plans.
- **Normal mode** uses **Sonnet**. Use it to write code, run tests and commit.

Start each new step in plan mode. Leave plan mode only after the owner approves the plan.

## Rules

The detailed rules are in `.claude/rules/`:

| File | Topic |
|---|---|
| `workflow.md` | How we work: teaching, steps, plan first, Context7 |
| `git.md` | Branches, commits, PRs |
| `csharp.md` | C# code style (all `.cs` files) |
| `api.md` | API design and tenant separation (`src/`) |
| `testing.md` | Unit and integration tests (`tests/`) |
| `security.md` | Secrets and file safety |
