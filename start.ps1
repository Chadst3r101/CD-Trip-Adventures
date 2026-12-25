<#
  Builds the React app into the API's wwwroot and serves everything from one
  .NET process on port 5080, bound to 0.0.0.0 so your phone can reach it.

  Usage:  .\start.ps1          # build + run
          .\start.ps1 -NoBuild # skip the frontend build
#>
param([switch]$NoBuild)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$port = 5080

# npm/node land in the machine PATH after install but not in an already-open shell.
$env:Path = [Environment]::GetEnvironmentVariable('Path', 'Machine') + ';' +
            [Environment]::GetEnvironmentVariable('Path', 'User')

if (-not $NoBuild) {
    Write-Host 'Building the React frontend...' -ForegroundColor Cyan
    Push-Location "$root\frontend"
    if (-not (Test-Path node_modules)) { npm install --no-fund --no-audit }
    npm run build
    Pop-Location
}

$lan = Get-NetIPAddress -AddressFamily IPv4 |
    Where-Object { $_.IPAddress -notlike '127.*' -and $_.IPAddress -notlike '169.254.*' } |
    Select-Object -First 1 -ExpandProperty IPAddress

Write-Host ''
Write-Host '  Davand & Chad Travels' -ForegroundColor White
Write-Host "  This computer :  http://localhost:$port" -ForegroundColor Green
if ($lan) { Write-Host "  Phone (Wi-Fi) :  http://${lan}:$port" -ForegroundColor Green }
Write-Host ''
Write-Host '  If the phone cannot connect, run this ONCE in an admin PowerShell:' -ForegroundColor DarkGray
Write-Host "  New-NetFirewallRule -DisplayName 'DavandChadTravels $port' -Direction Inbound -LocalPort $port -Protocol TCP -Action Allow -Profile Private" -ForegroundColor DarkGray
Write-Host ''

Push-Location "$root\backend\DavandChad.Api"
try { dotnet run --no-launch-profile -c Release } finally { Pop-Location }
