@echo off
setlocal
pushd "%~dp0" || exit /b 1
call build-native.cmd
if errorlevel 1 goto failed
if not exist "release\app\langs" mkdir "release\app\langs"
copy /Y "langs\*.ini" "release\app\langs\" >nul
if errorlevel 1 goto failed
rem Publish to a fresh directory so a prior self-contained build cannot leak into setup.
if exist "release\editor-staging" rmdir /s /q "release\editor-staging"
if exist "release\editor-staging" goto failed
dotnet publish src\DIMPIK\DIMPIK.csproj -c Release -f net481 -p:CopyOutputSymbolsToPublishDirectory=false -o release\editor-staging
if errorlevel 1 goto failed
if not exist "release\editor-staging\DIMPIK.exe.config" goto failed
if exist "release\app\editor" rmdir /s /q "release\app\editor"
if exist "release\app\editor" goto failed
move "release\editor-staging" "release\app\editor" >nul
if errorlevel 1 goto failed
popd
exit /b 0

:failed
popd
exit /b 1
