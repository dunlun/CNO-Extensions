$ErrorActionPreference='Stop'
# Compile the live attachment checks against a small stand-in for Unity's
# deferred component removal and CNO's reusable portal pages.
$stores=Get-Content "$PSScriptRoot\..\Runtime\RotorStores.cs" -Raw
$plugin=Get-Content "$PSScriptRoot\..\Runtime\Plugin.cs" -Raw
$src=@'
using System;
namespace RotorStoreChecks {
 class Component {
  public bool alive=true;
  public static implicit operator bool(Component value){return value!=null && value.alive;}
 }
 class Aircraft {public Component weaponManager=new Component();}
 class Transform:Component {public Transform parent;}
 class PortalPage {public Transform Root=new Transform();public float Width=446,Height=296;}
 class PortalPageTsd:PortalPage {}
 class RotorStores {
  readonly Aircraft ac;
  readonly Component manager,diagram=new Component(),readout=new Component(),icon=new Component();
  readonly PortalPage page;
  readonly Transform parent;
  readonly float pageWidth,pageHeight;
  public static int builds,releases,draws;
  public RotorStores(Aircraft host,int index,PortalPage outer){
   ac=host;manager=host.weaponManager;page=outer;builds++;
   if(page!=null){parent=page.Root.parent;pageWidth=page.Width;pageHeight=page.Height;}
  }
  public void Refresh(object flight){draws++;}
  public void Dispose(){releases++;}
'@
$i=$stores.IndexOf('public bool Matches(')
$src+=$stores.Substring($i,$stores.IndexOf('readonly float width;',$i)-$i)
$src+=@'
 }
 static class Fleet {
  public const int Ibis=11,Tarantula=13;
  public static string[] Names=new string[14];
 }
 static class Logger {public static void LogInfo(string s){}}
 static class storesSetting {public static bool Value=true;}
 public class Checks {
  int model;
  bool showWeapons;
  RotorStores rotorStores;
  float retryStores;
  Aircraft aircraft=new Aircraft();
  Aircraft portal {get{return aircraft;}}
  object flight=new object();
  PortalPage[] pages=new PortalPage[1];
  static void Report(string name,Exception error){throw error;}
'@
$i=$plugin.IndexOf('void RefreshStores(')
$src+=$plugin.Substring($i,$plugin.IndexOf('if (!storesSetting.Value)',$i)-$i)+'}'
$src+=@'
  void Step(bool visible){
   int draws=RotorStores.draws;
   RefreshStores(10);
   if((rotorStores!=null)!=visible || (RotorStores.draws-draws)!=(visible?1:0) ||
      RotorStores.builds-RotorStores.releases!=(visible?1:0))throw new Exception("Stale rotor stores: "+model);
  }
  public static void Run(){
   for(int model=11;model<=13;model++){
    var t=new Checks{model=model,showWeapons=true};
    var page=new PortalPageTsd();
    page.Root.parent=new Transform();
    t.pages[0]=page;
    t.Step(true);t.Step(true);
    t.aircraft.weaponManager=null;t.Step(false);t.Step(false);
    t.aircraft.weaponManager=new Component();t.Step(true);
    t.aircraft.weaponManager=new Component();t.Step(false);t.Step(true);
    t.aircraft.weaponManager.alive=false;t.Step(false);
    t.aircraft.weaponManager=new Component();t.Step(true);
    if(model==13){
     page.Width++;t.Step(false);t.Step(true);
     page.Root.parent=new Transform();t.Step(false);t.Step(true);
     t.pages[0]=new PortalPageTsd();t.Step(false);t.Step(true);
     t.pages[0]=new PortalPage();t.Step(false);
     t.pages[0]=page;t.Step(false);
     t.showWeapons=true;t.Step(true);
    }
    storesSetting.Value=false;t.Step(false);storesSetting.Value=true;
   }
  }
 }
}
'@
Add-Type -TypeDefinition $src
[RotorStoreChecks.Checks]::Run()
'Rotor stores: manager loss, replacement, recovery, resizing, page swaps and toggle passed'
