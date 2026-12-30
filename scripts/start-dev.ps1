$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $root "logs"
New-Item -ItemType Directory -Force -Path $logs | Out-Null

function Start-LoggedProcess {
    param(
        [string]$Name,
        [string]$FilePath,
        [string]$Arguments,
        [string]$WorkingDirectory
    )

    $stdout = Join-Path $logs "$Name.out.log"
    $stderr = Join-Path $logs "$Name.err.log"
    $process = Start-Process -FilePath $FilePath -ArgumentList $Arguments -WorkingDirectory $WorkingDirectory -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru -WindowStyle Hidden
    $process.Id | Set-Content (Join-Path $logs "$Name.pid")
    Write-Host "Started $Name (PID $($process.Id))"
}

Start-LoggedProcess -Name "api" -FilePath "dotnet" -Arguments "run --project `"$root\src\MarketPulse.API\MarketPulse.API.csproj`" --launch-profile http" -WorkingDirectory $root
Start-LoggedProcess -Name "prediction-engine" -FilePath "$root\prediction-engine\.venv\Scripts\python.exe" -Arguments "-m uvicorn app.main:app --host 127.0.0.1 --port 8090" -WorkingDirectory "$root\prediction-engine"
Start-LoggedProcess -Name "frontend" -FilePath "npm.cmd" -Arguments "run dev -- --host 127.0.0.1 --port 5174" -WorkingDirectory "$root\frontend\marketpulse-dashboard"

Write-Host "Dashboard: http://localhost:5174"
Write-Host "API:       http://localhost:5080/swagger"
Write-Host "Engine:    http://localhost:8090/health"
