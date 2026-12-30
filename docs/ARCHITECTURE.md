# Architecture

MarketPulse AI uses a modular backend, a React dashboard, and a separate Python prediction engine.

## Runtime pieces

| Piece | Role | Local URL |
| --- | --- | --- |
| MarketPulse.API | HTTP API, SignalR hub, Hangfire server | http://localhost:5080 |
| React dashboard | Operator console | http://localhost:5174 |
| Prediction engine | Python health and later model inference | http://localhost:8090 |
| SQL Server | Application data, audit log, Hangfire storage | localhost / MarketPulseAI |

## Backend modules

| Project | Responsibility |
| --- | --- |
| MarketPulse.API | Composition root, controllers, SignalR, Hangfire dashboard |
| MarketPulse.Core | Shared contracts, options, safety policy, provenance models |
| MarketPulse.Infrastructure | EF Core, SQL Server, audit logging, Hangfire storage, LLM contract, prediction-engine probe |
| MarketPulse.MarketData | Authorized quote/history providers. Unconfigured provider refuses to invent prices |
| MarketPulse.Analytics | Trend, forecast, and evaluation services |
| MarketPulse.Agents | Research agents with a safety guard |
| MarketPulse.Reporting | Daily reports and PowerPoint generation |
| MarketPulse.VideoStudio | FFmpeg probe and later video assembly |
| MarketPulse.YouTube | OAuth, publishing guard, analytics |

## Data rules

- Every market observation must carry source, freshness, and timestamps.
- Real-time, delayed, and historical data stay labeled.
- Production workflows do not use mock prices, news, or statistics.
- Demo/mock mode, if added later, must be explicit and isolated.

## AI rules

- `ILlmClient` is provider-independent.
- Prompt 1 registers an unconfigured client only.
- Later adapters can target Gemini, Groq, OpenAI, Claude, or OpenRouter without changing callers.
- LLM output cannot execute shell commands.

## Control flow for the foundation

1. The dashboard calls `/api/system/status`.
2. The API runs every registered `IModuleHealthCheck`.
3. Results are returned with safety policy and the forecast disclaimer.
4. `POST /api/system/refresh` re-runs checks, writes an audit row, and broadcasts over SignalR.
5. Hangfire broadcasts status every minute.
