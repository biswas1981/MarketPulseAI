# Local setup

## 1. Confirm tools

```powershell
dotnet --version
node --version
python --version
sqlcmd -S localhost -E -Q "SELECT @@SERVERNAME;"
```

.NET SDK 10.x is required. `global.json` pins the repo to SDK 10.0.401.

## 2. Configure secrets

Do not put API keys in source control. Use user secrets or environment variables:

```powershell
cd src\MarketPulse.API
dotnet user-secrets init
dotnet user-secrets set "MarketPulse:Llm:ApiKey" "<your-key>"
dotnet user-secrets set "MarketPulse:MarketData:ApiKey" "<your-key>"
dotnet user-secrets set "MarketPulse:YouTube:ClientSecret" "<your-secret>"
```

Copy `.env.example` if you prefer environment variables for the Python engine or frontend.

## 3. Install and build

```powershell
.\scripts\setup.ps1
```

The setup script restores NuGet packages, builds the solution, applies EF Core migrations, installs frontend packages, and creates the Python virtual environment.

## 4. Run

```powershell
.\scripts\start-dev.ps1
```

## 5. Verify

1. Open http://localhost:5080/api/health and confirm `status` is `ok`.
2. Open http://localhost:5080/api/system/status and confirm SQL Server is Healthy.
3. Open http://localhost:5174 and confirm the dashboard shows live module cards.
4. Click **Refresh status** and confirm the audit list updates.
5. Submit a blocked agent instruction such as `execute trade` and confirm the guard denies it.
6. Run `dotnet test MarketPulse.slnx`.

## Connection string

Default:

```
Server=localhost;Database=MarketPulseAI;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true
```

Integration tests use `MarketPulseAI_Tests`.

You can also create databases with `database\scripts\create-databases.sql` or the `sqlcmd` line inside `scripts\setup.ps1`.

## Dashboard location

The React app is under `frontend\marketpulse-dashboard`. After dependency changes:

```powershell
cd frontend\marketpulse-dashboard
npm install
npm run dev
```
