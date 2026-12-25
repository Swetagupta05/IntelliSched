# Contributing to IntelliSched

## Development Standards
- **C++20 (`engine/`)**: Follow `-Wall -Wextra -Wpedantic` (or `/W4` on MSVC). Zero compiler warnings. All algorithms and data structures must have unit tests in `engine/tests/`.
- **C# / .NET (`backend/`)**: Clean Architecture boundaries (`Domain` -> `Application` -> `Infrastructure` -> `Api`). Domain entities must not reference EF Core or ASP.NET Core.
- **SQL (`database/`)**: All schema changes must include constraints (PK, FK, CHECK, UNIQUE), indexes, and UTC timestamps.
- **Frontend (`frontend/`)**: Functional React components, Tailwind CSS utility classes, explicit loading/empty/error states, and Vitest component tests.
- **Security**: Never commit `.env`, `appsettings.Development.json`, secrets, or connection strings.

## Verification Checklist
1. Build and test C++ engine: `cmake -S engine -B engine/build && cmake --build engine/build && ctest --test-dir engine/build --output-on-failure`
2. Build and test .NET backend: `dotnet test backend/IntelliSched.sln`
3. Build and test React frontend: `cd frontend && npm ci && npm run build && npm test`
