# Microsoft Store용 딤픽 로그인 자동 실행

## Windows 11에서의 동작

앱을 설치하거나 업데이트한 뒤 시작 메뉴에서 딤픽을 한 번 엽니다. MSIX의 로그인 작업은 첫 실행 후 사용할 수 있습니다. 로그인 시에는 네이티브 `DIMPIK.exe --background`만 실행됩니다. 편집 창은 시작 메뉴, 트레이 메뉴 또는 단축키로 열 수 있습니다.

Store판은 설정 → 일반에서 Windows의 `StartupTask` 상태를 조회합니다. Windows에서 사용자가 직접 껐으면 Windows 설정 → 앱 → 시작 프로그램에서 다시 켤 수 있습니다. 조직 정책으로 제어되거나 작업이 없으면 체크박스를 비활성화합니다. 업데이트와 설정 화면 조회는 사용자가 해제한 작업을 강제로 켜지 않습니다. 일반 EXE 설치판은 기존 Run 등록을 유지합니다.

## 이전 제출본을 이용한 MSIX 업데이트 빌드

Windows 11 x64, .NET SDK 10, Visual Studio C++ Build Tools 및 Windows SDK가 필요합니다. 저장소 루트의 Windows PowerShell에서 실행합니다. 이전 Store 제출에 사용한 암호화되지 않은 x64 MSIX 한 개를 입력합니다. 설치된 WindowsApps 폴더를 수정하지 않습니다.

```powershell
.\build-msix.ps1 -BaseMsix 'C:\packages\DIMPIK_1.0.14.0_x64.msix'
```

기본 출력은 `release\msix\DIMPIK_1.0.15.0_x64.msix`입니다. Store에서 별도 버전 체계를 사용 중이면 `-PackageVersion`에 기존보다 높은 네 자리 버전을 지정하세요. 마지막 자리는 0입니다. 빌드는 기존 제출본의 패키지 이름, 게시자, Application Id, 리소스 및 기존 트레이 TaskId를 유지합니다. 이전 제출본은 그대로 둡니다. 새 패키지는 서명 전 상태입니다. 로컬 설치 시험에는 신뢰된 테스트 서명이 필요합니다.

입력에는 네이티브 DIMPIK.exe를 가리키는 Application 한 개와 같은 폴더 아래 editor\DIMPIK.exe가 있어야 합니다. 루트와 VFS 경로를 지원합니다. 다른 시작 작업이 있거나 여러 개면 자동 변경하지 않습니다. 별도 패키징 도구로 새 버전의 파일을 준비했다면 패키징 직전 복사본에 다음 명령만 적용할 수도 있습니다.

```powershell
.\tools\Set-MsixTrayStartup.ps1 -Manifest 'C:\staging\AppxManifest.xml' -Version 1.0.15.0
```

## 확인 절차

1. `tools\Test-MsixTrayStartup.ps1`로 테스트용 매니페스트의 로그인 작업, 일반 실행 경로와 식별자 보존을 검사합니다. 설정 UI는 `dotnet run --project tests/DIMPIK.Smoke -c Release -- --startup-options-test`로 확인합니다.
2. 일반 EXE판이 실행되지 않은 테스트 계정에서 서명된 MSIX로 신규 설치와 구버전 업데이트를 각각 시험합니다. 앱을 한 번 열고 설정 → 일반의 자동 실행이 켜져 있는지 확인합니다.
3. Windows에서 로그아웃 후 다시 로그인하거나 재부팅합니다. 딤픽을 직접 실행하기 전에 Windows PowerShell에서 `.\tools\Test-MsixLogin.ps1`을 실행합니다. 패키지의 로그인 작업, 실행 경로, 실제 실행 인수, Explorer 아이콘 등록과 편집기 미실행을 검사합니다. 아이콘은 Windows의 숨겨진 아이콘 영역에 있을 수 있습니다.
4. 트레이에서 편집기가 열리는지 확인합니다. 자동 실행을 끄고 다시 로그인해 딤픽이 실행되지 않는지 확인합니다. Windows에서 시작 앱을 껐다면 딤픽 설정에서 해제 상태를 표시해야 합니다.

1.0.15 개발 중 Linux에서 편집기와 테스트 프로젝트를 빌드하고 테스트용 매니페스트를 검증했습니다. Windows SDK의 패키징, Store 배포와 실제 로그인 시험은 아직 완료하지 않았습니다.

[Microsoft StartupTask 동작](https://learn.microsoft.com/windows/uwp/api/windows.applicationmodel.startuptask) · [desktop:Extension 스키마](https://learn.microsoft.com/uwp/schemas/appxpackage/uapmanifestschema/element-desktop-extension)
