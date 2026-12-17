@echo off
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /target:winexe /out:QuickTap.exe /win32icon:app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll Core.cs Ui.cs Main.cs Aero.cs Combo.cs Fun.cs Inputs.cs Cards.cs Secrets.cs XP.cs MenuList.cs Sound.cs Settings.cs
if errorlevel 1 goto fail
"%CSC%" /nologo /codepage:65001 /target:winexe /out:QuickTap-Setup.exe /win32icon:app.ico /resource:QuickTap.exe,app /r:System.Windows.Forms.dll /r:System.Drawing.dll Setup.cs
if errorlevel 1 goto fail
echo OK
pause
exit /b
:fail
echo ERROR
pause
