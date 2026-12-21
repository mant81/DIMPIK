# Update only a staging copy of the Store manifest. Return the native launcher path.
param(
    [Parameter(Mandatory)][string]$Manifest,
    [Parameter(Mandatory)][version]$Version
)
$ErrorActionPreference = 'Stop'
$xml = New-Object System.Xml.XmlDocument
$xml.XmlResolver = $null
$xml.Load((Resolve-Path -LiteralPath $Manifest).Path)
$package = $xml.DocumentElement
$foundation = 'http://schemas.microsoft.com/appx/manifest/foundation/windows10'
$desktop = 'http://schemas.microsoft.com/appx/manifest/desktop/windows10'
$uap10 = 'http://schemas.microsoft.com/appx/manifest/uap/windows10/10'
if ($package.NamespaceURI -ne $foundation -or $package.Identity.ProcessorArchitecture -ne 'x64') {
    throw 'Expected the existing x64 desktop MSIX manifest.'
}
if ($Version.Revision -ne 0 -or $Version -lt [version]$package.Identity.Version) {
    throw 'Use a Store package version >= the source version with revision 0.'
}
$apps = @($package.Applications.Application)
if ($apps.Count -ne 1) { throw 'Expected one DIMPIK application in the package.' }
$app = $apps[0]
$launcher = $app.GetAttribute('Executable').Replace('/', '\')
if ($launcher -notmatch '^(?:[^\\:]+\\)*DIMPIK\.exe$' -or
    $launcher -match '(^|\\)(\.\.?|editor)\\' -or $launcher -match '[<>|*?"]') {
    throw 'The application must point to the native DIMPIK.exe, not the editor or a wrapper.'
}
$existing = $package.SelectNodes(".//*[@Category='windows.startupTask']")
if ($existing.Count -gt 1) { throw 'Multiple startup tasks found. Cannot identify the DIMPIK tray task.' }
$taskId = 'DIMPIKTray'
if ($existing.Count -eq 1) {
    $old = $existing[0]
    $target = $old.GetAttribute('Executable').Replace('/', '\')
    if ($old.ParentNode.ParentNode -ne $app -or ($target -and $target -ne $launcher) -or
        -not $old.StartupTask.TaskId) { throw 'Refusing to replace an unrelated startup task.' }
    # Retain Windows' association with the user's choice on upgrade.
    $taskId = $old.StartupTask.TaskId
}

$ignore = @($package.GetAttribute('IgnorableNamespaces') -split '\s+' | Where-Object { $_ })
foreach ($pair in @(@('desktop', $desktop), @('uap10', $uap10))) {
    $prefix, $uri = $pair
    $declared = $package.GetNamespaceOfPrefix($prefix)
    if ($declared -and $declared -ne $uri) { throw "Conflicting manifest prefix: $prefix" }
    $package.SetAttribute("xmlns:$prefix", $uri)
    if ($ignore -cnotcontains $prefix) { $ignore += $prefix }
}
$package.SetAttribute('IgnorableNamespaces', ($ignore -join ' '))
$extensions = $app.SelectSingleNode("./*[local-name()='Extensions' and namespace-uri()='$foundation']")
if (-not $extensions) {
    $extensions = $xml.CreateElement('Extensions', $foundation)
    [void]$app.AppendChild($extensions)
}
$extension = $xml.CreateElement('desktop', 'Extension', $desktop)
$extension.SetAttribute('Category', 'windows.startupTask')
$extension.SetAttribute('Executable', $launcher)
$extension.SetAttribute('EntryPoint', 'Windows.FullTrustApplication')
$parameters = $xml.CreateAttribute('uap10', 'Parameters', $uap10)
$parameters.Value = '--background'
[void]$extension.Attributes.Append($parameters)
$task = $xml.CreateElement('desktop', 'StartupTask', $desktop)
$task.SetAttribute('TaskId', $taskId)
$task.SetAttribute('Enabled', 'true')
$task.SetAttribute('DisplayName', 'DIMPIK')
[void]$extension.AppendChild($task)
if ($existing.Count) { [void]$extensions.ReplaceChild($extension, $old) }
else { [void]$extensions.AppendChild($extension) }
$package.Identity.SetAttribute('Version', $Version.ToString())
$xml.Save((Resolve-Path -LiteralPath $Manifest).Path)
$launcher
