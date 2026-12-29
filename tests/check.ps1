$ErrorActionPreference='Stop'
$out=Join-Path $env:TEMP ('CnoHmdTest-'+[guid]::NewGuid().ToString('N')+'.exe')
$sample="$out.cs"
try{
    # Compile the live receiver pass without the fuel/navigation or cockpit UI code.
    $src=Get-Content "$PSScriptRoot\..\Runtime\Instruments.cs" -Raw -Encoding UTF8
    $src=$src.Substring(0,$src.IndexOf('public void Sample(Aircraft')).Replace('using G = CnoEvil.Core.PortalMFDGraphics;','')
    # Exercise the Q-4D symbol renderer with the same mock Panel as OpenScope.
    $drone=Get-Content "$PSScriptRoot\..\Runtime\DroneRwr.cs" -Raw
    $fields=$drone.Substring($drone.IndexOf('readonly ScopeReturns'),$drone.IndexOf('Canvas canvas')-$drone.IndexOf('readonly ScopeReturns'))
    $contacts=$drone.Substring($drone.IndexOf('public void Begin'),$drone.IndexOf('public void Draw(')-$drone.IndexOf('public void Begin'))
    $src+='} sealed class DroneRwr {'+$fields+$contacts+'}}'
    $map=Get-Content "$PSScriptRoot\..\Runtime\WideTsd.cs" -Raw -Encoding UTF8
    $src+="`n"+$map.Substring($map.IndexOf('namespace CnoExtensions'),$map.IndexOf('sealed partial class Instruments')-$map.IndexOf('namespace CnoExtensions'))+'}'
    $layout=Get-Content "$PSScriptRoot\..\Runtime\FleetLayout.cs" -Raw
    $src+="`n"+$layout.Substring($layout.IndexOf('namespace CnoExtensions'))
    $units=Get-Content "$PSScriptRoot\..\Runtime\DisplayUnits.cs" -Raw
    $src+="`n"+$units.Substring($units.IndexOf('namespace CnoExtensions'))
    $tracks=Get-Content "$PSScriptRoot\..\Runtime\TrackData.cs" -Raw
    $src+="`n"+$tracks.Substring($tracks.IndexOf('namespace CnoExtensions'),$tracks.IndexOf('sealed partial class Instruments')-$tracks.IndexOf('namespace CnoExtensions'))+'}'
    $src+="`n"+(Get-Content "$PSScriptRoot\..\Runtime\FlightCues.cs" -Raw -Encoding UTF8).Replace("using UnityEngine;","")
    $overlay='FrameWindow','HmdView','EmitterArt','HmdWarning' | ForEach-Object {"$PSScriptRoot\..\Runtime\$_.cs"}
    $src+="`n"+(Get-Content "$PSScriptRoot\..\Runtime\Ifrit.cs" -Raw -Encoding UTF8).Replace("using UnityEngine;","").Replace("using System;","").Replace("using System.Globalization;","")
    # Fuel and navigation fields are unused in this extracted section.
    Set-Content -LiteralPath $sample -Value ("#pragma warning disable 0649,0414,0169`n"+$src) -Encoding UTF8
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 "/out:$out" @overlay "$PSScriptRoot\..\Runtime\HmdContacts.cs" "$PSScriptRoot\..\Runtime\HmdMask.cs" "$PSScriptRoot\..\Runtime\HmdStroke.cs" "$PSScriptRoot\..\Runtime\ScopeReturns.cs" "$PSScriptRoot\..\Runtime\OpenScope.cs" "$PSScriptRoot\..\Runtime\RotorMotion.cs" "$PSScriptRoot\HmdTest.cs" $sample
    if($LASTEXITCODE){throw 'HMD test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'HMD tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\RotorCargo.cs" "$PSScriptRoot\RotorCargoTest.cs"
    if($LASTEXITCODE){throw 'Cargo test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Cargo tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\CameraRwr.cs" "$PSScriptRoot\CameraRwrTest.cs"
    if($LASTEXITCODE){throw 'Camera RWR test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Camera RWR tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\CopilotRender.cs" "$PSScriptRoot\CopilotRenderTest.cs"
    if($LASTEXITCODE){throw 'Copilot render test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Copilot render tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\TerrainDetail.cs" "$PSScriptRoot\TerrainDetailTest.cs"
    if($LASTEXITCODE){throw 'Terrain test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Terrain tests failed'}
    # Exercise the production runway survey, terrain attachment, renderer and
    # contact reservations, optionally against local (untracked) scene examples.
    $start=$tracks.IndexOf('sealed class HybridLabels')
    $layout=$tracks.Substring($start,$tracks.IndexOf('sealed partial class Instruments')-$start)
    Set-Content -LiteralPath $sample -Value ("using System; using UnityEngine; namespace CnoExtensions {"+$layout+"}") -Encoding UTF8
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /r:System.Web.Extensions.dll "/out:$out" "$PSScriptRoot\..\Runtime\RunwayMap.cs" "$PSScriptRoot\..\Runtime\RunwayLayer.cs" "$PSScriptRoot\RunwayTest.cs" $sample
    if($LASTEXITCODE){throw 'Runway test compilation failed'}
    & $out "$PSScriptRoot\..\fleet\runways-local.js"
    if($LASTEXITCODE){throw 'Runway tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\FrameWindow.cs" "$PSScriptRoot\FrameWindowTest.cs"
    if($LASTEXITCODE){throw 'Frame timing test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Frame timing tests failed'}
    & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ "/out:$out" "$PSScriptRoot\..\Runtime\WeaponIcon.cs" "$PSScriptRoot\WeaponIconTest.cs"
    if($LASTEXITCODE){throw 'Weapon icon test compilation failed'}
    & $out
    if($LASTEXITCODE){throw 'Weapon icon tests failed'}
}finally{
    if(Test-Path $sample){Remove-Item -LiteralPath $sample}
    if(Test-Path $out){Remove-Item -LiteralPath $out}
}
& "$PSScriptRoot\MeshCheck.ps1"
& "$PSScriptRoot\DroneCheck.ps1"
& "$PSScriptRoot\RotorStoresCheck.ps1"
