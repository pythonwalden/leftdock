param([string]$OutputName="LeftDock.exe")
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$fx = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319"
$refs=@("/r:$fx\WPF\WindowsBase.dll","/r:$fx\WPF\PresentationCore.dll","/r:$fx\WPF\PresentationFramework.dll","/r:System.Xaml.dll")
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:MarkBuilder.exe @refs Stars.cs MarkBuilder.cs
if($LASTEXITCODE){exit $LASTEXITCODE}
& .\MarkBuilder.exe | Out-Null
if($LASTEXITCODE){exit $LASTEXITCODE}
& "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:$OutputName /win32icon:LeftDock.ico @refs ShellView.cs Dock.cs Stars.cs
exit $LASTEXITCODE
