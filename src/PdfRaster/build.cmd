@echo off
setlocal
if "%~1"=="" exit /b 2
for /f "usebackq tokens=*" %%i in (`"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT exit /b 2
call "%VSROOT%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 2
if not exist "%~1" mkdir "%~1"
pushd "%~1" || exit /b 2
cl /nologo /O2 /MT /EHsc /LD /W4 /guard:cf "%~dp0PdfRaster.cpp" /link /OUT:PdfRaster.dll d3d11.lib windowsapp.lib
set "result=%errorlevel%"
popd
exit /b %result%
