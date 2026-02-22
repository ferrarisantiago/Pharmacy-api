# AGENTS.md

## Project Rules

- Use feature branches and make small, focused commits.
- Keep architecture simple first: Controllers + Services + Data + Dtos.
- Use SQLite with EF Core migrations.
- Provide REST endpoints for:
  - Searching medications by code or name.
  - Getting medication details.
  - Creating orders.
  - Marking orders as delivered and decreasing stock.
- Always update `README.md` with new setup steps and example requests.
- After every change, run `dotnet build` and fix errors before proceeding.

## Definition of Done

A task is done when all of the following are true:

- Code is implemented using the simple architecture (Controllers, Services, Data, Dtos).
- Database changes use SQLite and are captured in EF Core migrations.
- Required REST endpoints are implemented and behave correctly.
- `README.md` is updated with any new setup steps and example API requests.
- `dotnet build` completes successfully with no errors.
- Changes are committed in small, focused commits on a feature branch.
