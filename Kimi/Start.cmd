@echo off
setlocal
pushd "%~dp0" || exit /b 1
set "fx=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%fx%\csc.exe" set "fx=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%fx%\csc.exe" goto failed
"%fx%\csc.exe" /nologo /target:winexe /out:KimiPet.exe /resource:Kimi.png,Kimi.png /reference:"%fx%\WPF\PresentationCore.dll" /reference:"%fx%\WPF\PresentationFramework.dll" /reference:"%fx%\WPF\WindowsBase.dll" /reference:"%fx%\System.Xaml.dll" KimiPet.cs
if errorlevel 1 goto failed
start "" KimiPet.exe
popd
exit /b 0
:failed
echo Cannot build. Close any running KimiPet, extract all files to a writable folder and check .NET Framework 4.8.
pause
popd
exit /b 1
