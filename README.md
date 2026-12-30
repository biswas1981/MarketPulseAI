# MarketPulse AI

MarketPulse AI is an AI-assisted financial research and YouTube content automation platform. It collects authorized market data, produces evidence-based research, and prepares videos for human review. It does not trade, does not invent prices, and does not publish to YouTube without explicit approval.

This repository contains the **Prompt 2 foundation** plus the **Prompt 3 AI Command Center** (natural-language commands, execution plans, workflows, SQL persistence, and dashboard UI). modular .NET 10 backend, SQL Server + EF Core, structured logging, global exception handling, JWT role foundation, React dashboard navigation, Python prediction-engine scaffold, and Windows setup scripts.

## Repository layout

| Path | Purpose |
|------|---------|
| `src/MarketPulse.*` | .NET API and domain modules |
| `frontend/marketpulse-dashboard` | React + TypeScript dashboard |
| `prediction-engine` | Python FastAPI quantitative service |
| `database` | SQL scripts and migration docs |
| `storage` | Local media and report output (gitignored contents) |
| `config` | Shared non-secret configuration |
| `tests/unit`, `tests/integration`, `tests/end-to-end` | Automated tests |
| `scripts` | Setup and dev startup |

## Prerequisites (Windows 11)

1. [.NET SDK 10](https://dotnet.microsoft.com/download) — repo pins SDK via `global.json`
2. [SQL Server Developer Edition](https://www.microsoft.com/sql-server/sql-server-downloads) on `localhost` with Windows authentication
3. [Node.js 20+](https://nodejs.org/) and npm
4. [Python 3.12](https://www.python.org/downloads/)
5. `sqlcmd` (SQL Server tools) on PATH
6. FFmpeg on PATH before video features are enabled

## Quick start

```powershell
cd C:\Users\Ranjan\Documents\MarketPulseAI
.\scripts\setup.ps1
.\scripts\start-dev.ps1
```

| Service | URL |
|---------|-----|
| Dashboard | http://localhost:5174 |
| API Swagger | http://localhost:5080/swagger |
| API health | http://localhost:5080/api/health |
| Readiness | http://localhost:5080/health/ready |
| Hangfire | http://localhost:5080/hangfire |
| Prediction engine | http://localhost:8090/health |

## Acceptance checklist

- [ ] `dotnet build MarketPulse.slnx` succeeds
- [ ] `dotnet test MarketPulse.slnx` succeeds
- [ ] `GET /api/health` returns `{ "status": "ok" }`
- [ ] `GET /health/ready` reports SQL Server healthy
- [ ] Dashboard sidebar shows all 14 sections without console errors

## Documentation

- [docs/SETUP.md](docs/SETUP.md) — detailed Windows install and secrets
- [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) — module overview
- [docs/SAFETY.md](docs/SAFETY.md) — trading and publish guards

## Authentication foundation

Development JWT tokens (Administrator / Analyst / Viewer):

```http
POST http://localhost:5080/api/auth/dev-token
Content-Type: application/json

{ "username": "dev", "role": "Administrator" }
```

Protected settings endpoint: `GET /api/settings` (Administrator role).