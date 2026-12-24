$ErrorActionPreference='Stop'
$out=Join-Path $env:TEMP ('CnoHmdTest-'+[guid]::NewGuid().ToString('N')+'.exe')
try{
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\HmdContacts.cs" "$PSScriptRoot\..\Runtime\HmdMask.cs" "$PSScriptRoot\..\Runtime\HmdStroke.cs" "$PSScriptRoot\..\Runtime\OpenScope.cs" "$PSScriptRoot\HmdTest.cs"
    if($LASTEXITCODE){throw 'HMD test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'HMD tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\CameraRwr.cs" "$PSScriptRoot\CameraRwrTest.cs"
    if($LASTEXITCODE){throw 'Camera RWR test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Camera RWR tests failed'}
}finally{
    if(Test-Path $out){Remove-Item -LiteralPath $out}
}
& "$PSScriptRoot\MeshCheck.ps1"
& "$PSScriptRoot\DroneCheck.ps1"
