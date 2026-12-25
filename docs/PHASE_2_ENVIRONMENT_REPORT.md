# Phase 2 Environment Report

**Inspection Date**: 2026-12-25  
**Host OS**: Windows 11 (Build 26100), Windows PowerShell 5.1  
**Workspace**: `C:\Users\Admin\Documents\IntelliSched — Intelligent Job Scheduling & Resource Allocation System`

## Toolchain Verification

| Tool | Command | Result |
|---|---|---|
| Git | `git --version` | `git version 2.51.0.windows.1` |
| Node.js | `node --version` | `v24.13.0` (`C:\Program Files\nodejs\node.exe`) |
| npm | `npm --version` | `11.6.2` (`C:\Program Files\nodejs\npm.cmd`) |
| .NET SDK | `where.exe dotnet` | **Not installed / Not on PATH** |
| CMake | `where.exe cmake` | **Not installed / Not on PATH** |
| C++ Compiler (`g++`, `clang++`, `cl`) | `where.exe g++ clang++ cl` | **Not installed / Not on PATH** |
| SQL Server (`sqlcmd`) | `where.exe sqlcmd` | **Not installed / Not on PATH** |
| Docker | `where.exe docker` | **Not installed / Not on PATH** |
| GitHub CLI (`gh`) | `where.exe gh` | **Not installed / Not on PATH** |

## Constraints & Mitigation
- Local execution of `cmake`, `ctest`, `dotnet`, and `sqlcmd` is blocked by missing system SDKs/services in this environment.
- `Node.js` and `npm` are available, enabling full local execution of Vitest and Vite builds.
- CI/CD workflows (`.github/workflows/ci.yml`) are configured for Ubuntu runners with GCC/CMake, .NET 8 SDK, SQL Server service container, and Node.js 24.
