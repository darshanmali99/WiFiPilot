@echo off
setlocal
cd /d "%~dp0"
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" exit /b 1
if not exist bin mkdir bin
set "args=/nologo /platform:x64 /optimize+ /debug- /resource:Window.xaml,Layout /resource:LICENSE,LICENSE /r:System.Xaml.dll /r:%fx%\WPF\WindowsBase.dll /r:%fx%\WPF\PresentationCore.dll /r:%fx%\WPF\PresentationFramework.dll"
"%fx%\csc.exe" %args% /win32icon:WiFiPilot.ico /target:winexe /out:bin\WiFiPilot.exe App.cs Radio.cs Test.cs
if errorlevel 1 exit /b 1
if /i not "%~1"=="test" exit /b 0
"%fx%\csc.exe" %args% /target:exe /main:WiFiPilot.Checks /out:bin\Checks.exe App.cs Radio.cs Test.cs Checks.cs
if errorlevel 1 exit /b 1
bin\Checks.exe


