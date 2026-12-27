@echo off
rem Faire glisser le fichier de cle .pfx sur ce fichier : le mot de passe est demande, puis le .exe est signe.
cd /d "%~dp0"
if "%~1"=="" (echo Faire glisser la cle .pfx sur signer.bat & pause & exit /b 1)
set "CLE=%~1"
powershell -NoProfile -Command "$c = Get-PfxCertificate -FilePath $env:CLE; Set-AuthenticodeSignature -FilePath '.\SAM-toolbox89.exe' -Certificate $c -HashAlgorithm SHA256 | Format-List Status, StatusMessage"
pause
