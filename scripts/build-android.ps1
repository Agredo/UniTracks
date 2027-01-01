#Requires -Version 7.0
<#
.SYNOPSIS
    Baut das signierte Android-APK von UniTracks nach dist\. Laeuft unter Windows, macOS und Linux.

.DESCRIPTION
    Signiert wird mit UniTracks.Maui\unitracks.keystore (Alias unitracks). Die Datei liegt nur lokal und
    ist per .gitignore ausgeschlossen. Das Passwort kommt aus UNITRACKS_KEYSTORE_PASSWORD oder lokal
    aus UniTracks.Maui\unitracks.keystore.props. In der CI wird der Keystore aus dem Secret
    ANDROID_KEYSTORE_BASE64 wiederhergestellt.

.EXAMPLE
    pwsh -File scripts\build-android.ps1
#>
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'UniTracks.Maui/UniTracks.Maui.csproj'
$keystore = Join-Path $repoRoot 'UniTracks.Maui/unitracks.keystore'
$dist = Join-Path $repoRoot 'dist'

if (-not (Test-Path $keystore)) {
    throw "Keystore fehlt: $keystore`nDer Keystore liegt nur lokal (per .gitignore ausgeschlossen) – Backup einspielen oder in der CI aus dem Secret ANDROID_KEYSTORE_BASE64 wiederherstellen."
}

if (-not $env:JAVA_HOME) {
    $jdk = Get-ChildItem 'C:\Program Files (x86)\Android\openjdk', 'C:\Program Files\Android\openjdk', '/Library/Java/JavaVirtualMachines', '/usr/lib/jvm' -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name | Select-Object -Last 1
    if ($jdk) {
        $env:JAVA_HOME = if ($IsMacOS) { Join-Path $jdk.FullName 'Contents/Home' } else { $jdk.FullName }
    }
}
if (-not $env:JAVA_HOME) {
    throw 'JAVA_HOME ist nicht gesetzt und es wurde kein JDK gefunden.'
}

if (-not $env:UNITRACKS_KEYSTORE_PASSWORD -and -not (Test-Path (Join-Path $repoRoot 'UniTracks.Maui/unitracks.keystore.props'))) {
    throw 'Das Keystore-Passwort fehlt. UNITRACKS_KEYSTORE_PASSWORD setzen oder UniTracks.Maui/unitracks.keystore.props anlegen, siehe PACKAGING.md.'
}

# The SDK is pinned by global.json, which dotnet looks for from the current folder.
Push-Location $repoRoot
try {
    dotnet publish $project -f net11.0-android -c Release -p:AndroidPackageFormat=apk -p:MauiTargetFrameworks=net11.0-android
    if ($LASTEXITCODE -ne 0) { throw 'Der Build ist fehlgeschlagen.' }
}
finally { Pop-Location }

$version = [regex]::Match((Get-Content $project -Raw), '<ApplicationDisplayVersion>([^<]+)<').Groups[1].Value
$signed = Join-Path $repoRoot 'UniTracks.Maui/bin/Release/net11.0-android/publish/com.agredoapplication.unitracks-Signed.apk'
if (-not (Test-Path $signed)) { throw "Das signierte APK wurde nicht erzeugt: $signed" }

$target = Join-Path $dist "UniTracks-$version-android.apk"
New-Item -ItemType Directory -Path $dist -Force | Out-Null
Copy-Item $signed $target -Force
Write-Host ("{0} ({1:0.0} MB)" -f $target, ((Get-Item $target).Length / 1MB)) -ForegroundColor Green
