# Self-check. Run build.ps1 first. Uses a random mutex name, so Roblox is not touched.
# Run: powershell -ExecutionPolicy Bypass -File test.ps1
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
[void][Reflection.Assembly]::Load([IO.File]::ReadAllBytes("$PSScriptRoot\MultiRobloxUI.exe"))
function Assert($ok, $what) { if (-not $ok) { throw "FAIL: $what" }; "ok: $what" }

$name = "MultiRobloxTest_" + [guid]::NewGuid()
# Another process owns the mutex first, as Roblox would.
$owner = Start-Process powershell -PassThru -WindowStyle Hidden -ArgumentList '-NoProfile', '-Command', "`$m = New-Object Threading.Mutex(`$true, '$name'); Start-Sleep 60"
try {
    $m = $null
    for ($i = 0; $i -lt 100 -and -not [Threading.Mutex]::TryOpenExisting($name, [ref]$m); $i++) { Start-Sleep -Milliseconds 100 }
    Assert $m 'other process created the mutex'
    $m.Dispose()
    $g = New-Object MutexGuard $name
    Assert (-not $g.TryAcquire()) 'not acquired while another process owns it'
} finally { $owner.Kill(); $owner.WaitForExit() }
Assert $g.TryAcquire() 'acquired after the owner was killed'
Assert $g.TryAcquire() 'second call is harmless'

$probe = "`$m = New-Object Threading.Mutex(`$false, '$name'); if (`$m.WaitOne(0)) { `$m.ReleaseMutex(); exit 0 } else { exit 1 }"
powershell -NoProfile -Command $probe
Assert ($LASTEXITCODE -eq 1) 'other processes are locked out while held'
$g.Dispose()
powershell -NoProfile -Command $probe
Assert ($LASTEXITCODE -eq 0) 'released on dispose'

$area = New-Object Drawing.Rectangle 100, 50, 1200, 800
foreach ($n in 1..9) {
    $cells = 0..($n - 1) | ForEach-Object { [MainForm]::Cell($area, $n, $_) }
    foreach ($c in $cells) {
        if (-not $area.Contains($c)) { throw "FAIL: $n windows, cell outside the screen: $c" }
        if (@($cells | Where-Object { $_.IntersectsWith($c) }).Count -ne 1) { throw "FAIL: $n windows, cells overlap" }
    }
}
Assert ([MainForm]::Cell($area, 1, 0) -eq $area) 'one window fills the screen; 1-9 windows stay on screen without overlap'
