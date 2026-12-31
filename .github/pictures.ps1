$ErrorActionPreference = 'Continue'
Add-Type -AssemblyName System.Drawing, System.Windows.Forms
Add-Type -Name W -Namespace Win32 -MemberDefinition @'
[DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
[DllImport("user32.dll")] public static extern bool SetForegroundWindow(System.IntPtr h);
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(System.IntPtr h, int a, out R r, int s);
public struct R { public int L, T, Ri, B; }
'@
[Win32.W]::SetProcessDPIAware() | Out-Null
try { Set-DisplayResolution -Width 1920 -Height 1080 -Force } catch { "$_" }
"Screen: $([Windows.Forms.Screen]::PrimaryScreen.Bounds)"
$exe = (Get-ChildItem UniTracks.Maui/bin -Recurse -Filter UniTracks.Maui.exe | Select-Object -First 1).FullName
New-Item pictures -ItemType Directory -Force | Out-Null
$number = 0
foreach ($page in 'achievements', 'trips', 'overview', 'comparison', 'charts', 'city') {
    $number++
    $env:UNITRACKS_PAGE = $page
    $app = Start-Process $exe -PassThru
    Start-Sleep $(if ($number -eq 1) { 70 } else { 45 })
    $app.Refresh()
    if (Test-Path "$env:TEMP\unitracks-pictures.txt") { Get-Content "$env:TEMP\unitracks-pictures.txt"; Remove-Item "$env:TEMP\unitracks-pictures.txt" }
    if ($app.HasExited) { "ENDED $page $($app.ExitCode)"; continue }
    [Win32.W]::SetForegroundWindow($app.MainWindowHandle) | Out-Null
    [Win32.W]::SetCursorPos(1910, 5) | Out-Null
    Start-Sleep 2
    $r = New-Object Win32.W+R
    [Win32.W]::DwmGetWindowAttribute($app.MainWindowHandle, 9, [ref]$r, 16) | Out-Null
    $b = New-Object Drawing.Bitmap ($r.Ri - $r.L), ($r.B - $r.T)
    [Drawing.Graphics]::FromImage($b).CopyFromScreen($r.L, $r.T, 0, 0, $b.Size)
    $file = "$PWD\pictures\$number-$page.png"; $b.Save($file); "$file $($b.Size)"
    Stop-Process -Id $app.Id -Force
    $t = [Convert]::ToBase64String([IO.File]::ReadAllBytes($file)); "PIC-BEGIN $number-$page.png"
    for ($k = 0; $k -lt $t.Length; $k += 4000) { "PIC " + $t.Substring($k, [Math]::Min(4000, $t.Length - $k)) }
    "PIC-END"
}
