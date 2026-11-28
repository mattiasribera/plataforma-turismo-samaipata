param(
    [string]$ProjectPath = $PSScriptRoot
)

$ErrorActionPreference = "Stop"

$envFile = Join-Path $PSScriptRoot ".env.local"
$apiEnvFile = Join-Path $PSScriptRoot "Properties" ".env"

$localIp = $null

if (Test-Path $envFile) {
    $lines = Get-Content $envFile
    foreach ($line in $lines) {
        if ($line -match '^LOCAL_IP=(.+)$') {
            $localIp = $Matches[1].Trim()
            break
        }
    }
}

if (-not $localIp) {
    Write-Host "[start-api] Advertencia: No se encontró LOCAL_IP. Ejecuta 'node scripts/set-local-ip.js' primero." -ForegroundColor Yellow
    Write-Host "[start-api] Iniciando API sin CORS para móviles..." -ForegroundColor Yellow
}

if ($localIp) {
    $envContent = "LOCAL_IP=$localIp`nASPNETCORE_ENVIRONMENT=Development"
    Set-Content -Path $apiEnvFile -Value $envContent -Encoding UTF8
    Write-Host "[start-api] LOCAL_IP=$localIp configurado para CORS móvil" -ForegroundColor Green
}

$envVars = @{}
if ($localIp) {
    $envVars["LOCAL_IP"] = $localIp
}
$envVars["ASPNETCORE_ENVIRONMENT"] = "Development"

$process = Start-Process -FilePath "dotnet" -ArgumentList "run", "--project", $ProjectPath -PassThru -NoNewWindow -EnvironmentVariables $envVars

Write-Host "[start-api] API iniciando en http://0.0.0.0:50629 ..." -ForegroundColor Cyan

$process.WaitForExit()
