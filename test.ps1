$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$p=Start-Process .\LeftDock.exe -WindowStyle Hidden -ArgumentList /test -PassThru -Wait
if($p.ExitCode -ne 0){throw (Get-Content test.log -Raw)}
"PASS - hover, categories, search, 1440 clock positions, collapse"
