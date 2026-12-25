# Deployment Guide (`DEPLOYMENT_GUIDE.md`)

## Prerequisites
- CMake 3.20+ and a C++20 compiler (GCC 11+, Clang 14+, or MSVC 19.3+)
- .NET 8 SDK
- Microsoft SQL Server 2022 (or Docker)
- Node.js 20+ / npm 10+

## Option A: Docker Compose (Recommended)
1. Copy `.env.example` to `.env` and set a strong `SQLSERVER_SA_PASSWORD` and `Jwt__Key` (32+ chars).
2. Run:
   ```bash
   docker compose up --build
   ```
3. Apply `database/migrations/001_InitialSchema.sql`, `database/scripts/002_AnalyticsViewsAndProcs.sql`, and `database/scripts/003_SeedData.sql` against `localhost,1433`.

## Option B: Local Bare-Metal Run
1. Build C++20 engine:
   ```bash
   cmake -S engine -B engine/build -DCMAKE_BUILD_TYPE=Release
   cmake --build engine/build -j
   ```
2. Run SQL scripts in `database/` on your local SQL Server instance.
3. Configure `ConnectionStrings__DefaultConnection`, `Jwt__Key`, and `SchedulingEngine__ExecutablePath` via environment variables.
4. Start API: `dotnet run --project backend/src/IntelliSched.Api/IntelliSched.Api.csproj`
5. Start Frontend: `cd frontend && npm install && npm run dev`
