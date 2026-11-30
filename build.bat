@echo off
setlocal

set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found. .NET Framework 4.x is required.
    exit /b 1
)

if not exist "%~dp0build" mkdir "%~dp0build"

"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ /codepage:65001 ^
  /out:"%~dp0build\SpeedAutoClickerCN.exe" ^
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll ^
  "%~dp0src\Native.cs" "%~dp0src\Settings.cs" "%~dp0src\AimFinder.cs" ^
  "%~dp0src\Macro.cs" "%~dp0src\Engine.cs" "%~dp0src\AimOverlay.cs" ^
  "%~dp0src\Theme.cs" "%~dp0src\UiKit.cs" "%~dp0src\MainForm.cs" "%~dp0src\Program.cs"

if errorlevel 1 (
    echo [ERROR] build failed.
    exit /b 1
)

echo [OK] build\SpeedAutoClickerCN.exe
endlocal
