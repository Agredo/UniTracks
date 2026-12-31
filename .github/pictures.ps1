$ErrorActionPreference = 'Continue'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms, UIAutomationClient, UIAutomationTypes
Add-Type -Name W -Namespace Win32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(int f, int x, int y, int d, int e);
[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(System.IntPtr h, int a, out R r, int s);
public struct R { public int L, T, Ri, B; }
'@
[Win32.W]::SetProcessDPIAware() | Out-Null
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { "$_" }
$exe = (Get-ChildItem UniTracks.Maui/bin -Recurse -Filter UniTracks.Maui.exe | Select-Object -First 1).FullName
New-Item pictures -ItemType Directory -Force | Out-Null
$script:number = 10
function Open($page, $seed, $width, $wait) {
    $env:UNITRACKS_PAGE = $page; $env:UNITRACKS_WIDTH = $width
    if ($seed) { $env:UNITRACKS_SEED = '1' } else { Remove-Item Env:UNITRACKS_SEED -ErrorAction Ignore }
    $script:app = Start-Process $exe -PassThru
    Start-Sleep $wait
    $script:app.Refresh()
    if (Test-Path "$env:TEMP\unitracks-pictures.txt") { Get-Content "$env:TEMP\unitracks-pictures.txt"; Remove-Item "$env:TEMP\unitracks-pictures.txt" }
    if ($script:app.HasExited) { Write-Host "ENDED $page $($script:app.ExitCode)" }
    [Win32.W]::SetForegroundWindow($script:app.MainWindowHandle) | Out-Null
}
function Shot($name) {
    $script:number++; $name = "$($script:number)-$name"
    [Win32.W]::SetCursorPos(1910, 5) | Out-Null
    Start-Sleep 1
    $r = New-Object Win32.W+R
    [Win32.W]::DwmGetWindowAttribute($script:app.MainWindowHandle, 9, [ref]$r, 16) | Out-Null
    if ($r.Ri -le $r.L) { Write-Host "NO WINDOW $name"; return }
    $b = New-Object Drawing.Bitmap ($r.Ri - $r.L), ($r.B - $r.T)
    [Drawing.Graphics]::FromImage($b).CopyFromScreen($r.L, $r.T, 0, 0, $b.Size)
    $file = "$PWD\pictures\$name.jpg"
    $codec = [Drawing.Imaging.ImageCodecInfo]::GetImageEncoders() | Where-Object MimeType -eq 'image/jpeg'
    $p = New-Object Drawing.Imaging.EncoderParameters 1; $p.Param[0] = New-Object Drawing.Imaging.EncoderParameter ([Drawing.Imaging.Encoder]::Quality), 80L
    $b.Save($file, $codec, $p)
    $t = [Convert]::ToBase64String([IO.File]::ReadAllBytes($file)); Write-Host "PIC-BEGIN $name.jpg"
    for ($k = 0; $k -lt $t.Length; $k += 4000) { Write-Host ("PIC " + $t.Substring($k, [Math]::Min(4000, $t.Length - $k))) }
    Write-Host "PIC-END"
}
# Clicks like a person: with the mouse, on the middle of the element.
function Click($text, $after = 2) {
    $root = [Windows.Automation.AutomationElement]::FromHandle($script:app.MainWindowHandle)
    $c = New-Object Windows.Automation.PropertyCondition ([Windows.Automation.AutomationElement]::NameProperty), $text
    $e = $root.FindAll('Descendants', $c) | Where-Object { -not $_.Current.IsOffscreen } | Select-Object -First 1
    if (-not $e) { Write-Host "NOT FOUND: $text"; $root.FindAll('Descendants', [Windows.Automation.Condition]::TrueCondition) | ForEach-Object { $_.Current.Name } | Where-Object { $_ } | Select-Object -Unique -First 60 | ForEach-Object { Write-Host "   $_" }; return }
    $q = $e.Current.BoundingRectangle
    [Win32.W]::SetCursorPos([int]($q.X + $q.Width / 2), [int]($q.Y + $q.Height / 2)) | Out-Null
    Start-Sleep -Milliseconds 200; [Win32.W]::mouse_event(2, 0, 0, 0, 0); [Win32.W]::mouse_event(4, 0, 0, 0, 0)
    Start-Sleep $after
}
function Close { Stop-Process -Id $script:app.Id -Force -ErrorAction Ignore; Start-Sleep 2 }

Open 'none' $false '460' 60
Shot 'welcome'
Click 'Weiter'; Shot 'name'
Click 'Dein Name' 1; [Windows.Forms.SendKeys]::SendWait('Mia'); Start-Sleep 1
Click 'Weiter'; Click 'Wandern'; Shot 'sport'
Click 'Weiter'; Shot 'location'
Click 'Standort erlauben' 5; Shot 'location-asked'
Click 'Weiter'; Shot 'ready'
Click "Los geht$([char]0x2019)s" 5; Shot 'tour1'
foreach ($i in 2..5) { Click 'Weiter' 4; Shot "tour$i" }
Click 'Fertig' 3; Shot 'first-steps'
Click 'Einen Trip aufzeichnen' 4; Shot 'record'
Close
Open 'whatsnew' $true '1200' 45; Shot 'whatsnew'; Click 'Alles klar' 3; Shot 'trips'; Close
Open 'city' $true '460' 30; Shot 'city1'; Click 'Weiter' 3; Shot 'city2'; Click 'Weiter' 3; Shot 'city3'; Close
Open 'defense' $true '1200' 30; Shot 'defense0'; Click 'Waldwiese' 4; Shot 'defense1'; Click 'Weiter' 3; Click 'Weiter' 3; Shot 'defense3'; Close
Open 'camp' $true '460' 30; Shot 'camp1'; Click 'Weiter' 3; Click 'Weiter' 3; Shot 'camp3'; Close
Open 'overview' $true '1200' 30; Shot 'overview'; Close
Open 'compare' $true '1200' 30; Shot 'compare'; Close
Open 'settings' $true '460' 30; Shot 'settings'; Click 'Geräte abgleichen' 5; Shot 'sync'; Close
Get-ChildItem "$env:LOCALAPPDATA" -Recurse -Filter '*crash*' -ErrorAction Ignore | Where-Object FullName -match UniTracks | ForEach-Object { Get-Content $_ }
