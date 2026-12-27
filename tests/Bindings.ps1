param([string]$Game='E:\SteamLibrary\steamapps\common\Nuclear Option',
      [string]$Plugins=(Join-Path $Game 'BepInEx\plugins'),
      [string]$Dll='')
$ErrorActionPreference='Stop'
# Use Windows PowerShell's reflection-only context. No game code or plugins run.
if($PSVersionTable.PSEdition -eq 'Core'){
    $argsForCheck=@('-Game',$Game,'-Plugins',$Plugins)
    if($Dll){$argsForCheck+=@('-Dll',$Dll)}
    & powershell.exe -NoProfile -File $PSCommandPath @argsForCheck
    if($LASTEXITCODE){throw 'Cockpit binding checks failed.'}
    return
}
$managed=Join-Path $Game 'NuclearOption_Data\Managed'
$core=Join-Path $Game 'BepInEx\core'
$resolver=[ResolveEventHandler]{
    param($sender,$eventArgs)
    $name=([Reflection.AssemblyName]$eventArgs.Name).Name
    foreach($dir in @($managed,$core)){
        $path=Join-Path $dir "$name.dll"
        if(Test-Path -LiteralPath $path){
            return [Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($path))
        }
    }
    return [Reflection.Assembly]::ReflectionOnlyLoad($eventArgs.Name)
}
$flags=[Reflection.BindingFlags]'Public,NonPublic,Instance'
function Fields($assembly,$typeName,$spec){
    $type=$assembly.GetType($typeName,$true)
    foreach($pair in $spec.Split(' ')){
        $name,$expected=$pair.Split(':')
        $field=$type.GetField($name,$flags)
        if(!$field -or $field.FieldType.Name -cne $expected){throw "Check $typeName.$name (expected $expected)"}
        $script:checkedFields++
    }
}
$checkedFields=0
[AppDomain]::CurrentDomain.add_ReflectionOnlyAssemblyResolve($resolver)
try{
    $gameAssembly=[Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes("$managed\Assembly-CSharp.dll"))
    $dep=[Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes("$Plugins\CNO-EVIL\CNOEVIL.dll"))
    Fields $gameAssembly Weapon 'hardpoint:Hardpoint'
    Fields $gameAssembly WeaponCMStatus 'weaponName:TextMeshProUGUI weaponAmmo:TextMeshProUGUI weaponImage:Image cargoImage:Image parachuteImage:Image flaresToggleImage:Image flaresToggleLabel:TextMeshProUGUI flaresValue:TextMeshProUGUI jammerToggleImage:Image jammerToggleLabel:TextMeshProUGUI jammerValueBar:Image jammerValue:TextMeshProUGUI'
    Fields $gameAssembly PropGauge 'source:ConstantSpeedProp rpmText:TextMeshProUGUI aoaText:TextMeshProUGUI powerText:TextMeshProUGUI'
    Fields $gameAssembly NozzleGauge 'inputRange:Single system:INozzleGauge'
    Fields $gameAssembly EngineTelemetry 'engineName:String thrustGauge:Gauge rpmGauge:Gauge statusDisplay:TextMeshProUGUI preferDisplayThrust:Boolean engineInterface:IEngine engineState:EngineState'
    Fields $gameAssembly 'EngineTelemetry+Gauge' 'reading:TextMeshProUGUI maxValue:Single'
    Fields $gameAssembly StatusGauges 'irLevelGauge:Gauge massValue:TextMeshProUGUI twrValue:TextMeshProUGUI'
    Fields $gameAssembly 'StatusGauges+Gauge' 'circle:Image reading:TextMeshProUGUI maxValue:Single'
    $hmd='NuclearOption.PhysicalHUD.PhysicalCounterMeasureIndicator'
    Fields $gameAssembly $hmd 'counterImage:MeshRenderer counterName:TextMeshPro counterAmmo:TextMeshPro'
    Fields $gameAssembly 'NuclearOption.PhysicalHUD.PhysicalWeaponIndicator' 'weaponNameText:TextMeshPro weaponImageRenderer:MeshRenderer weaponAmmoText:TextMeshPro'
    # Desktop CLR cannot load Aircraft's Unity interfaces with default methods.
    # Verify the inherited Harmony field by name and declaring class instead.
    $aircraft=$gameAssembly.GetType($hmd).GetField('aircraft',$flags)
    if(!$aircraft -or $aircraft.DeclaringType.Name -ne 'PhysicalHUDApp'){throw 'Check inherited HMD aircraft field'}
    $checkedFields++
    $refresh=$gameAssembly.GetType($hmd).GetMethod('Refresh',$flags)
    if(!$refresh -or $refresh.GetParameters().Length -ne 0){throw 'Check HMD Refresh hook'}
    $hostType='CnoEvil.Components.TacScreenPortalMFD'
    Fields $dep 'CnoEvil.Components.FlightHUDEWIndicator' '_physicalText:TextMeshPro'
    if(!$dep.GetType('CnoEvil.Components.FlightHUDEWIndicator').GetField('_aircraft',$flags)){throw 'Missing EW aircraft'}
    Fields $dep $hostType '_canvas:Canvas _slots:Slot[] _screenRenderer:Renderer'
    Fields $dep "$hostType+Slot" 'Page:PortalPage'
    Fields $dep 'CnoEvil.Components.PortalPagePlan' 'Contacts:List`1 _symbols:PortalSymbolPool'
    Fields $dep 'CnoEvil.Components.PortalSymbolPool' '_items:List`1'
    $contacts=$dep.GetType('CnoEvil.Components.PortalPagePlan').GetField('Contacts',$flags)
    if($contacts.IsPublic -or $contacts.FieldType.GetGenericArguments()[0].Name -ne 'PortalContact'){throw 'Check TSD contacts'}
    $set=$dep.GetType($hostType).GetMethod('SetPage',$flags)
    if(!$set -or $set.IsPublic -or ($set.GetParameters().ParameterType.Name -join ',') -ne 'Slot,PortalMFDPage'){
        throw 'Check VL-49 page selection'
    }
    Write-Output "$checkedFields cockpit fields and both method bindings passed (CNO-EVIL $($dep.GetName().Version))."
    if($Dll){
        $built=[Reflection.Assembly]::ReflectionOnlyLoad([IO.File]::ReadAllBytes($Dll))
        if($built.GetName().Name -cne 'CnoExtensions'){throw 'Unexpected plugin assembly'}
        $resources='Rear.png','Rotor.png','HmdIcons.png'
        if(Compare-Object $resources $built.GetManifestResourceNames() -CaseSensitive){throw 'Unexpected embedded assets'}
        foreach($file in $resources){
            $stream=$built.GetManifestResourceStream($file)
            try{
                $expected=(Get-FileHash -LiteralPath "$PSScriptRoot\..\Runtime\$file").Hash
                if((Get-FileHash -InputStream $stream).Hash -ne $expected){throw "Embedded artwork mismatch: $file"}
            }finally{$stream.Dispose()}
        }
        Write-Output 'All three embedded artwork sheets match the source files.'
    }
}finally{
    [AppDomain]::CurrentDomain.remove_ReflectionOnlyAssemblyResolve($resolver)
}
