<#
.SYNOPSIS
    Publica o HaxelTimer (win-x64) e compila o instalador com Inno Setup 6.

.EXAMPLE
    .\installer\build-installer.ps1
    .\installer\build-installer.ps1 -Version 1.1.0
    .\installer\build-installer.ps1 -FrameworkDependent
#>
[CmdletBinding()]
param(
    [string]$Version = "1.0.0",
    [switch]$FrameworkDependent
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repoRoot "src\HaxelTimer.App\HaxelTimer.App.csproj"
$publishDir = Join-Path $repoRoot "artifacts\publish\win-x64"
$outputDir = Join-Path $repoRoot "artifacts\installer"
$issFile = Join-Path $PSScriptRoot "HaxelTimer.iss"

$selfContained = if ($FrameworkDependent) { "false" } else { "true" }

Write-Host "==> Publicando HaxelTimer v$Version (win-x64, self-contained=$selfContained)..." -ForegroundColor Cyan
if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

dotnet publish $appProject `
    -c Release `
    -r win-x64 `
    --self-contained $selfContained `
    -p:Version=$Version `
    -p:DebugType=None `
    -p:DebugSymbols=false `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "Falha no dotnet publish (exit code $LASTEXITCODE)."
}

# Localizar ISCC.exe (Inno Setup 6)
$isccCmd = Get-Command iscc.exe -ErrorAction SilentlyContinue
$iscc = if ($isccCmd) { $isccCmd.Source } else { $null }
if (-not $iscc) {
    $candidates = @(
        "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
        "${env:ProgramFiles}\Inno Setup 6\ISCC.exe",
        "${env:LOCALAPPDATA}\Programs\Inno Setup 6\ISCC.exe"
    )
    $iscc = $candidates | Where-Object { Test-Path $_ } | Select-Object -First 1
}

if (-not $iscc) {
    Write-Warning "Inno Setup 6 (ISCC.exe) não encontrado."
    Write-Host "Instale com: winget install JRSoftware.InnoSetup" -ForegroundColor Yellow
    Write-Host "Depois rode novamente: .\installer\build-installer.ps1 -Version $Version" -ForegroundColor Yellow
    exit 1
}

Write-Host "==> Compilando instalador com $iscc..." -ForegroundColor Cyan
& $iscc $issFile "/DMyAppVersion=$Version" "/DPublishDir=$publishDir" "/DOutputDir=$outputDir"

if ($LASTEXITCODE -ne 0) {
    throw "Falha ao compilar instalador com Inno Setup (exit code $LASTEXITCODE)."
}

$setupExe = Join-Path $outputDir "HaxelTimer-Setup-$Version.exe"
Write-Host "==> Instalador gerado com sucesso: $setupExe" -ForegroundColor Green
