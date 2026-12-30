$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root

Write-Host "Using .NET SDK $(dotnet --version)"
if (-not (dotnet --version).StartsWith("10.")) {
    throw "MarketPulse AI requires .NET SDK 10. Current SDK is $(dotnet --version)."
}

Write-Host "Ensuring SQL Server databases exist..."
sqlcmd -S localhost -E -Q "IF DB_ID('MarketPulseAI') IS NULL CREATE DATABASE MarketPulseAI; IF DB_ID('MarketPulseAI_Tests') IS NULL CREATE DATABASE MarketPulseAI_Tests;"

Write-Host "Restoring and building .NET solution..."
dotnet restore MarketPulse.slnx
dotnet build MarketPulse.slnx --nologo

Write-Host "Applying EF Core migrations..."
dotnet ef database update --project src\MarketPulse.Infrastructure --startup-project src\MarketPulse.API

Write-Host "Installing frontend packages..."
Set-Location "$root\frontend\marketpulse-dashboard"
npm install

Write-Host "Creating Python virtual environment..."
Set-Location "$root\prediction-engine"
if (-not (Test-Path ".venv")) {
    python -m venv .venv
}
& ".\.venv\Scripts\python.exe" -m pip install --upgrade pip
& ".\.venv\Scripts\python.exe" -m pip install -r requirements.txt

Write-Host "Setup complete."
