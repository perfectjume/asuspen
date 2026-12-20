Set-Location $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$meta="$env:windir\System32\WinMetadata"
& "$fx\csc.exe" /nologo /target:winexe /out:PenRipple.exe /r:"$fx\System.Runtime.dll" /r:"$fx\System.Runtime.WindowsRuntime.dll" /r:"$meta\Windows.Foundation.winmd" /r:"$meta\Windows.Devices.winmd" PenRipple.cs Updates.cs Design.cs
if($LASTEXITCODE){exit 1}
& "$fx\csc.exe" /nologo /target:winexe /out:PenRippleSetup.exe /resource:PenRipple.exe,PenRipple.exe Setup.cs
exit $LASTEXITCODE

