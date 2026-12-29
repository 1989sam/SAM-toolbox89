@echo off
rem Faire glisser le fichier de cle .pfx sur ce fichier : le mot de passe est demande, puis le .exe est signe.
if "%~1"=="" (echo Faire glisser la cle .pfx sur signer.bat & pause & exit /b 1)
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0signer.ps1" "%~1"
pause
