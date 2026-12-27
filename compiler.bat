@echo off
rem Fabrique SAM-toolbox89.exe avec le compilateur C# deja present dans Windows.
cd /d "%~dp0"
set CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe
"%CSC%" /nologo /codepage:65001 /optimize+ /target:winexe /out:SAM-toolbox89.exe /win32icon:logo\logo.ico /win32manifest:src\app.manifest /resource:logo\logo.png,logo.png /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll src\*.cs
if errorlevel 1 (echo Echec de la compilation.) else (echo OK : SAM-toolbox89.exe est pret. Il reste a le signer.)
pause
