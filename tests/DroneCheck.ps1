$ErrorActionPreference='Stop'
# Exercise the actual Q-4D selection, camera gates and contact staging without Unity.
$file=Get-Content "$PSScriptRoot\..\Runtime\DroneRwr.cs" -Raw
function Slice($a,$b){$i=$file.IndexOf($a);$file.Substring($i,$file.IndexOf($b,$i)-$i)}
$src=@'
using System;
using CnoExtensions;
namespace DroneChecks {
class Unit { public static implicit operator bool(Unit u){return u!=null;} }
class Aircraft:Unit {
 public Aircraft definition;
 public string jsonKey="UCAV1",code="Q-4D";
 public bool disabled=false;
}
enum CameraMode {cockpit,chase,orbit,free,selection}
class CameraStateManager:Unit {
 public static CameraMode cameraMode;
 public static CameraStateManager i=new CameraStateManager();
 public Aircraft followingUnit;
}
class DynamicMap { public static bool mapMaximized; }
enum RwrThreatState {Search,Track,MissileGuidance}
class RwrThreatEntry { public float RelativeBearing,SignalStrength01;public RwrThreatState State;public Unit EmitterUnit=null; }
class Mathf {
 public static float Sqrt(float n){return (float)Math.Sqrt(n);}
 public static float Clamp01(float n){return Math.Max(0,Math.Min(1,n));}
}
class Drone {
'@
$src+=Slice 'readonly ScopeReturns' 'readonly Vector2[]'
$src+=Slice 'public static bool Matches' 'public void Hide'
$src+=Slice 'public void Begin' 'internal void DrawContacts'
$src+=@'
 public static void Check(){
  var a=new Aircraft();a.definition=a;CameraStateManager.i.followingUnit=a;
  if(!Matches(a))throw new Exception("Q-4D excluded");
  a.code="FS-12";if(Matches(a))throw new Exception("wrong code");
  a.code="Q-4D";a.jsonKey="other";if(Matches(a))throw new Exception("wrong key");
  a.jsonKey="UCAV1";
  foreach(CameraMode m in Enum.GetValues(typeof(CameraMode))){
   CameraStateManager.cameraMode=m;
   if(Visible(a)!=(m==CameraMode.cockpit||m==CameraMode.orbit||m==CameraMode.chase))throw new Exception("view");
  }
  CameraStateManager.cameraMode=CameraMode.cockpit;
  DynamicMap.mapMaximized=true;if(Visible(a))throw new Exception("map");
  DynamicMap.mapMaximized=false;CameraStateManager.i.followingUnit=new Aircraft();
  if(Visible(a))throw new Exception("spectator");
  var d=new Drone();d.Begin();
  var t=new RwrThreatEntry{SignalStrength01=.7f,State=RwrThreatState.Search};
  for(int i=0;i<100;i++){t.RelativeBearing=i;d.Ping(t,"UNK");}
  t.State=RwrThreatState.Track;d.Ping(t,"AIR");
  t.State=RwrThreatState.MissileGuidance;d.Ping(t,"SAM");d.Ping(t,"M");
  if(d.returns.Count!=103 || d.returns[0].id!="M" || d.returns[1].id!="S" ||
     d.returns[2].id!="A" || d.returns[3].id!="U")throw new Exception("priority");
  d.Begin();if(d.returns.Count!=0)throw new Exception("reset");
  for(int j=0;j<100;j++)d.Warning(90,.1f);
  d.Warning(270,.9f);
  if(d.returns[100].bearing!=270)throw new Exception("lost distant bearing");
 }
}
public class DroneTest { public static void Run(){Drone.Check();} }
}
'@
$src+="`n"+(Get-Content "$PSScriptRoot\..\Runtime\ScopeReturns.cs" -Raw).Replace('using System;','')
Add-Type -TypeDefinition $src
[DroneChecks.DroneTest]::Run()
'Q-4D identity, camera visibility and contact priority checks passed'
