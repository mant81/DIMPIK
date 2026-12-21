# DIMPIK

## 1.0.15 개발판 · Microsoft Store 로그인 자동 실행

Store판은 처음 한 번 앱을 연 뒤 Windows 로그인 시 트레이에서 대기합니다. 시작 메뉴로 딤픽을 열면 편집 창이 표시됩니다. 자동 실행은 설정 → 일반에서 변경할 수 있습니다. [MSIX 업데이트 빌드와 로그인 확인](docs/00_project/MSIX_STARTUP.md)

## 1.0.14 (2026-12-21) · .NET Framework 4.8.1

[Windows x64 설치 파일 다운로드](https://github.com/mant81/DIMPIK/releases/download/v1.0.14/dimpik_inst_x64_1.0.14.exe)

설치할 때 한국어와 영어 중 하나를 선택하세요. 설정 → 일반에서 언어를 바꾸면 즉시 반영됩니다. 상단 설정 버튼 오른쪽의 도움말에서 라이선스와 Microsoft Store 정보를 확인할 수 있습니다.

Windows 11 x64 22H2 이상에서는 기본 탑재된 .NET Framework 4.8.1로 편집기를 실행합니다. 다른 지원 Windows 환경에서는 [Microsoft .NET Framework 4.8.1](https://dotnet.microsoft.com/download/dotnet-framework/net481)을 먼저 설치해야 합니다. 설치 프로그램은 필수 버전을 확인하며 추가 런타임을 다운로드하지 않습니다.

설치 EXE와 설치 직후 프로그램 폴더의 목표는 각각 20,000,000바이트 이하입니다. 기존 1.0.11~1.0.13의 자체 포함 런타임은 업데이트 시 정리합니다. [측정 결과와 Windows 검증 절차](docs/00_project/RELEASE_1.0.14.md)를 참고하세요. 아래 최신 다운로드는 공개 릴리즈를 가리킵니다.

## 1.0.13 (2026-12-16)

Windows 로그인 자동 실행 등록을 확인하고 Windows에서 시작 앱을 끈 경우 안내합니다. 시작 시 트레이 아이콘 등록에 실패하면 다시 시도합니다.

## 1.0.12 (2026-12-15)

배율이 다른 모니터 사이를 이동할 때 최대화 영역과 캡처 이미지 중앙 정렬을 수정했습니다.

## 1.0.11 검증 (2026-11-18)

DPI 배율을 반영한 실제 실행 화면을 [화면 캡처](docs/02_screen/screenshots/dimpik-v1.0.10-actual-2026-11-18.png)에 추가했습니다. 빌드와 설치 파일 결과는 [1.0.11 검증 기록](docs/00_project/RELEASE_1.0.11.md)을 참고하세요.

## 1.0.10 검증 (2026-11-18)

이미지 hover 선택 핸들과 크기 조절, 캡처 전체 닫기 및 프로그램 끝내기를 추가했습니다. 캔버스 기준 픽셀 효과 처리를 수정했습니다. 빌드, 기능 스모크, 보안·세션 검사와 설치/제거 검증은 통과했습니다. 상주 메모리 검사는 기존 DIMPIK 트레이 인스턴스와 충돌해 시작하지 못했습니다. 설치 파일은 서명되지 않았습니다. 상세 결과와 SHA-256은 [1.0.10 검증 기록](docs/00_project/RELEASE_1.0.10.md)을 참고하세요.

## 1.0.9 검증 (2026-11-18)

캔버스와 캡처 이미지 영역을 분리했습니다. 이미지 선택 시 도형과 같은 크기 조절 핸들이 나타나고, 이미지 이동과 캔버스 밖으로의 크기 확장을 지원합니다. 격자는 이미지 바깥에만 그립니다. 빌드, 기능·UI·보안 검사와 설치/제거 스모크는 통과했습니다. 대기 메모리는 10,088,448 bytes로 10 MB 목표를 초과했고, 설치 파일은 서명되지 않았습니다. [1.0.9 검증 기록](docs/00_project/RELEASE_1.0.9.md)

[최신 설치 파일 다운로드](https://github.com/mant81/DIMPIK/releases/latest) · [릴리즈 이력](CHANGELOG.md)

DIMPIK은 Windows용 화면 캡처 및 주석 편집기입니다. 편집기는 WinForms를 사용하고 트레이는 네이티브 Win32로 동작합니다.

기존 캡처 편집기를 DIMPIK 브랜드와 새 UI 셸로 전환했습니다. C# WinForms 캡처·편집 엔진은 유지하고 상단/좌측 도구 배치, 도구 옵션 flyout, DIMPIK 로고와 탭 중심 레이아웃을 적용했습니다. 이전 버전의 Windows 검증 결과는 각 버전 기록에 있습니다.

## 1.0.8 검증 (2026-11-16)

모니터 해상도와 배율 변경 뒤 캔버스·창 버튼·하단 상태 표시줄을 다시 배치하고, 밝은 배경에서 창 외곽을 구분할 테두리와 Windows 그림자를 적용했습니다. Release 빌드, 전체 기능·UI·보안 스모크, 네이티브 경로 보안, 암호화 세션 생명주기 및 설치 패키지 빌드는 통과했습니다. 상주 메모리 검사는 10,076,160 bytes로 10,000,000 bytes 기준을 넘었습니다. 실제 다중 모니터 DPI 전환과 설치·제거 UI는 수동 확인하지 않았으며, 설치 파일은 코드 서명되지 않았습니다. 상세 결과는 [1.0.8 검증 기록](docs/00_project/RELEASE_1.0.8.md)을 참고하세요.

## 빌드

.NET 10 SDK `10.0.403`이 필요합니다. SDK는 C# 컴파일과 NuGet 복원에 사용합니다. 실행 대상은 net481 x64입니다. 4.8.1 참조 어셈블리가 없는 빌드 환경에서는 첫 빌드 시 NuGet으로 복원합니다.

[Windows x64용 .NET SDK 10.0.403 다운로드](https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.403/dotnet-sdk-10.0.403-win-x64.exe)

```powershell
dotnet build src/DIMPIK/DIMPIK.csproj -c Release
.\build-exe.cmd
powershell -NoProfile -ExecutionPolicy Bypass -File build-installer.ps1
```

개발판 설치 파일은 `release\setup\dimpik_inst_x64_1.0.15.exe`입니다. Visual Studio C++ Build Tools와 Inno Setup 6 컴파일러가 필요합니다. Inno Setup 경로가 다르면 `build-installer.ps1 -Compiler "ISCC.exe의 전체 경로"`로 지정합니다.

설치형은 `DIMPIK.exe`(네이티브 트레이 상주부)와 `editor\DIMPIK.exe` 및 설정 파일·필수 라이브러리를 분리합니다. .NET 10 런타임은 포함하지 않습니다. `release\app\DIMPIK.exe` 하나만 배포하지 말고 설치 파일을 전달하세요. PDB는 설치 대상에서 제외됩니다. 기본 설치 폴더는 C:\Program Files\DIMPIK이며 설치할 때 관리자 권한이 필요합니다. 자동 실행은 원래 설치를 시작한 사용자 권한으로 등록합니다.
업데이트는 설치 파일을 기존 프로그램에 덮어 설치하며, 기존 설치 폴더를 기본 경로로 사용합니다. 업데이트 전 실행 중인 DIMPIK을 종료하세요. 사용자 설정은 설치 폴더 밖에 있어 유지됩니다.

배포 시 버전과 `CHANGELOG.md`를 갱신하고 설치 파일을 빌드한 뒤 소스를 커밋·푸시합니다. 이후 아래 명령으로 GitHub Release를 만듭니다. 현재 변경 이력과 GitHub 자동 릴리즈 노트가 포함되며, 설치 파일 업로드 검증 후 공개됩니다. 인증은 `GH_TOKEN`/`GITHUB_TOKEN` 또는 Git 자격 증명 관리자를 사용합니다.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File publish-release.ps1
```

일반 EXE 설치 시 또는 **설정 → 일반 → Windows 로그인 시 자동 실행**에서 로그인 자동 실행을 켤 수 있습니다. 설치 화면에서는 기본 체크 상태이며 사용자가 해제할 수 있습니다. 자동 실행은 트레이에서 조용히 시작합니다.

트레이 대기 시 .NET 편집기를 종료하여 네이티브 프로세스 하나만 유지합니다. 창 X로 닫으면 탭·이미지·주석·Undo·배율·스크롤을 `%LOCALAPPDATA%\DIMPIK\session.json`에 저장하고, 같은 트레이 실행 중 편집기를 다시 열면 복원합니다. DIMPIK를 완전히 종료하거나 재시작하면 이전 세션을 삭제하고 탭을 없이 시작합니다. 트레이 종료는 저장 확인 없이 세션을 버립니다. 세션 보관 실패 시 편집 창이 유지됩니다.

메모리 검증: `powershell -NoProfile -ExecutionPolicy Bypass -File tools/Test-Resident.ps1`. 현재 Windows 환경에서 대기 상태 합계 작업 집합 8.24~8.41MiB, 전용 커밋 1.47MiB를 측정했습니다. 검증은 프로세스가 하나인지, 작업 집합과 전용 커밋이 각각 10,000,000바이트 미만인지 확인합니다. 캡처·편집 중 메모리는 이 제한 대상이 아닙니다. 상세 검증은 [설치 검사 결과](docs/10_test/INSTALLER_TEST_RESULTS.md)를 참고하세요.

앱 아이콘은 `src/DIMPIK/Assets/DIMPIK.ico`에 포함되어 실행 파일, 창 제목, 작업 표시줄과 트레이에 사용됩니다. 헤더의 독자 벡터 마크에서 다시 만들려면 `dotnet run --project tools/DIMPIK.IconBuilder/DIMPIK.IconBuilder.csproj -c Release`를 실행합니다.

## 추가된 기반

- 로고 헤더, 상단 명령줄, 반응형 도구줄, 도구 옵션 flyout, 독립 탭과 캔버스, 하단 상태/배율
- 영역 캡처 및 마우스가 있는 모니터 전체 캡처
- 영역 선택 시 십자·경계 가이드, 가로×세로 픽셀/좌표, 커서 주변 확대와 색상값 표시. Shift 정사각형, Esc/우클릭 취소. 선택 시작 시 화면을 고정하며 결과에는 가이드가 포함되지 않음
- 전역 단축키 설정/충돌 안내, 조용한 트레이 이동
- PNG 저장, 합성 이미지 복사, 탭별 주석 및 Undo
- 화살표·사각형·텍스트·번호·형광펜, 선택·이동·여덟 방향 핸들 크기 변경·삭제
- 캔버스에서 텍스트 입력, 더블클릭 수정, 여러 줄·글자 크기·굵게. Ctrl+Enter 확정 / Esc 취소
- 사각형 채우기·점선, Shift 드래그 정사각형, 드래그 방향을 따르는 화살표, 원형 번호
- 객체 복제(Ctrl+D), 선택 클릭은 Undo 이력에 추가하지 않음
- 번호 도구로 연속 클릭하면 1, 2, 3 순서로 추가. 기존 번호는 더블클릭해 1~9999로 수정(Enter 확정 / Esc 취소). Esc로 선택 도구 복귀
- 우측 상단 옵션에서 영역/전체 화면 단축키와 새 캡처 기본 동작 지정. 새 캡처를 오른쪽 클릭하면 이번 캡처 방식을 별도로 선택
- 캡처 단축키는 조합 키와 기본 키 선택 상자로 지정합니다. 선택 즉시 Windows 등록 가능 여부를 확인하며, 두 단축키 중복·등록 불가 시 저장을 막습니다. `다시 확인`으로 재검사하고 저장 직전에도 다시 확인합니다.
- 앱 내부 주석 복사와 다른 크기 이미지로 비례 붙여넣기
- Ctrl+휠 확대, Ctrl+0 맞춤, 스크롤 탐색
- 새 캡처와 이미지 열기는 기본 100% 배율. 큰 이미지는 스크롤로 탐색하며, 필요할 때 맞춤 버튼 또는 Ctrl+0 사용

설정과 세션은 `%LOCALAPPDATA%\DIMPIK`에 저장합니다. 처음 실행할 때 기존 ASnapdo 또는 ACapdo의 `settings.json`과 암호화된 `session.json`을 새 폴더로 복사합니다. 원본은 삭제하거나 변경하지 않습니다. 저장 전 `.bak` 백업을 만듭니다.

**모자이크·블러:** 도구를 선택하고 캔버스에서 영역을 드래그합니다. 미리보기를 보며 강도를 조절한 뒤 Enter 또는 적용 버튼으로 확정하고, Esc로 취소합니다. Ctrl+Z로 적용을 되돌릴 수 있습니다. 효과는 주석을 포함한 합성 영역에 적용되며 PNG 저장과 이미지 복사에 반영됩니다.

**선택형 갤러리:** 설정 → 일반 → **하단 캡처 갤러리 표시**를 켜면 현재 열린 캡처의 썸네일이 하단에 표시됩니다. 클릭하면 해당 탭으로 이동합니다. 기본값은 숨김입니다.

실제 검증 결과 및 제한은 [docs/TEST_RESULTS.md](docs/TEST_RESULTS.md)를 참고하세요. 제품 기준은 PRODUCT_SPEC.md입니다.

창 우측 상단의 **설정 | 도움말**에서 설정과 도움말을 엽니다. 설정은 **캡처 / 단축키 / 저장 / 일반** 탭으로 나누며 하단 **변경 저장**으로 적용합니다. 설정 창이 열려 있는 동안 캡처 단축키는 실행되지 않습니다. 도움말은 라이선스 정책, 주요 기능, 현재 버전과 수동 업데이트 안내를 제공합니다. 개인·기업·관공서 모두 무료로 사용할 수 있으며 제작사는 AAStudio.kr입니다. MIT 오픈소스 라이선스 원문은 LICENSE.txt에 있고 설치 화면과 도움말에도 동일하게 표시합니다. 제품의 한글명은 **딤픽**이며 표어는 **Capture · Edit · Share**입니다.
# 캡처 영역을 다른 탭에 붙여넣기

캡처 탭의 위쪽·왼쪽 줄자에서 이미지 기준 픽셀 좌표를 확인할 수 있습니다. 눈금은 확대·축소와 스크롤을 따라가며 저장·복사 이미지에는 포함되지 않습니다.

창의 X는 캡처 탭을 유지한 채 트레이로 이동합니다. 트레이 메뉴의 **종료**는 저장 확인 없이 종료합니다.
**옵션 → 캡처 원본 자동 저장 (PNG)**을 켜고 **폴더 선택**으로 저장 경로를 등록할 수 있습니다. 캡처 직후 원본을 저장하며, 편집 결과는 Ctrl+S로 별도 저장합니다. 같은 파일명이 있으면 숫자 접미사를 붙입니다.

1. 상단 **이미지 영역 → 영역 선택**을 누르고 복사할 범위를 드래그합니다.
2. **영역 복사**, Enter 또는 Ctrl+Alt+C로 복사합니다.
3. 대상 캡처 탭으로 이동해 **붙여넣기** 또는 Ctrl+V를 누릅니다.

붙여넣은 이미지는 이동·크기 조절·삭제할 수 있고 Ctrl+Z로 취소할 수 있습니다. 대상 이미지보다 크면 비율을 유지해 축소됩니다. Ctrl+C는 기존처럼 전체 편집 이미지를 복사합니다.


## Windows code signing

See [code signing and SmartScreen](docs/CODE_SIGNING.md) for signed release builds. Use build-installer.ps1 -CertificateThumbprint with a trusted code signing certificate. Unsigned builds may display a SmartScreen warning.

설치 완료 시 실행 선택 체크박스 없이 원래 사용자 권한으로 DIMPIK를 트레이에서 자동 실행합니다. 편집 창은 열지 않습니다. 무인 설치에서는 실행하지 않습니다. Windows 로그인 시 자동 실행은 별도의 선택 설정으로 유지합니다.

보안 점검 및 제한은 [보안 검토](docs/09_security/SECURITY_REVIEW.md)를 참고하세요. 창 X로 보관한 세션의 원본·주석·실행 취소 이력은 현재 Windows 사용자 계정의 DPAPI로 암호화합니다. 기존 평문 세션은 검증 후 자동 변환하며 같은 계정 권한의 프로그램까지 차단하지는 못합니다. 세션 파일은 다른 계정/PC에서 복원되지 않을 수 있으므로 공유하지 마세요. 트레이 종료 시 파일을 삭제하지만 보안 삭제를 보장하지 않습니다.

세션은 128MiB·128개 탭·문서별 Undo/Redo 각각 최대 256개와 주석 2,048개를 지원합니다. 이미지 파일은 64MiB·6,400만 픽셀·한 변 32,768픽셀까지 허용하며 PNG/JPEG/BMP 헤더를 디코딩 전에 검사합니다. 제한 초과 시 오류를 안내하고 기존 편집 상태를 유지합니다. 보안 회귀 검사는 `dotnet run --project tests/DIMPIK.Smoke -c Release -- --security-test`, 실제 암호화 세션 생명주기 검사는 `powershell -NoProfile -ExecutionPolicy Bypass -File tools/Test-SessionLifecycle.ps1`입니다. 대기 메모리는 현재 약 11MB로 기존 목표인 10MB를 초과합니다.

## 오픈소스 라이선스

DIMPIK의 소스 코드와 문서는 [MIT License](LICENSE.txt)로 제공합니다.
개인·기업·공공기관에서 무료로 사용하고 수정·재배포·상업적으로 이용할 수 있습니다.
복제본이나 소프트웨어의 상당 부분에는 저작권 표시와 MIT 라이선스 고지를 포함해야 합니다.
제3자 구성 요소에는 각 구성 요소의 라이선스가 적용됩니다.
기존에 배포된 설치 파일은 변경하지 않으며, 새 라이선스 원문은 이후 빌드부터 포함됩니다.

## Code signing policy

SignPath Foundation 무료 코드 서명 신청을 준비 중이며, 아직 승인 또는 서명 서비스를 제공받지 않았습니다.
신청 조건과 서명 대상·검증 절차는 [코드 서명 정책](docs/CODE_SIGNING.md#signpath-foundation)을 참고하세요.
