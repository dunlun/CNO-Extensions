param(
    [string]$Game = 'E:\SteamLibrary\steamapps\common\Nuclear Option',
    [string]$Plugins = (Join-Path $Game 'BepInEx\plugins'),
    [switch]$Install
)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'NuclearOption_Data\Managed'
$bep = Join-Path $Game 'BepInEx'
$compiler = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$modules = 'mscorlib','System','System.Core','netstandard','UnityEngine','UnityEngine.CoreModule',
    'UnityEngine.InputLegacyModule','UnityEngine.PhysicsModule','UnityEngine.UI','UnityEngine.UIModule','UnityEngine.ImageConversionModule',
    'UnityEngine.TextRenderingModule','UnityEngine.TextCoreFontEngineModule','UnityEngine.TextCoreTextEngineModule',
    'Unity.TextMeshPro','Unity.Collections','Unity.Mathematics',
    'Mirage','Mirage.SocketLayer','UniTask','Assembly-CSharp'
$references = $modules | ForEach-Object { "/reference:$managed\$_.dll" }
$references += "/reference:$bep\core\BepInEx.dll"
$references += "/reference:$bep\core\0Harmony.dll"
$dependency=Join-Path $Plugins 'CNO-EVIL\CNOEVIL.dll'
$dependencyHash=(Get-FileHash -LiteralPath $dependency).Hash
$references += "/reference:$dependency"
$sources = (Get-ChildItem "$PSScriptRoot\Runtime\*.cs").FullName
$out = New-Item -ItemType Directory -Force "$PSScriptRoot\bin"
$dll = Join-Path $out.FullName 'CnoExtensions.dll'
& $compiler /nologo /noconfig /nostdlib /target:library /optimize+ /codepage:65001 "/resource:$PSScriptRoot\Runtime\Rear.png,Rear.png" "/resource:$PSScriptRoot\Runtime\Rotor.png,Rotor.png" "/resource:$PSScriptRoot\Runtime\HmdIcons.png,HmdIcons.png" "/out:$dll" @references @sources
if ($LASTEXITCODE) { throw 'Build failed; game files unchanged.' }
$fontFiles='ChakraPetch-SemiBold.ttf','chakrapetch-OFL.txt'
foreach($name in $fontFiles){Copy-Item -LiteralPath "$PSScriptRoot\fleet\fonts\$name" -Destination $out.FullName -Force}
[Reflection.AssemblyName]::GetAssemblyName($dll).FullName
if ($Install) {
    if (Get-Process NuclearOption -ErrorAction SilentlyContinue) { throw 'Close Nuclear Option before installing.' }
    if((Get-FileHash -LiteralPath $dependency).Hash -ne $dependencyHash){throw 'Plugin profile changed during build.'}
    $folder = New-Item -ItemType Directory -Force "$Plugins\CNO-Extensions"
    $dest = Join-Path $folder.FullName 'CnoExtensions.dll'
    if (Test-Path -LiteralPath $dest) {
        Copy-Item -LiteralPath $dest -Destination "$PSScriptRoot\bin\previous.dll"
    }
    foreach($name in $fontFiles){Copy-Item -LiteralPath "$PSScriptRoot\bin\$name" -Destination $folder.FullName -Force}
    Copy-Item -LiteralPath $dll -Destination $dest -Force
    if ((Get-FileHash $dll).Hash -ne (Get-FileHash $dest).Hash) { throw 'Installation verification failed.' }
    Write-Output "Installed: $dest"
}
