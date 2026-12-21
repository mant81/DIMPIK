#define AppVersion "1.0.14"
#ifdef InstallSmoke
  #define InstallId "{{DC29BD00-83DA-43E5-9AEC-C7C51837AB16}"
  #define RunValueName "DIMPIK-InstallSmoke"
#else
  #define InstallId "{{B1BF7543-3849-4CCB-B30D-9FB40127BC20}"
  #define RunValueName "DIMPIK"
#endif
[Setup]
AppId={#InstallId}
AppName=딤픽
AppVersion={#AppVersion}
UninstallDisplayName=딤픽 v{#AppVersion}
VersionInfoVersion={#AppVersion}
VersionInfoProductVersion={#AppVersion}
AppPublisher=AAStudio.kr
LicenseFile=..\LICENSE.txt
DefaultDirName={commonpf}\DIMPIK
UsePreviousAppDir=yes
DirExistsWarning=no
DefaultGroupName=딤픽
#ifdef InstallSmoke
PrivilegesRequired=lowest
#else
PrivilegesRequired=admin
#endif
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
#ifdef InstallSmoke
OutputDir=..\release\install-smoke-package
OutputBaseFilename=DIMPIK-Setup-Smoke
#else
OutputDir=..\release\setup
OutputBaseFilename=dimpik_inst_x64_{#AppVersion}
#endif
SetupIconFile=..\src\DIMPIK\Assets\DIMPIK.ico
UninstallDisplayIcon={app}\DIMPIK.exe
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
AppMutex=Local\DIMPIK.NativeTray,Local\DIMPIK.Editor,Local\ASnapdo.NativeTray,Local\ASnapdo.Editor
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "바탕 화면 바로가기 만들기"; Flags: unchecked
Name: "startup"; Description: "Windows 로그인 시 자동 실행 (트레이 대기)"

[Messages]
korean.WizardLicense=MIT 오픈소스 라이선스
korean.LicenseLabel=개인 · 기업 · 관공서 모두 무료로 사용할 수 있습니다.
korean.LicenseLabel3=제작사: AAStudio.kr. 아래 MIT 라이선스를 확인한 뒤 동의해 주세요.
english.WizardLicense=MIT Open Source License
english.LicenseLabel=Free for individuals, businesses and public institutions.
english.LicenseLabel3=Publisher: AAStudio.kr. Please read and accept the MIT License below.

[CustomMessages]
korean.FrameworkRequired=딤픽을 실행하려면 .NET Framework 4.8.1이 필요합니다. Windows 업데이트 또는 Microsoft에서 설치한 뒤 다시 시도하세요.
english.FrameworkRequired=DIMPIK requires .NET Framework 4.8.1. Install it from Windows Update or Microsoft and try again.

[Files]
Source: "..\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\release\app\DIMPIK.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\release\app\editor\*"; DestDir: "{app}\editor"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\딤픽"; Filename: "{app}\DIMPIK.exe"
Name: "{autodesktop}\딤픽"; Filename: "{app}\DIMPIK.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\DIMPIK.exe"; Parameters: "--background"; Flags: nowait runasoriginaluser skipifsilent

[Code]
function InitializeSetup(): Boolean;
var
  FrameworkRelease: Cardinal;
begin
  { Microsoft specifies 533320 as the minimum Release value for 4.8.1. }
  Result := RegQueryDWordValue(HKLM32, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full',
    'Release', FrameworkRelease) and (FrameworkRelease >= 533320);
  if not Result then
    SuppressibleMsgBox(CustomMessage('FrameworkRequired'), mbError, MB_OK, IDOK);
end;

function DirectoryAttributes(Path: String): Cardinal;
  external 'GetFileAttributesW@kernel32.dll stdcall';

procedure RemoveLegacyFile(Name: String);
var
  Path: String;
begin
  Path := ExpandConstant('{app}\editor\') + Name;
  if FileExists(Path) and not DeleteFile(Path) then
    Log('Unable to remove legacy runtime file: ' + Path);
end;

procedure RemoveLegacyRuntime();
var
  Editor: String;
begin
  Editor := ExpandConstant('{app}\editor');
  { Never follow directory junctions or remove arbitrary user files. }
  if (DirectoryAttributes(Editor) and $400) <> 0 then Exit;
  if not (FileExists(Editor + '\DIMPIK.runtimeconfig.json') and
          FileExists(Editor + '\DIMPIK.dll') and FileExists(Editor + '\coreclr.dll')) then Exit;
#include "LegacyRuntime.iss"
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  Warning: String;
begin
  if CurStep <> ssPostInstall then Exit;
  RemoveLegacyRuntime();
  if not WizardIsTaskSelected('startup') then Exit;
  if not ExecAsOriginalUser(ExpandConstant('{app}\DIMPIK.exe'),
#ifdef InstallSmoke
    '--enable-startup-test',
#else
    '--enable-startup',
#endif
    ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Warning := '자동 실행 등록 프로그램을 시작하지 못했습니다.'
  else if ResultCode = 10001 then
    Warning := 'Windows 설정 → 앱 → 시작 프로그램에서 DIMPIK를 켜 주세요.'
  else if ResultCode <> 0 then
    Warning := '로그인 자동 실행 등록에 실패했습니다. 딤픽 설정 → 일반에서 다시 시도하세요.'
  else begin
    Log('DIMPIK startup registration verified');
    Exit;
  end;
  Log(Format('DIMPIK startup: %s (%d)', [Warning, ResultCode]));
  SuppressibleMsgBox(Warning + ' (' + IntToStr(ResultCode) + ')', mbInformation, MB_OK, IDOK);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#RunValueName}');
end;
