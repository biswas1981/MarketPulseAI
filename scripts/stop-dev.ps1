$ErrorActionPreference = "SilentlyContinue"
$root = Split-Path -Parent $PSScriptRoot
$logs = Join-Path $root "logs"

foreach ($name in @("api", "prediction-engine", "frontend")) {
    $pidFile = Join-Path $logs "$name.pid"
    if (Test-Path $pidFile) {
        $processId = Get-Content $pidFile
        if ($processId) {
            Stop-Process -Id $processId -Force
            Write-Host "Stopped $name (PID $processId)"
        }
        Remove-Item $pidFile -Force
    }
}
