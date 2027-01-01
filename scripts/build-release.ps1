#Requires -Version 7.0
<#
.SYNOPSIS
    Baut das Store-Paket von UniTracks: MSIX-Bundle (x64 + arm64) nach dist\.

.DESCRIPTION
    Ein Lauf erzeugt die Dateien fuer dist\:

        UniTracks.Maui_<Version>_x64_arm64.msixbundle           zum Sideloaden/Testen
        UniTracks.Maui_<Version>_x64_arm64_bundle.msixupload    fuer Partner Center / msstore
        UniTracks.Maui_<Version>_x64_arm64.cer                  Zertifikat (nur bei Signatur)

    Alte UniTracks-Artefakte in dist\ werden entfernt, sofern nicht -KeepOldArtifacts gesetzt ist.

    Die Version kommt aus UniTracks.Maui.csproj (ApplicationDisplayVersion) und
    Platforms\Windows\Package.appxmanifest (Identity Version). Beide muessen zusammenpassen
    (0.6.1 -> 0.6.1.0), sonst bricht das Skript ab. Details in PACKAGING.md.

.PARAMETER OutputDirectory
    Zielordner. Standard: <Repo>\dist.

.PARAMETER KeepOldArtifacts
    Laesst aeltere Versionen in dist\ stehen.

.PARAMETER ExtraArguments
    Zusaetzliche Argumente fuer jeden dotnet-Aufruf. Auf GitHub haelt
    -p:MauiTargetFrameworks=... die Workloads der anderen Plattformen draussen.

.EXAMPLE
    pwsh -File scripts\build-release.ps1
#>
[CmdletBinding()]
param(
    [string]$OutputDirectory,

    [switch]$KeepOldArtifacts,

    [string[]]$ExtraArguments = @()
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'UniTracks.Maui\UniTracks.Maui.csproj'
$manifest = Join-Path $repoRoot 'UniTracks.Maui\Platforms\Windows\Package.appxmanifest'
$windowsTfm = 'net11.0-windows10.0.26100.0'
$certificateThumbprint = '727E15C7BE0E2740F464383F1D81FE6314C1F357'

if (-not (Test-Path $project)) { throw "Projekt nicht gefunden: $project" }
if (-not (Test-Path $manifest)) { throw "Manifest nicht gefunden: $manifest" }
if (-not $OutputDirectory) { $OutputDirectory = Join-Path $repoRoot 'dist' }

function Write-Step([string]$text) {
    Write-Host ''
    Write-Host "== $text" -ForegroundColor Cyan
}

function Get-VersionInfo {
    $csproj = Get-Content $project -Raw
    $display = [regex]::Match($csproj, '<ApplicationDisplayVersion>([^<]+)</ApplicationDisplayVersion>').Groups[1].Value
    $build = [regex]::Match($csproj, '<ApplicationVersion>([^<]+)</ApplicationVersion>').Groups[1].Value

    if (-not $display) { throw 'ApplicationDisplayVersion fehlt in UniTracks.Maui.csproj.' }
    if (-not $build) { throw 'ApplicationVersion fehlt in UniTracks.Maui.csproj.' }

    $package = [regex]::Match((Get-Content $manifest -Raw), '<Identity\s+[^>]*Version="([^"]+)"').Groups[1].Value
    if (-not $package) { throw 'Version fehlt im Identity-Element von Package.appxmanifest.' }

    $expected = "$display.0"
    if ($package -ne $expected) {
        throw @"
Die Windows-Paketversion passt nicht zur App-Version.

    UniTracks.Maui.csproj           ApplicationDisplayVersion = $display
    Package.appxmanifest         Identity Version          = $package
    erwartet                                                  $expected

Die vierte Stelle gehoert dem Store und bleibt 0. Vor jedem Release beide Dateien anheben,
sonst lehnt Partner Center die Einreichung als bereits vergeben ab.
"@
    }

    [pscustomobject]@{ Display = $display; Build = $build; Package = $package }
}

function Invoke-DotNetBuild {
    param(
        [Parameter(Mandatory)][string[]]$Arguments,
        [Parameter(Mandatory)][string]$LogName
    )

    $log = Join-Path $env:TEMP "unitracks-$LogName.log"
    Write-Host "   dotnet $($Arguments -join ' ')" -ForegroundColor DarkGray

    Push-Location $repoRoot
    try {
        & dotnet @Arguments *> $log
        $code = $LASTEXITCODE
    }
    finally {
        Pop-Location
    }

    if ($code -ne 0) {
        Write-Host "   Fehlgeschlagen (Exit $code). Letzte Zeilen aus $log :" -ForegroundColor Red
        Get-Content $log -Tail 30 | ForEach-Object { Write-Host "   $_" -ForegroundColor Red }
        throw "dotnet build fehlgeschlagen (Log: $log)."
    }

    Select-String -Path $log -Pattern 'PackageSuccessfullyCreated|warning |Warnung' |
        Select-Object -Last 3 | ForEach-Object { Write-Host "   $($_.Line.Trim())" -ForegroundColor DarkGray }
}

function Test-SigningCertificate([string]$thumbprint) {
    if (-not $thumbprint) { return $false }
    return $null -ne (Get-ChildItem "Cert:\CurrentUser\My\$thumbprint" -ErrorAction SilentlyContinue)
}

function Build-Windows {
    param([pscustomobject]$Version)

    Write-Step "Windows: MSIX-Bundle $($Version.Package) (x64 + arm64)"

    # Ein Lauf pro Architektur, dann ein Bundle-Lauf, der die jeweils andere Architektur
    # verschachtelt selbst baut. Der Bundle-Lauf laeuft mit der Plattform, die in
    # AppxBundlePlatforms zuletzt steht. Nacheinander, nie parallel.
    $work = Join-Path $env:TEMP ("unitracks-msix-" + [guid]::NewGuid().ToString('N').Substring(0, 8))
    New-Item -ItemType Directory -Path $work | Out-Null

    try {
        $common = @(
            'build', $project,
            '-f', $windowsTfm,
            '-c', 'Release',
            '-p:UniTracksMsix=true',
            "-p:AppxPackageDir=$work\"
        ) + $ExtraArguments

        if (-not (Test-SigningCertificate $certificateThumbprint)) {
            Write-Host "   Zertifikat $($certificateThumbprint.Substring(0, 8))... nicht in CurrentUser\My - baue unsigniert." -ForegroundColor Yellow
            Write-Host '   (Fuer den Store in Ordnung: Partner Center signiert neu.)' -ForegroundColor Yellow
            $common += '-p:AppxPackageSigningEnabled=false'
        }

        Invoke-DotNetBuild -LogName 'msix-x64' -Arguments ($common + @('-p:Platform=x64'))
        Invoke-DotNetBuild -LogName 'msix-arm64' -Arguments ($common + @('-p:Platform=arm64'))
        Invoke-DotNetBuild -LogName 'msix-bundle' -Arguments ($common + @(
                '-p:Platform=arm64',
                '-p:AppxBundlePlatforms=x64|arm64'
            ))

        $bundle = Get-ChildItem $work -Recurse -Filter '*.msixbundle' -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $bundle) { throw "Kein .msixbundle unter $work gefunden." }

        $upload = Get-ChildItem $work -Recurse -Filter '*_x64_arm64_bundle.msixupload' -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $upload) {
            $upload = Get-ChildItem $work -Recurse -Filter '*.msixupload' -ErrorAction SilentlyContinue | Select-Object -First 1
        }
        if (-not $upload) { throw "Kein .msixupload unter $work gefunden." }

        $cert = Get-ChildItem $work -Recurse -Filter '*.cer' -ErrorAction SilentlyContinue | Select-Object -First 1
    }
    catch {
        Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
        throw
    }

    [pscustomobject]@{
        WorkDir = $work
        Bundle  = $bundle.FullName
        Upload  = $upload.FullName
        Cert    = if ($cert) { $cert.FullName } else { $null }
    }
}

function Clear-OldArtifacts {
    param([string]$Directory, [string]$PackageVersion)

    $current = @(
        "UniTracks.Maui_${PackageVersion}_x64_arm64.msixbundle",
        "UniTracks.Maui_${PackageVersion}_x64_arm64_bundle.msixupload",
        "UniTracks.Maui_${PackageVersion}_x64_arm64.cer"
    )

    Get-ChildItem $Directory -File -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -match '^UniTracks\.Maui_' -and $current -notcontains $_.Name } |
        ForEach-Object {
            Write-Host "   entferne $($_.Name)" -ForegroundColor DarkGray
            Remove-Item $_.FullName -Force
        }
}

# ---------------------------------------------------------------- Ablauf

$version = Get-VersionInfo
Write-Host "UniTracks $($version.Display) (Build $($version.Build)), Windows-Paket $($version.Package)" -ForegroundColor Green
Write-Host "Ziel: $OutputDirectory"

New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null

$windows = Build-Windows -Version $version

Write-Step 'Nach dist kopieren'

try {
    Copy-Item $windows.Bundle (Join-Path $OutputDirectory "UniTracks.Maui_$($version.Package)_x64_arm64.msixbundle") -Force
    Copy-Item $windows.Upload (Join-Path $OutputDirectory "UniTracks.Maui_$($version.Package)_x64_arm64_bundle.msixupload") -Force
    if ($windows.Cert) {
        Copy-Item $windows.Cert (Join-Path $OutputDirectory "UniTracks.Maui_$($version.Package)_x64_arm64.cer") -Force
    }
}
finally {
    if ($windows) { Remove-Item $windows.WorkDir -Recurse -Force -ErrorAction SilentlyContinue }
}

if (-not $KeepOldArtifacts) { Clear-OldArtifacts -Directory $OutputDirectory -PackageVersion $version.Package }

Write-Step 'Ergebnis'
Get-ChildItem $OutputDirectory -File |
    Sort-Object Name |
    Format-Table Name, @{ Name = 'MB'; Expression = { [math]::Round($_.Length / 1MB, 1) } }, LastWriteTime -AutoSize |
    Out-String -Width 120 |
    Write-Host

Write-Host 'Store-Upload: .msixupload in Partner Center hochladen (oder msstore publish, siehe PACKAGING.md).' -ForegroundColor Green
