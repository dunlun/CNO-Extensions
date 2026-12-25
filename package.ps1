param([string]$Game = 'E:\SteamLibrary\steamapps\common\Nuclear Option',
      [string]$Plugins = (Join-Path $Game 'BepInEx\plugins'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dll=Join-Path $PSScriptRoot 'bin\CnoExtensions.dll'
$assemblyVersion=[Reflection.AssemblyName]::GetAssemblyName($dll).Version
$development=$assemblyVersion.Revision -gt 0
$version=if($development){$assemblyVersion.ToString(4)}else{$assemblyVersion.ToString(3)}
$guide=Join-Path $PSScriptRoot 'TESTING.txt'
if(!(Get-Content $guide -First 1).StartsWith("CNO Extensions $version ")){throw 'Update TESTING.txt first.'}
$path='BepInEx/plugins/CNO-Extensions/CnoExtensions.dll'
$installed=Join-Path $Plugins 'CNO-Extensions\CnoExtensions.dll'
$hash=(Get-FileHash $dll).Hash
$fontFiles='ChakraPetch-SemiBold.ttf','chakrapetch-OFL.txt'
foreach($name in $fontFiles){
    $fontHash=(Get-FileHash "$PSScriptRoot\fleet\fonts\$name").Hash
    if((Get-FileHash "$PSScriptRoot\bin\$name").Hash -ne $fontHash -or
       (Get-FileHash (Join-Path (Split-Path $installed) $name)).Hash -ne $fontHash){throw "Font file mismatch: $name"}
}
if((Get-FileHash $installed).Hash -ne $hash){throw 'Installed and built DLLs differ.'}
& "$PSScriptRoot\tests\Bindings.ps1" -Game $Game -Plugins $Plugins -Dll $dll
$output=if($development){Join-Path $PSScriptRoot 'bin'}else{$PSScriptRoot}
$archive=Join-Path $output "CNO-Extensions-$version-test.zip"
if(Test-Path -LiteralPath $archive){throw "Archive already exists: $archive"}
$temp=Join-Path $PSScriptRoot ('bin\verify-'+[guid]::NewGuid().ToString('N'))
$zip=[IO.Compression.ZipFile]::Open("$temp.zip",'Create')
try{
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$dll,$path)
    foreach($name in $fontFiles){
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,"$PSScriptRoot\bin\$name","BepInEx/plugins/CNO-Extensions/$name")
    }
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$guide,'TESTING.txt')
}finally{$zip.Dispose()}
$verify=[IO.Compression.ZipFile]::OpenRead("$temp.zip")
try{
    $expected=@($path,'TESTING.txt')+@($fontFiles | ForEach-Object {"BepInEx/plugins/CNO-Extensions/$_"})
    if(Compare-Object $expected $verify.Entries.FullName -CaseSensitive){throw 'Unexpected tester ZIP contents.'}
}finally{$verify.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory("$temp.zip",$temp)
if((Get-FileHash (Join-Path $temp $path)).Hash -ne $hash){throw 'ZIP DLL verification failed.'}
foreach($name in $fontFiles){
    if((Get-FileHash "$temp\BepInEx\plugins\CNO-Extensions\$name").Hash -ne (Get-FileHash "$PSScriptRoot\bin\$name").Hash){throw "ZIP font verification failed: $name"}
}
if((Get-FileHash (Join-Path $temp 'TESTING.txt')).Hash -ne (Get-FileHash $guide).Hash){throw 'ZIP guide verification failed.'}
[IO.File]::Move("$temp.zip",$archive)
Remove-Item -LiteralPath $temp -Recurse
Write-Output "Verified build, installation and ZIP contents for $version. DLL SHA256: $hash"
Get-FileHash $archive | Format-List Path,Hash
