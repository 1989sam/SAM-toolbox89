# Signe SAM-toolbox89.exe et crée maj.txt, que le programme lit pour se mettre à jour.
param([string]$Cle)
$ErrorActionPreference = 'Stop'
$exe = Join-Path $PSScriptRoot 'SAM-toolbox89.exe'
$cert = Get-PfxCertificate -FilePath $Cle
Set-AuthenticodeSignature -FilePath $exe -Certificate $cert -HashAlgorithm SHA256 | Format-List Status, StatusMessage

$version = (Get-Item $exe).VersionInfo.FileVersion.Trim()
$empreinte = (Get-FileHash $exe -Algorithm SHA256).Hash
$texte = (Read-Host "Nouveautés de la version $version, en une phrase").Trim()
$rsa = [System.Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
$donnees = [System.Text.Encoding]::UTF8.GetBytes("$version`n$empreinte`n$texte")
$signature = $rsa.SignData($donnees, [System.Security.Cryptography.HashAlgorithmName]::SHA256, [System.Security.Cryptography.RSASignaturePadding]::Pkcs1)
$lignes = "$version`n$empreinte`n$texte`n" + [Convert]::ToBase64String($signature) + "`n"
[System.IO.File]::WriteAllText((Join-Path $PSScriptRoot 'maj.txt'), $lignes, (New-Object System.Text.UTF8Encoding $false))
"OK : version $version prête. Envoyer SAM-toolbox89.exe et maj.txt ensemble sur GitHub."
