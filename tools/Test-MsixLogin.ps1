# Run in Windows PowerShell after a real sign-in, before manually opening DIMPIK.
# This check never launches DIMPIK and never writes startup settings.
param([string]$PackageName = '*', [ValidateRange(0,300)][int]$TimeoutSeconds = 60)
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot\TrayIconCheck.ps1"

$matchesFound = @(
    foreach ($package in (Get-AppxPackage -Name $PackageName -PackageTypeFilter Main)) {
        $manifest = Get-AppxPackageManifest -Package $package.PackageFullName -ErrorAction SilentlyContinue
        if (-not $manifest) { continue }
        foreach ($application in $manifest.Package.Applications.Application) {
            $exe = $application.Executable
            if ($exe -match '(^|\\)DIMPIK\.exe$' -and $exe -notmatch '(^|\\)editor\\') {
                [pscustomobject]@{ Package = $package; App = $application }
            }
        }
    }
)
if ($matchesFound.Count -ne 1) { throw "Found $($matchesFound.Count) DIMPIK launchers. Check the MSIX installation or specify -PackageName." }
$installed = $matchesFound[0].Package
$app = $matchesFound[0].App
Write-Output "Installed: $($installed.PackageFullName)"
$tasks = $app.SelectNodes(".//*[@Category='windows.startupTask']")
if ($tasks.Count -ne 1) { throw "Expected one windows.startupTask for DIMPIK, found $($tasks.Count)." }
$task = $tasks[0]
$arguments = $task.GetAttribute('Parameters', 'http://schemas.microsoft.com/appx/manifest/uap/windows10/10')
if ($task.Executable -ne $app.Executable -or $arguments -cne '--background') {
    throw 'The MSIX startup task does not target the tray launcher with --background.'
}
Write-Output "Task: $($task.StartupTask.TaskId), manifest default enabled: $($task.StartupTask.Enabled)"
$native = Join-Path $installed.InstallLocation $app.Executable
$session = (Get-Process -Id $PID).SessionId
$until = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
do {
    $running = @(Get-CimInstance Win32_Process -Filter "Name='DIMPIK.exe' AND SessionId=$session")
    $tray = @($running | Where-Object { $_.ExecutablePath -eq $native })
    if ($tray.Count -eq 1 -and [DimpikTrayCheck]::Registered($tray[0].ProcessId)) { break }
    if ([DateTime]::UtcNow -ge $until) {
        if (!$tray.Count) { throw 'Packaged tray did not start. Check first launch, Windows startup permissions and other DIMPIK installations.' }
        throw 'Expected one packaged launcher with a registered Explorer tray icon.'
    }
    Start-Sleep -Milliseconds 500
} while ($true)
if ($tray[0].CommandLine -cnotmatch '(?:^|\s)"?--background"?(?:\s|$)') { throw 'Launcher started without --background.' }
if ($running.Count -ne 1) { throw 'An editor or another DIMPIK instance is also running.' }
Write-Output 'PASS: one MSIX tray process, --background, Explorer icon registered, no editor.'
