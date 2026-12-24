$ErrorActionPreference='Stop'
$out=Join-Path $env:TEMP ('CnoHmdTest-'+[guid]::NewGuid().ToString('N')+'.exe')
try{
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\HmdContacts.cs" "$PSScriptRoot\..\Runtime\HmdMask.cs" "$PSScriptRoot\HmdTest.cs"
    if($LASTEXITCODE){throw 'HMD test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'HMD tests failed'}
}finally{
    if(Test-Path $out){Remove-Item -LiteralPath $out}
}
& "$PSScriptRoot\MeshCheck.ps1"
