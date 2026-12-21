param([string]$Package = "")
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetFullPath("$PSScriptRoot\..")
if (-not $Package) { $Package = "$root\release\install-smoke-package\DIMPIK-Setup-Smoke.exe" }
$destination = "$root\release\install-smoke-app"
$log = "$root\release\install-smoke-package\install.log"
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
if (Test-Path -LiteralPath $destination) { throw 'Smoke install destination already exists; inspect it before retrying.' }
if (-not ('DimpikTrayCheck' -as [type])) {
    Add-Type @'
using System;
using System.Runtime.InteropServices;
public static class DimpikTrayCheck {
    [StructLayout(LayoutKind.Sequential)]
    struct IconId { public uint size; public IntPtr window; public uint id; public Guid guid; }
    [StructLayout(LayoutKind.Sequential)]
    struct Rect { public int left, top, right, bottom; }
    [DllImport("user32.dll", CharSet=CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("shell32.dll")]
    static extern int Shell_NotifyIconGetRect(ref IconId icon, out Rect rect);
    public static bool Registered(uint expected) {
        var icon = new IconId { size=(uint)Marshal.SizeOf(typeof(IconId)), window=FindWindow("DIMPIK.Tray", null), id=1 };
        uint pid;
        Rect rect;
        return GetWindowThreadProcessId(icon.window, out pid) != 0 && pid == expected &&
            Shell_NotifyIconGetRect(ref icon, out rect) == 0;
    }
}
'@
}
if ((Get-Item -LiteralPath $Package).Length -gt 20000000) { throw 'Installer exceeds 20 MB.' }
$editor = Join-Path $destination 'editor'
$legacy = @('DIMPIK.dll', 'DIMPIK.runtimeconfig.json', 'DIMPIK.deps.json', 'coreclr.dll',
    'System.Private.CoreLib.dll', 'hostfxr.dll', 'ko\System.Windows.Forms.resources.dll')
$unrelated = Join-Path $editor 'keep-me.txt'
try {
    foreach ($round in 1..2) {
        if ($round -eq 2) {
            # Simulate a prior self-contained editor at the same installation path.
            New-Item -ItemType Directory -Force -Path "$editor\ko" | Out-Null
            foreach ($name in $legacy) { [IO.File]::WriteAllText((Join-Path $editor $name), 'legacy') }
            [IO.File]::WriteAllText($unrelated, 'keep')
        }
        $setup = Start-Process -FilePath $package -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/CURRENTUSER','/NOICONS',"/DIR=""$destination""","/LOG=""$log""" -WindowStyle Hidden -PassThru -Wait
        if ($setup.ExitCode -ne 0) { throw "Installer returned $($setup.ExitCode)" }
        foreach ($name in 'DIMPIK.exe','editor\DIMPIK.exe','editor\DIMPIK.exe.config','editor\System.Text.Json.dll','editor\System.Memory.dll') {
            if (-not (Test-Path -LiteralPath (Join-Path $destination $name))) { throw "Missing installed file: $name" }
        }
        foreach ($name in $legacy) {
            if (Test-Path -LiteralPath (Join-Path $editor $name)) { throw "Legacy file left installed: $name" }
        }
        [xml]$config = Get-Content -LiteralPath "$editor\DIMPIK.exe.config" -Raw
        if ($config.configuration.startup.supportedRuntime.sku -ne '.NETFramework,Version=v4.8.1') { throw 'Wrong editor runtime.' }
        if ($round -eq 2) {
            if ([IO.File]::ReadAllText($unrelated) -ne 'keep') { throw 'Unrelated file removed by update.' }
            [IO.File]::Delete($unrelated)
        }
        $bytes = (Get-ChildItem -LiteralPath $destination -File -Recurse -Force | Measure-Object Length -Sum).Sum
        if ($bytes -gt 20000000) { throw "Installation exceeds 20 MB ($bytes bytes)." }
        $license = Get-Content -LiteralPath "$destination\LICENSE.txt" -Raw -Encoding UTF8
        if (-not $license.Contains('MIT License') -or -not $license.Contains('AAStudio.kr')) { throw 'Installed license is missing the MIT license or publisher.' }
        if ([Diagnostics.FileVersionInfo]::GetVersionInfo("$destination\DIMPIK.exe").CompanyName -ne 'AAStudio.kr') { throw 'Launcher publisher is incorrect.' }
        if (Get-ChildItem -LiteralPath $destination -Filter '*.pdb' -Recurse) { throw 'Debug symbols were installed.' }
        $startup = (Get-ItemProperty -LiteralPath $runKey).'DIMPIK-InstallSmoke'
        if ($startup -ne "`"$destination\DIMPIK.exe`" --background") { throw 'Startup command is incorrect.' }
        if (-not (Select-String -LiteralPath $log -SimpleMatch 'DIMPIK startup registration verified' -Quiet)) {
            throw 'Installer did not confirm startup registration.'
        }
        # Isolate session cleanup from the real user's saved tabs.
        $previousData = $env:DIMPIK_DATA_DIR
        $tray = $null
        try {
            $env:DIMPIK_DATA_DIR = "$destination\smoke-data"
            $tray = Start-Process -FilePath "$destination\DIMPIK.exe" -ArgumentList '--background' -PassThru
            $deadline = [DateTime]::UtcNow.AddSeconds(15)
            while (-not [DimpikTrayCheck]::Registered($tray.Id)) {
                if ($tray.HasExited) { throw 'Tray exited early. Close any existing DIMPIK tray before testing.' }
                if ([DateTime]::UtcNow -gt $deadline) { throw 'Tray icon registration timed out.' }
                Start-Sleep -Milliseconds 250
            }
        } finally {
            $env:DIMPIK_DATA_DIR = $previousData
            if ($tray -and -not $tray.HasExited) { $tray.Kill(); $tray.WaitForExit() }
        }
        Write-Output "PASS: install round $round, $bytes bytes, .NET Framework 4.8.1, optional startup registration, no PDB."
    }
} finally {
    if (Test-Path -LiteralPath "$destination\unins000.exe") {
        $uninstall = Start-Process -FilePath "$destination\unins000.exe" -ArgumentList '/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART' -WindowStyle Hidden -PassThru -Wait
        if ($uninstall.ExitCode -ne 0) { throw "Uninstaller returned $($uninstall.ExitCode)" }
        $until = [DateTime]::UtcNow.AddSeconds(10)
        while ((Test-Path -LiteralPath "$destination\DIMPIK.exe") -and [DateTime]::UtcNow -lt $until) { Start-Sleep -Milliseconds 100 }
        if (Test-Path -LiteralPath "$destination\DIMPIK.exe") { throw 'Uninstall left the launcher.' }
        if ((Get-ItemProperty -LiteralPath $runKey -ErrorAction SilentlyContinue).'DIMPIK-InstallSmoke') { throw 'Uninstall left startup registration.' }
        Write-Output 'PASS: uninstall removed program and test startup entry.'
    }
}
