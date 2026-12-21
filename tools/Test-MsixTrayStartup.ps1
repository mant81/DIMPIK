# Does not install anything, read the registry, or change the user's startup preferences.
$ErrorActionPreference = 'Stop'
$patch = Join-Path $PSScriptRoot 'Set-MsixTrayStartup.ps1'
$file = [IO.Path]::GetTempFileName()
$fixture = @'
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10" IgnorableNamespaces="uap">
  <Identity Name="Test.DIMPIK" Publisher="CN=Test" Version="1.0.14.0" ProcessorArchitecture="x64"/>
  <Applications>
    <Application Id="KeepApp" Executable="DIMPIK.exe" EntryPoint="Windows.FullTrustApplication">
      <uap:VisualElements DisplayName="Test"/>
    </Application>
  </Applications>
</Package>
'@
function Test-InvalidManifest([string]$content) {
    [IO.File]::WriteAllText($file, $content)
    try { $null = & $patch -Manifest $file -Version '1.0.15.0' }
    catch {
        if ([IO.File]::ReadAllText($file) -ne $content) { throw 'Modified an invalid manifest.' }
        return
    }
    throw 'Unsafe or ambiguous manifest accepted.'
}
try {
    foreach ($path in 'DIMPIK.exe', 'VFS\ProgramFilesX64\DIMPIK\DIMPIK.exe') {
        $inputXml = $fixture.Replace('DIMPIK.exe', $path)
        if ($path -eq 'DIMPIK.exe') { $inputXml = $inputXml.Replace('</Application>', '<Extensions/></Application>') }
        [IO.File]::WriteAllText($file, $inputXml)
        foreach ($id in 'DIMPIKTray','PreviousTask') {
            $result = & $patch -Manifest $file -Version '1.0.15.0'
            $doc = [xml][IO.File]::ReadAllText($file)
            $app = $doc.Package.Applications.Application
            $tasks = $doc.SelectNodes("//*[@Category='windows.startupTask']")
            $task = $tasks[0]
            if ($result -ne $path -or $tasks.Count -ne 1 -or $task.Executable -ne $path -or
                $app.SelectNodes("./*[local-name()='Extensions']").Count -ne 1 -or
                $task.EntryPoint -ne 'Windows.FullTrustApplication' -or
                $task.NamespaceURI -ne 'http://schemas.microsoft.com/appx/manifest/desktop/windows10' -or
                $task.StartupTask.TaskId -ne $id -or $task.StartupTask.Enabled -ne 'true' -or
                $task.GetAttribute('Parameters', 'http://schemas.microsoft.com/appx/manifest/uap/windows10/10') -cne '--background') {
                throw "Wrong tray activation for $path"
            }
            if ($doc.Package.Identity.Version -ne '1.0.15.0' -or $doc.Package.Identity.Name -ne 'Test.DIMPIK' -or
                $doc.Package.Identity.Publisher -ne 'CN=Test' -or $app.Id -ne 'KeepApp' -or
                $app.Executable -ne $path -or $app.Parameters -or $app.VisualElements.DisplayName -ne 'Test') {
                throw 'Store identity or normal foreground launch changed.'
            }
            $task.StartupTask.SetAttribute('TaskId', 'PreviousTask')
            $doc.Save($file)
        }
    }
    $task.SetAttribute('Executable', 'other.exe')
    Test-InvalidManifest $doc.OuterXml
    [void]$task.ParentNode.AppendChild($task.CloneNode($true))
    Test-InvalidManifest $doc.OuterXml
    Test-InvalidManifest ($fixture.Replace('DIMPIK.exe', 'editor\DIMPIK.exe'))
    Test-InvalidManifest ($fixture.Replace('DIMPIK.exe', '..\DIMPIK.exe'))
    Test-InvalidManifest ($fixture.Replace('1.0.14.0', '1.0.16.0'))
    Write-Output 'PASS: root/VFS launcher, sign-in only, identity and task ID retained, invalid inputs rejected.'
} finally { [IO.File]::Delete($file) }
