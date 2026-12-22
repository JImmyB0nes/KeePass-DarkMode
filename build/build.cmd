@echo off
setlocal
cd /d "%~dp0"

rem --- Find MSBuild: PATH, Visual Studio (vswhere), Rider
set "MSBUILD="
for /f "delims=" %%i in ('where msbuild.exe 2^>nul') do if not defined MSBUILD set "MSBUILD=%%i"

set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not defined MSBUILD if exist "%VSWHERE%" (
    for /f "usebackq delims=" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.Component.MSBuild -find MSBuild\**\Bin\MSBuild.exe`) do if not defined MSBUILD set "MSBUILD=%%i"
)

set "RIDER=%LOCALAPPDATA%\Programs\Rider\tools\MSBuild\Current\Bin\amd64\MSBuild.exe"
if not defined MSBUILD if exist "%RIDER%" set "MSBUILD=%RIDER%"

if not defined MSBUILD (
    echo ERROR: MSBuild not found.
    goto :fail
)

set "KEEPASS=%ProgramFiles%\KeePass Password Safe 2\KeePass.exe"
if not exist "%KEEPASS%" set "KEEPASS=%ProgramFiles(x86)%\KeePass Password Safe 2\KeePass.exe"
if not exist "%KEEPASS%" (
    echo ERROR: KeePass.exe not found.
    goto :fail
)

rem The DLL is only a compile check - the .plgx is what gets published.
echo Compiling with "%MSBUILD%"
"%MSBUILD%" ..\KeePass-DarkMode.sln /p:Configuration=Release /p:LangVersion=3
if errorlevel 1 goto :fail

echo Creating plgx
if exist "PlgX" rmdir /s /q "PlgX"
if exist "PlgX.plgx" del "PlgX.plgx"
mkdir "PlgX"
xcopy "..\KeePass-DarkMode\*" "PlgX" /s /e /q /exclude:PlgXExclude.txt
if errorlevel 1 goto :fail

start "" /wait "%KEEPASS%" --plgx-create "%cd%\PlgX" --plgx-prereq-kp:2.42 --plgx-prereq-net:4.5
if not exist "PlgX.plgx" (
    echo ERROR: KeePass did not create the plgx file.
    goto :fail
)

rem KeePass derives the plugin class "<name>.<name>Ext" from the assembly name,
rem so keep the name KeePassDarkMode without a hyphen.
move /y "PlgX.plgx" "..\KeePassDarkMode.plgx" >nul
rmdir /s /q "PlgX"

echo Done: KeePassDarkMode.plgx
pause
exit /b 0

:fail
echo Build failed.
pause
exit /b 1
