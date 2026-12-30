# Shared configuration

`marketpulse.shared.json` is loaded by the API at startup (optional, reload on change). Override secrets via:

- `src/MarketPulse.API/appsettings.Development.json`
- `dotnet user-secrets`
- Environment variables prefixed with `MARKETPULSE_` or standard ASP.NET Core names

Do not commit production secrets to this folder.