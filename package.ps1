param([string]$Game = 'E:\SteamLibrary\steamapps\common\Nuclear Option')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dll=Join-Path $PSScriptRoot 'bin\CnoExtensions.dll'
$version=[Reflection.AssemblyName]::GetAssemblyName($dll).Version.ToString(3)
$guide=Join-Path $PSScriptRoot 'TESTING.txt'
if(!(Get-Content $guide -First 1).StartsWith("CNO Extensions $version ")){throw 'Update TESTING.txt first.'}
$path='BepInEx/plugins/CNO-Extensions/CnoExtensions.dll'
$installed=Join-Path $Game $path
$hash=(Get-FileHash $dll).Hash
if((Get-FileHash $installed).Hash -ne $hash){throw 'Installed and built DLLs differ.'}
$archive=Join-Path $PSScriptRoot "CNO-Extensions-$version-test.zip"
$temp=Join-Path $PSScriptRoot ('bin\verify-'+[guid]::NewGuid().ToString('N'))
$zip=[IO.Compression.ZipFile]::Open("$temp.zip",'Create')
try{
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$dll,$path)
    [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$guide,'TESTING.txt')
}finally{$zip.Dispose()}
[IO.Compression.ZipFile]::ExtractToDirectory("$temp.zip",$temp)
if((Get-FileHash (Join-Path $temp $path)).Hash -ne $hash){throw 'ZIP DLL verification failed.'}
if((Get-FileHash (Join-Path $temp 'TESTING.txt')).Hash -ne (Get-FileHash $guide).Hash){throw 'ZIP guide verification failed.'}
Move-Item "$temp.zip" $archive -Force
Remove-Item -LiteralPath $temp -Recurse
Write-Output "Verified build, installation and ZIP contents for $version. DLL SHA256: $hash"
Get-FileHash $archive | Format-List Path,Hash
