@echo off
setlocal
set "ROOT=%~dp0.."
set "OUT=%ROOT%\src\LuluPet.Win32\bin\native\win-x64"
set "FINDER=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%FINDER%" exit /b 1
for /f "usebackq tokens=*" %%i in (`"%FINDER%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VS=%%i"
if not defined VS exit /b 1
call "%VS%\Common7\Tools\VsDevCmd.bat" -no_logo -arch=x64 -host_arch=x64
if errorlevel 1 exit /b 1
if not exist "%OUT%" mkdir "%OUT%"
pushd "%OUT%" || exit /b 1
cl /nologo /std:c++17 /EHsc /O2 /MT /W4 /utf-8 /LD "%ROOT%\src\LuluPet.Win32\Composition\PetComposition.cpp" /Fe:LuluPet.Composition.dll /link d3d11.lib dcomp.lib /OPT:REF /OPT:ICF
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
