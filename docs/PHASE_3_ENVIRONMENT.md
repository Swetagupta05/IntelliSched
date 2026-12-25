# Phase 3 Environment Report (`PHASE_3_ENVIRONMENT.md`)

**Host**: Windows 11 (Build 26100), PowerShell 5.1

| Tool / Runtime | Status | Version / Path |
|---|---|---|
| Git | **Available** | `git version 2.51.0.windows.1` |
| Node.js | **Available** | `v24.13.0` (`C:\Program Files\nodejs\node.exe`) |
| npm | **Available** | `11.6.2` (`C:\Program Files\nodejs\npm.cmd`) |
| CMake | **Not Installed** | Not found via `where.exe cmake` |
| C++ Compiler (`g++`, `clang++`, `cl`) | **Not Installed** | Not found via `where.exe` |
| .NET 8 SDK (`dotnet`) | **Not Installed** | Not found via `where.exe dotnet` |
| SQL Server (`sqlcmd`) | **Not Installed** | Not found via `where.exe sqlcmd` |
| Docker | **Not Installed** | Not found via `where.exe docker` |
| WSL Distro | **Not Installed** | `wsl -l -v` reports WSL is not installed |

## Selected Build Strategy
- **Local Verification**: Frontend (`npm test`, `npm run build`) executes natively on Node.js v24.13.0.
- **Target Full-Stack CI Environment**: GitHub Actions `ubuntu-latest` (GCC/CMake, .NET 8 SDK, SQL Server 2022 service container, Node.js 24) defined in `.github/workflows/ci.yml`. Pushing to GitHub requires configuring a remote repository and credentials.
