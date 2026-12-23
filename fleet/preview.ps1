param([string]$Id='CI-22',[string]$View='Displays',[string]$Size='1080,680')
$ErrorActionPreference='Stop'
$file=if($View -eq 'check'){'check.html'}else{'index.html'}
$url=([uri](Resolve-Path "$PSScriptRoot\$file").Path).AbsoluteUri
$name=($Id -replace '/','')+"-$View"
$dest="$PSScriptRoot\$name.png"
$dir="$env:LOCALAPPDATA\Temp\opencode\fleet-$name"
$start=Get-Date
$proc=Start-Process 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe' -Wait -PassThru -ArgumentList @(
 '--headless=new','--disable-gpu','--no-first-run','--hide-scrollbars',
 "--user-data-dir=`"$dir`"","--window-size=$Size",'--virtual-time-budget=5000',
 "--screenshot=`"$dest`"","`"${url}?id=$Id&view=$View&export`"")
if(!(Test-Path $dest) -or (Get-Item $dest).LastWriteTime -lt $start){throw "No preview for $Id"}
Write-Output $dest
