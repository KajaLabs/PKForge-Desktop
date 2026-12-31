# Installs a release's setup, uses it with the mouse and takes pictures: check.ps1 SETUP PICTURES
param([string]$Setup, [string]$Pictures)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class Win {
  public struct R { public int L, T, Rt, B; } public struct P { public int X, Y; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr w, out R r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr w, ref P p);
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr w);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, int d, UIntPtr e);
}
'@
[void][Win]::SetProcessDPIAware()
New-Item -ItemType Directory -Force $Pictures | Out-Null
$program = "$env:LOCALAPPDATA\Programs\PKForge"; $exe = "$program\app\PKForge.exe"; $data = "$env:LOCALAPPDATA\PKForge"
$script:failed = 0
function Check($what, $ok) { if ($ok) { "ok    $what" } else { "FAIL  $what"; $script:failed++ } }
function App { Get-Process PKForge -ErrorAction SilentlyContinue | Where-Object MainWindowHandle -ne 0 | Select-Object -First 1 }
function WaitApp($seconds) { for ($i = 0; $i -lt $seconds * 2; $i++) { $a = App; if ($a) { return $a }; Start-Sleep -Milliseconds 500 } }
function At($x, $y) {
  $w = (App).MainWindowHandle; $r = New-Object Win+R; $p = New-Object Win+P
  [void][Win]::GetClientRect($w, [ref]$r); [void][Win]::ClientToScreen($w, [ref]$p)
  [void][Win]::SetCursorPos($p.X + [int]($r.Rt * $x), $p.Y + [int]($r.B * $y)); Start-Sleep -Milliseconds 60
}
function Button($flag) { [Win]::mouse_event($flag, 0, 0, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 80 }
function Click($x, $y) { At $x $y; Button 2; Button 4 }
function RightClick($x, $y) { At $x $y; Button 8; Button 16 }
function Drag($x, $y, $tx, $ty) { At $x $y; Button 2; for ($i = 1; $i -le 20; $i++) { At ($x + ($tx - $x) * $i / 20) ($y + ($ty - $y) * $i / 20) }; Start-Sleep -Milliseconds 300; Button 4 }
function Shot($name) {
  $w = (App).MainWindowHandle; $r = New-Object Win+R; $p = New-Object Win+P
  [void][Win]::GetClientRect($w, [ref]$r); [void][Win]::ClientToScreen($w, [ref]$p)
  $b = New-Object Drawing.Bitmap $r.Rt, $r.B; $g = [Drawing.Graphics]::FromImage($b)
  $g.CopyFromScreen($p.X, $p.Y, 0, 0, $b.Size); $b.Save("$Pictures\$name.png")
  $colours = @{}; for ($i = 0; $i -lt 400; $i++) { $colours[$b.GetPixel(($i * 37) % $b.Width, ($i * 53) % $b.Height).ToArgb()] = 1 }
  "      $name $($b.Width)x$($b.Height), $($colours.Count) colours"
  $script:colours = $colours.Count
}

$os = Get-CimInstance Win32_OperatingSystem; "$($os.Caption) $($os.Version)"
$p = Start-Process $Setup '/S' -PassThru -Wait
Check 'the setup installs' ($p.ExitCode -eq 0 -and (Test-Path $exe))
Check 'the program says its version' ((Get-Item $exe).VersionInfo.ProductVersion -match '^\d+\.\d+\.\d+'); "      $((Get-Item $exe).VersionInfo.ProductVersion)"

# First start, as a new player sees it.
Start-Process $exe
Check 'it opens' ($null -ne (WaitApp 60)); Start-Sleep 12
Shot 'welcome'; Check 'it draws' ($script:colours -gt 5)
[void](App).CloseMainWindow(); Start-Sleep 4
Check 'it closes' ($null -eq (Get-Process PKForge -ErrorAction SilentlyContinue))

# With a folder linked: open a game and move a Pokémon with the mouse.
$saves = Join-Path $env:TEMP 'saves'; New-Item -ItemType Directory -Force $saves | Out-Null
$save = "$saves\Pokemon - Crystal Version.srm"; Copy-Item "$PSScriptRoot\Pokemon - Crystal Version.srm" $save
$folders = ConvertTo-Json -Compress -InputObject @(@{ Kind = 0; TreeId = $saves; DisplayName = 'saves' })
@{ setup_wizard = @{ Type = 'int'; Value = '99' }; second_screen_off = @{ Type = 'bool'; Value = 'true' }; desktop_play_style = @{ Type = 'string'; Value = 'Touch' }
   watched_emulator_roots = @{ Type = 'string'; Value = $folders } } | ConvertTo-Json | Set-Content "$data\settings.json" -Encoding utf8
$before = (Get-FileHash $save -Algorithm MD5).Hash
Start-Process $exe; [void](WaitApp 60); Start-Sleep 15
[void][Win]::SetForegroundWindow((App).MainWindowHandle); Shot 'home'
Click 0.5 0.3; Start-Sleep 6; Shot 'box'
Drag 0.199 0.222 0.439 0.435; Start-Sleep 4; Shot 'moved'
$after = (Get-FileHash $save -Algorithm MD5).Hash
Check 'a Pokemon dragged is moved and saved' ($before -ne $after); "      $before -> $after"
RightClick 0.439 0.435; Start-Sleep 2; Shot 'actions'

$second = Start-Process $exe -PassThru
Check 'a second start gives way to the first' ($second.WaitForExit(20000))

# As its own update does it: the setup waits for PKForge to close and opens it again.
$first = (App).Id
$p = Start-Process $Setup '/UPDATE' -PassThru; Start-Sleep 3
[void](App).CloseMainWindow()
$back = $null; for ($i = 0; $i -lt 90 -and -not $back; $i++) { Start-Sleep 1; $a = App; if ($a -and $a.Id -ne $first) { $back = $a } }
Check 'an update opens it again' ($null -ne $back); Start-Sleep 12; if ($back) { Shot 'updated'; [void](App).CloseMainWindow(); Start-Sleep 4 }

Start-Process "$program\Uninstall.exe" '/S' -Wait; Start-Sleep 8
Check 'uninstalling removes the program' (-not (Test-Path $exe))
Check 'uninstalling keeps the settings' (Test-Path "$data\settings.json")
'--- log'; Get-Content "$data\logs\pkforge.log" | Select-Object -Last 40
exit $script:failed
