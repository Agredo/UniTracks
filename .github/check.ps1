Add-Type -AssemblyName System.IO.Compression.FileSystem, System.Drawing, System.Windows.Forms
$bundle = (Get-ChildItem out -Recurse -Filter *.msixbundle | Select-Object -First 1).FullName
[IO.Compression.ZipFile]::ExtractToDirectory($bundle, "$PWD\bundle")
foreach ($msix in Get-ChildItem bundle -Filter *.msix) {
    $dir = "$PWD\x-$($msix.BaseName -replace '.*_','')"
    [IO.Compression.ZipFile]::ExtractToDirectory($msix.FullName, $dir)
    "=== $($msix.Name) $($msix.Length)"
    foreach ($n in 'UniTracks.Maui.exe', 'coreclr.dll', 'UniTracks.Maui.dll', 'e_sqlite3.dll', 'libSkiaSharp.dll') {
        $f = Get-ChildItem $dir -Recurse -Filter $n | Select-Object -First 1
        if (-not $f) { "MISSING $n"; continue }
        $b = [IO.File]::ReadAllBytes($f.FullName); $o = [BitConverter]::ToInt32($b, 60); "$n {0:X}" -f [BitConverter]::ToUInt16($b, $o + 4)
    }
    "ML: " + ((Get-ChildItem $dir -Recurse -Include onnxruntime.dll, DirectML.dll).Name -join ',')
}
reg add HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\AppModelUnlock /t REG_DWORD /f /v AllowDevelopmentWithoutDevLicense /d 1 | Out-Null
$runtime = Get-ChildItem "$env:USERPROFILE\.nuget\packages\microsoft.windowsappsdk.runtime" -Recurse -Filter 'Microsoft.WindowsAppRuntime.2.msix' | Where-Object FullName -match 'x64'
"runtime: $($runtime.FullName)"
$runtime | Select-Object -Last 1 | ForEach-Object { Add-AppxPackage $_.FullName }
$x64 = Get-ChildItem -Directory -Filter 'x-x64' | Select-Object -First 1
Add-AppxPackage -Register "$($x64.FullName)\AppxManifest.xml"
Get-AppxPackage *UniTracks* | Format-List PackageFullName, Status
Start-Process "shell:AppsFolder\21006AgredoApplication.UniTracks_mer5cbnfpf0er!App"
Start-Sleep 60
$p = Get-Process UniTracks.Maui -ErrorAction SilentlyContinue
if ($p) { "STARTED responding=$($p.Responding) title=$($p.MainWindowTitle)" } else { "NOT RUNNING"; Get-WinEvent -LogName Application -MaxEvents 15 | Format-List TimeCreated, ProviderName, Message }
$s = [Windows.Forms.Screen]::PrimaryScreen.Bounds; $b = New-Object Drawing.Bitmap $s.Width, $s.Height
[Drawing.Graphics]::FromImage($b).CopyFromScreen(0, 0, 0, 0, $b.Size); $b.Save("$PWD\s.png")
$t = [Convert]::ToBase64String([IO.File]::ReadAllBytes("$PWD\s.png")); 'PIC-BEGIN packaged.png'
for ($k = 0; $k -lt $t.Length; $k += 4000) { 'PIC ' + $t.Substring($k, [Math]::Min(4000, $t.Length - $k)) }
'PIC-END'
