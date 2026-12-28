@echo off
setlocal
cd /d "%~dp0"
if not exist build mkdir build
set "out=Dist"
if /i "%1"=="stage" set "out=build\Lantern"
if not exist "%out%\Shaders" mkdir "%out%\Shaders"
if /i "%1"=="stage" (
 copy /y "Dist\Shaders\*.hlsl" "%out%\Shaders\" >nul || exit /b 1
 copy /y "Dist\Read me.txt" "%out%\" >nul || exit /b 1
)
node src\assets.cjs "%out%" || exit /b 1
set "finder=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%finder%" exit /b 1
for /f "usebackq tokens=*" %%i in (`"%finder%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "vs=%%i"
if not defined vs exit /b 1
call "%vs%\VC\Auxiliary\Build\vcvars64.bat" >nul || exit /b 1
if /i "%2"=="ui" goto ui
cl /nologo /std:c++20 /EHsc /O2 /MT /LD /DUNICODE /D_UNICODE src\engine.cpp /Fo:build\ /link /OUT:"%out%\Glass.dll" /IMPLIB:build\Glass.lib user32.lib windowsapp.lib d3d11.lib dxgi.lib dcomp.lib d3dcompiler.lib || exit /b 1
:ui
set "fx=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%vs%\MSBuild\Current\Bin\Roslyn\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:"%out%\Lantern.exe" /win32manifest:src\app.manifest /win32icon:build\Lantern.ico /lib:"%fx%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Windows.Forms.dll,System.Drawing.dll /resource:src\grade.hlsl,grade /resource:src\panel.xaml,panel /resource:src\scene.jpg,scene src\*.cs
exit /b %errorlevel%
