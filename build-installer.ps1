param(
    [string]$Compiler = "$PSScriptRoot\tools\vendor\InnoSetup\ISCC.exe",
    [string]$CertificateThumbprint = $env:DIMPIK_SIGNING_THUMBPRINT,
    [string]$SignTool,
    [string]$TimestampUrl = 'http://timestamp.digicert.com',
    [switch]$MachineCertificateStore
)
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    if (-not (Test-Path -LiteralPath $Compiler)) { throw 'Inno Setup ISCC.exe is required. Pass -Compiler with its path.' }
    if ($CertificateThumbprint) {
        $CertificateThumbprint = $CertificateThumbprint -replace '\s', ''
        if ($CertificateThumbprint -notmatch '^[0-9a-fA-F]{40}$') { throw 'CertificateThumbprint must be a SHA-1 certificate thumbprint (40 hex characters).' }
        $store = if ($MachineCertificateStore) { 'LocalMachine' } else { 'CurrentUser' }
        $certificate = Get-Item -LiteralPath "Cert:\$store\My\$CertificateThumbprint"
        if (-not $certificate.HasPrivateKey -or $certificate.NotAfter -le (Get-Date) -or $certificate.NotBefore -gt (Get-Date)) {
            throw 'Signing requires a currently valid certificate with an accessible private key.'
        }
        if (-not ($certificate.EnhancedKeyUsageList | Where-Object { $_.ObjectId.Value -eq '1.3.6.1.5.5.7.3.3' })) {
            throw 'The certificate must have the Code Signing enhanced key usage.'
        }
        if (-not $SignTool) {
            $SignTool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\*\x64\signtool.exe" |
                Sort-Object { [version]$_.Directory.Parent.Name } -Descending |
                Select-Object -First 1 -ExpandProperty FullName
        }
        if (-not $SignTool -or -not (Test-Path -LiteralPath $SignTool)) { throw 'Install Windows SDK SignTool or pass -SignTool.' }
        function Sign-ReleaseFile([string]$Path) {
            $signArguments = @('sign', '/sha1', $CertificateThumbprint, '/s', 'My', '/fd', 'SHA256', '/tr', $TimestampUrl, '/td', 'SHA256')
            if ($MachineCertificateStore) { $signArguments += '/sm' }
            & $SignTool @signArguments $Path
            if ($LASTEXITCODE -ne 0) { throw "Code signing failed: $Path" }
            & $SignTool verify /pa /all /v $Path
            if ($LASTEXITCODE -ne 0) { throw "Signature verification failed: $Path" }
            $signature = Get-AuthenticodeSignature -LiteralPath $Path
            if ($signature.Status -ne 'Valid' -or -not $signature.TimeStamperCertificate) {
                throw "A valid timestamped signature is required: $Path"
            }
        }
    } else {
        Write-Warning 'Unsigned development build: public downloads may display a Microsoft Defender SmartScreen warning. Use -CertificateThumbprint for a signed release.'
    }
    & "$PSScriptRoot\build-exe.cmd"
    if ($LASTEXITCODE -ne 0) { throw 'Editor publish failed.' }
    if ($CertificateThumbprint) {
        foreach ($file in @('release\app\DIMPIK.exe', 'release\app\editor\DIMPIK.exe')) {
            Sign-ReleaseFile (Join-Path $PSScriptRoot $file)
        }
    }
    # A new dependency must never be deleted by the post-install migration.
    $editor = Join-Path $PSScriptRoot 'release\app\editor'
    $legacy = Get-Content -LiteralPath 'installer\LegacyRuntime.iss' -Raw
    foreach ($match in [regex]::Matches($legacy, "RemoveLegacyFile\('([^']+)'\)")) {
        $relative = $match.Groups[1].Value
        if (Test-Path -LiteralPath (Join-Path $editor $relative)) { throw "Cleanup would remove a current dependency: $relative" }
    }
    $payloadBytes = (Get-ChildItem -LiteralPath $editor -File -Recurse | Measure-Object Length -Sum).Sum
    $payloadBytes += (Get-ChildItem -LiteralPath 'release\app\langs' -Filter '*.ini' -File | Measure-Object Length -Sum).Sum
    $payloadBytes += (Get-Item -LiteralPath 'release\app\DIMPIK.exe').Length + (Get-Item -LiteralPath 'LICENSE.txt').Length
    if ($payloadBytes -gt 20000000) { throw "App payload exceeds 20 MB ($payloadBytes bytes)." }
    & $Compiler /Q installer/DIMPIK.iss
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
    $projectVersion = [string]([xml](Get-Content (Join-Path $PSScriptRoot 'src/DIMPIK/DIMPIK.csproj') -Raw)).Project.PropertyGroup.Version
    $installer = Join-Path $PSScriptRoot "release\setup\dimpik_inst_x64_$projectVersion.exe"
    if ($CertificateThumbprint) { Sign-ReleaseFile $installer }
    $downloadBytes = (Get-Item -LiteralPath $installer).Length
    if ($downloadBytes -gt 20000000) { throw "Installer exceeds 20 MB ($downloadBytes bytes)." }
    Write-Output "Setup: $downloadBytes bytes. App payload before installation: $payloadBytes bytes."
} finally { Pop-Location }
