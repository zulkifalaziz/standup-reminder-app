# Builds StandUpReminder.exe and the installer (dist\StandUpReminder-Setup-<version>.exe).
# Needs: .NET SDK 8+ and Inno Setup 6.
#   powershell -ExecutionPolicy Bypass -File build.ps1 [-Version 1.0.0]
param([string]$Version = '1.0.0')

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

if (-not (Test-Path (Join-Path $root 'assets\app.ico'))) {
    & (Join-Path $root 'tools\make-icons.ps1')
}

Write-Host "Building StandUpReminder.exe $Version..." -ForegroundColor Cyan
dotnet build (Join-Path $root 'src\StandUpReminder\StandUpReminder.csproj') -c Release "-p:Version=$Version" --nologo
if ($LASTEXITCODE -ne 0) { throw 'dotnet build failed' }

$iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source
if (-not $iscc) {
    $iscc = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
        "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
    ) | Where-Object { Test-Path $_ } | Select-Object -First 1
}
if (-not $iscc) { throw 'Inno Setup 6 (ISCC.exe) not found. Install it with: winget install JRSoftware.InnoSetup' }

Write-Host 'Building installer...' -ForegroundColor Cyan
& $iscc "/DAppVersion=$Version" (Join-Path $root 'installer\StandUpReminder.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup failed' }

Write-Host "Done: $(Join-Path $root "dist\StandUpReminder-Setup-$Version.exe")" -ForegroundColor Green
