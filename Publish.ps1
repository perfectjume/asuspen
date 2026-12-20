$ErrorActionPreference='Stop'
$p=New-Object System.Security.Cryptography.CspParameters(24)
$p.KeyContainerName='PenRipple.Publish.v1'
$p.Flags=[Security.Cryptography.CspProviderFlags]::UseExistingKey
$rsa=New-Object System.Security.Cryptography.RSACryptoServiceProvider($p)
if(!(Get-Content Updates.cs -Raw).Contains($rsa.ToXmlString($false))){throw 'Incorrect publisher key'}
$file=(Resolve-Path PenRipple.exe).Path
$body=[Reflection.AssemblyName]::GetAssemblyName($file).Version.ToString()+'|'+[Convert]::ToBase64String([IO.File]::ReadAllBytes($file))
$sig=$rsa.SignData([Text.Encoding]::ASCII.GetBytes($body),'SHA256')
($body+'|'+[Convert]::ToBase64String($sig)) | Set-Content -Encoding ascii update.txt
