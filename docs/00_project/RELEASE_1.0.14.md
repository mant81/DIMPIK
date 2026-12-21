# DIMPIK 1.0.14 개발판 검증 기록

## Windows 11 x64 경량화

기존 Win32 트레이와 WinForms UI를 유지하고 편집기를 .NET Framework 4.8.1로 전환했다. Windows 11 22H2 이상은 4.8.1을 기본 제공한다. 설치 파일은 레지스트리의 Release 값이 533320 미만이거나 확인되지 않으면 안내 후 설치를 중단한다. 런타임을 별도로 다운로드하지 않는다.

| 편집기 폴더 (PDB 제외) | 파일 수 | 파일 크기 합계 |
| --- | ---: | ---: |
| 1.0.11, .NET 10 자체 포함 | 222 | 115,339,626바이트 |
| 1.0.13, .NET 10 자체 포함 | 222 | 115,341,162바이트 |
| 1.0.14, .NET Framework 4.8.1 | 11 | 1,828,258바이트 |

Linux의 .NET SDK 10.0.403으로 이전 버전과 새 버전을 Windows x64 대상으로 빌드했다. 새 편집기 파일들을 경로순으로 묶어 LZMA2 preset 6으로 압축한 비교값은 469,453바이트다. 표와 압축 비교값은 트레이, 설치·제거 프로그램, 서명, 사용자 데이터를 제외한다. 전체 설치 파일과 설치 직후 용량은 Windows에서 별도로 측정해야 한다.

## 확인한 항목

- 편집기와 스모크 테스트의 Release 빌드가 경고 0건, 오류 0건으로 통과했다. 편집기 게시 결과에서 x64 GUI 실행 파일과 아이콘·라이선스 리소스, 종속 DLL 버전, 4.8.1 및 PerMonitorV2 설정을 확인했다.
- Linux에서 공통 코드를 별도로 실행해 절대 경로 판정, 부분 읽기와 파일 잘림, 버퍼 초기화, 파일 교체 실패 시 원본 보존, 숫자 범위와 캡처 이름 충돌을 검사했다. PowerShell 빌드·설치 테스트 스크립트는 구문을 검사했다.
- 1.0.11과 1.0.13의 게시 폴더를 각각 새 폴더와 비교했다. 두 버전 모두 차집합 213개가 `installer/LegacyRuntime.iss`의 정리 목록과 일치했다. 이 목록에는 새로 배포하는 DLL이 없다. 이전 편집기의 런타임 설정 파일, DIMPIK.dll, coreclr.dll이 모두 있을 때만 설치 후 정리한다. 다른 파일과 사용자 설정 폴더는 정리 대상에서 제외한다.

## 마지막 캡처 탭을 닫은 뒤의 시작 화면

시작 화면이 다시 표시될 때 현재 작업 영역을 기준으로 제목, 안내 문구, 버튼 세 개를 가운데 배치한다. 이전에 배율이 적용된 좌표를 다시 사용하지 않는다. 표시 전환, 창 크기 변경, 모니터 배율 변경 시 배치를 다시 계산한다.

Linux에서 게시된 편집기의 배치 계산을 호출해 100%, 125%, 150%, 200%에서 24개 검사를 통과했다. 150%에서 첨부 화면의 작업 영역 2048×882픽셀에 대한 중앙 좌표는 작업 영역 기준 (1024, 441)이다. 실제 Windows의 표시 전환은 아래 스모크 테스트로 확인한다.

## 최대화와 제목 표시줄

최대화할 때 현재 모니터의 작업 영역을 기준으로 크기와 위치를 정한다. Windows의 최대화 위치에는 모니터 내부 좌표를 사용하고, 배율이나 해상도 변경 뒤에는 화면 좌표로 창 위치를 보정한다. 최소화·최대화·닫기는 제목 표시줄 오른쪽에 고정하며 크기 조절 입력 처리에서 제외한다.

Linux에서 게시한 EXE의 계산 코드를 호출했다. 가로·세로 해상도 15종, 배율 8종(100~300%), 모니터 원점 4곳, 작업 표시줄 배치 5종의 2,400개 조합에서 창 경계와 버튼 너비 계산을 확인했다. Windows용 `--window-layout-test`는 연결된 모니터마다 최대화 경계, 마지막 탭 닫기, 버튼 위치와 클릭 대상, 복원·최소화·트레이 숨김을 검사한다. 실제 Windows에서의 실행은 아직 확인하지 않았다.

## Windows에서 남은 검증

Visual Studio C++ Build Tools, Windows SDK와 Inno Setup 6이 있는 Windows 11 x64에서 실행한다. 기존 DIMPIK을 종료하고 저장소 루트에서 실행한다.

```powershell
dotnet build tests/DIMPIK.Smoke/DIMPIK.Smoke.csproj -c Release
dotnet run --project tests/DIMPIK.Smoke -c Release --no-build
dotnet run --project tests/DIMPIK.Smoke -c Release --no-build -- --welcome-layout-test
dotnet run --project tests/DIMPIK.Smoke -c Release --no-build -- --window-layout-test
dotnet run --project tests/DIMPIK.Smoke -c Release --no-build -- --security-test
dotnet run --project tests/DIMPIK.Smoke -c Release --no-build -- --capture-startup-test
.\build-installer.ps1
.\tools\vendor\InnoSetup\ISCC.exe /DInstallSmoke installer\DIMPIK.iss
.\tools\Test-Installer.ps1
.\tools\Test-SessionLifecycle.ps1
.\tools\Test-Resident.ps1
```

- 설치 테스트는 별도 AppId와 경로를 사용한다. 첫 설치 후 구형 파일 일부와 무관한 파일을 추가해 재설치한다. 구형 파일 제거, 무관한 파일 보존, 로그인 자동 실행, 제거를 확인하며 설치 파일과 설치 폴더가 각각 20,000,000바이트를 넘으면 실패한다.
- 실제 서명본은 별도 Windows 환경에서 신규 설치와 1.0.11 및 1.0.13에서의 업데이트를 각각 검사한다. 추가 다운로드 없이 설치되는지, 제거 프로그램까지 포함한 설치 폴더가 목표 이내인지, 설정과 세션 복원이 정상인지 확인한다.
- 100~200% 배율 및 다중 모니터 이동, 영역·전체 캡처, 클립보드, 다중 탭, 주석과 Undo, 설정 대화상자를 실기 확인한다. 트레이 대기 메모리 10MB 기준도 별개로 검증한다.
- Windows 실행, Inno Setup 컴파일, 설치·제거, 서명과 공개 배포는 이번 Linux 검증에 포함되지 않았다.
