# End-to-End Verification (`END_TO_END_VERIFICATION.md`)

**Status**:
- **Frontend (`frontend/`)**: **Verified locally** (`npm test` 5/5 Vitest tests + `npm run build` Vite production bundle).
- **Full Stack (SQL Server + .NET 8 API + C++20 Engine)**: **Blocked locally** due to missing `.NET 8 SDK`, `CMake`/C++20 compiler, and `SQL Server`/`Docker` in the current Windows environment.

## Acceptance Workflow Checklist (For Target Environment)
1. Start SQL Server and apply `001_InitialSchema.sql`, `002_AnalyticsViewsAndProcs.sql`, `003_SeedData.sql`.
2. Build `engine/` via CMake and set `SchedulingEngine__ExecutablePath`.
3. Configure `ConnectionStrings__DefaultConnection` and `Jwt__Key` (32+ chars), then start `IntelliSched.Api`.
4. Verify `GET /health` returns `200 OK`.
5. Start `frontend/` (`npm run dev`), register/login, create resources and dependent jobs, generate & preview schedules across FCFS/SJF/Priority/Round Robin/EDF, publish a valid schedule, execute/fail/retry jobs, and inspect Analytics & Audit Trail.
