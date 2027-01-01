@echo off
setlocal

set "ROOT=%~dp0.."
set "PUBLISH_DIR=%ROOT%\obj\installer\publish"
set "ISCC="

for /f "delims=" %%I in ('where ISCC.exe 2^>nul') do if not defined ISCC set "ISCC=%%I"
if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LOCALAPPDATA%\Programs\Inno Setup 6\ISCC.exe"

if not defined ISCC (
    echo Inno Setup 6 was not found. Install it with:
    echo   winget install --exact --id JRSoftware.InnoSetup
    exit /b 1
)

dotnet publish "%ROOT%\PopQuiz.csproj" -c Release -r win-x64 --self-contained true -o "%PUBLISH_DIR%"
if errorlevel 1 exit /b %errorlevel%

pushd "%~dp0"
"%ISCC%" "%~dp0PopQuiz.iss"
if errorlevel 1 goto :compiler_failed
popd

echo Installer created at: "%~dp0output\PopQuiz-Setup.exe"
exit /b 0

:compiler_failed
set "BUILD_RESULT=%errorlevel%"
popd
exit /b %BUILD_RESULT%
