# How we work

## This is a learning project

- The owner must understand every line. Never add code the owner cannot explain.
- For each step: explain the .NET idea first, compare it to Laravel when it helps, then show the code.
- Add a short "what the interviewer may ask" note for important ideas.
- Keep it simple. No extra layers, patterns or libraries that the design does not ask for.
- Write all explanations, docs, commit messages and PR text in simple English.

## C# exercises (`csharp-exercises/`)

- Claude explains the idea and gives the task. **The owner writes the code alone.**
- Do not write the exercise solution unless the owner asks for it.
- After the owner is done: review the code and explain what to improve and why.

## Plan first, then build

1. Start each step from the plan (`docs/superpowers/plans/`). Use plan mode (Opus).
2. Show the plan for the step and wait for the owner's approval.
3. Build in normal mode (Sonnet), in small tasks.
4. Run the build and the tests before saying a task is done. Show the real output.

## Check docs before using a library

- Before using any library, package, or .NET API, check the current docs with Context7.
- Check exact package versions with Context7 at the step where the package is added.
- Do not trust memory for versions or API details.

## Out of scope

Do not build what the design lists as non-goals: register endpoint, roles, delete, restore old version,
cloud storage, full-text search, frontend, refresh tokens. Ask the owner first.
