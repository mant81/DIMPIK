# Reuse the Store identity, assets and application ID from the previous submission.
param(
    [Parameter(Mandatory)][string]$BaseMsix,
    [string]$MakeAppx,
    [version]$PackageVersion
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $BaseMsix).Path
if ([IO.Path]::GetExtension($source) -ne '.msix') { throw 'Supply the previous unencrypted x64 .msix submission.' }
if (-not $MakeAppx) {
    $MakeAppx = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" |
        Sort-Object { [version]$_.Directory.Parent.Name } -Descending | Select-Object -First 1 -ExpandProperty FullName
}
if (-not $MakeAppx -or -not (Test-Path -LiteralPath $MakeAppx)) { throw 'Windows SDK MakeAppx.exe required.' }
$project = [xml](Get-Content -LiteralPath "$PSScriptRoot\src\DIMPIK\DIMPIK.csproj" -Raw)
if (-not $PackageVersion) { $PackageVersion = [version]($project.Project.PropertyGroup.Version + '.0') }
$output = Join-Path $PSScriptRoot "release\msix\DIMPIK_$($PackageVersion)_x64.msix"
if (Test-Path -LiteralPath $output) { throw "Output already exists: $output" }

& "$PSScriptRoot\build-exe.cmd"
if ($LASTEXITCODE -ne 0) { throw 'Application build failed.' }
$staging = Join-Path $PSScriptRoot ('release\msix-' + [guid]::NewGuid().ToString('N'))
$payload = Join-Path $PSScriptRoot 'release\app'
try {
    & $MakeAppx unpack /p $source /d $staging /o
    if ($LASTEXITCODE -ne 0) { throw 'MSIX unpack failed.' }
    $manifest = Join-Path $staging 'AppxManifest.xml'
    $previous = [xml](Get-Content -LiteralPath $manifest -Raw -Encoding UTF8)
    if ($PackageVersion -le [version]$previous.Package.Identity.Version) { throw 'Increase -PackageVersion for a Store update.' }
    $relative = & "$PSScriptRoot\tools\Set-MsixTrayStartup.ps1" -Manifest $manifest -Version $PackageVersion
    $native = [IO.Path]::GetFullPath((Join-Path $staging $relative))
    if (-not $native.StartsWith($staging + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) { throw 'Invalid launcher path.' }
    $app = Split-Path -Parent $native
    if (-not (Test-Path -LiteralPath "$app\editor\DIMPIK.exe")) { throw 'Expected the DIMPIK editor beside the native launcher.' }

    # Replace only the app binaries in the disposable staging tree. Do not
    # carry forward an old runtime, package signature, or nested uninstaller.
    foreach ($name in 'editor','langs') {
        if (Test-Path -LiteralPath "$app\$name") { Remove-Item -LiteralPath "$app\$name" -Recurse -Force }
        Copy-Item -LiteralPath "$payload\$name" -Destination $app -Recurse
    }
    Copy-Item -LiteralPath "$payload\DIMPIK.exe" -Destination $native -Force
    Copy-Item -LiteralPath "$PSScriptRoot\LICENSE.txt" -Destination $app -Force
    foreach ($file in 'AppxBlockMap.xml','AppxSignature.p7x','[Content_Types].xml','AppxMetadata\CodeIntegrity.cat') {
        if (Test-Path -LiteralPath "$staging\$file") { Remove-Item -LiteralPath "$staging\$file" -Force }
    }
    Get-ChildItem -LiteralPath $app -File | Where-Object { $_.Name -match '^unins[0-9]{3}\.(exe|dat|msg)$' } |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
    $bytes = (Get-ChildItem -LiteralPath $staging -File -Recurse -Force | Measure-Object Length -Sum).Sum
    if ($bytes -gt 20000000) { throw "MSIX payload exceeds 20 MB ($bytes bytes)." }
    New-Item -ItemType Directory -Path (Split-Path -Parent $output) -Force | Out-Null
    $candidate = $staging + '.msix'
    & $MakeAppx pack /d $staging /p $candidate /no
    if ($LASTEXITCODE -ne 0) { throw 'MSIX pack failed.' }
    if ((Get-Item -LiteralPath $candidate).Length -gt 20000000) { throw 'MSIX exceeds 20 MB.' }
    [IO.File]::Move($candidate, $output)
    Write-Output "Unsigned MSIX for Store submission: $output"
} finally {
    if (Test-Path -LiteralPath ($staging + '.msix')) { Remove-Item -LiteralPath ($staging + '.msix') -Force }
    if (Test-Path -LiteralPath $staging) { Remove-Item -LiteralPath $staging -Recurse -Force }
}
