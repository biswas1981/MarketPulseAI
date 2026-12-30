# Database migrations

Entity Framework Core migrations for the application schema live in:

`src/MarketPulse.Infrastructure/Data/Migrations/`

Apply migrations:

```powershell
dotnet ef database update --project src\MarketPulse.Infrastructure --startup-project src\MarketPulse.API
```

Hangfire creates its own schema automatically on first API startup.