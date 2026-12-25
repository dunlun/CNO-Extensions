using System;
namespace CnoExtensions {
 class Obj { public static implicit operator bool(Obj o){return o!=null;} }
 class Transform:Obj {
  public static int reads;
  string key;
  public Transform(string key){this.key=key;}
  public string name {get{reads++;return key;}}
 }
 class Hardpoint {
  public Transform transform;
  public Hardpoint(string name){transform=new Transform(name);}
 }
 class Set {public Hardpoint[] hardpoints;}
 class Manager:Obj {public Set[] hardpointSets;}
 class Definition:Obj {public string unitName;}
 class Weapon:Obj {
  public Hardpoint hardpoint;
  public bool attached=true;
  public int count=1;
  public static int reads;
  public bool IsAttached(){return attached;}
  public int GetAmmoLoaded(){reads++;return count;}
  public int GetAmmoTotal(){return count;}
 }
 class UnitCargo:Weapon {public Definition shownDefinition;}
 class Station {public bool Cargo;public Weapon[] Weapons;}
 class Aircraft {public Manager weaponManager;public Station[] weaponStations;}
 static class RotorStores {public static string Name(Station station){return "POD";}}
 static class FlightSample {
  static string[] values={"0","1","2","3"};
  public static string Quantity(int count){return values[count];}
 }
 static class Test {
  static void Check(bool ok){if(!ok)throw new Exception("Cargo mismatch");}
  public static void Main(){
   var f=new Hardpoint("cargoBayMount_F");
   var a=new Hardpoint("cargoBayMount_R");
   var c=new Hardpoint("cargoBayMount");
   var set=new Set{hardpoints=new[]{a,c,f}};
   var first=new UnitCargo{hardpoint=f,shownDefinition=new Definition{unitName="TRUCK"}};
   var last=new UnitCargo{hardpoint=a,shownDefinition=new Definition{unitName="TANK"},count=2};
   var s=new Station{Cargo=true,Weapons=new Weapon[]{first,last}};
   var ac=new Aircraft{weaponManager=new Manager{hardpointSets=new[]{set}},weaponStations=new[]{s}};
   var data=new RotorCargo();
   data.Read(ac,true);
   Check(data.Forward=="TRUCK" && data.Aft=="TANK" && data.Combined=="EMPTY" && data.Total=="3");
   Weapon.reads=Transform.reads=0;
   long before=GC.GetAllocatedBytesForCurrentThread();
   for(int i=0;i<10000;i++){
    data.Ready=false;
    for(int view=0;view<3;view++)data.Read(ac,true);
   }
   long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
   Console.WriteLine("Cargo: 10000 updates x 3 views, {0} item reads, {1} transform names, {2} bytes (mock)",Weapon.reads,Transform.reads,bytes);
   Check(Weapon.reads==20000 && Transform.reads==0 && bytes==0);
   first.attached=false;last.count=0;data.Ready=false;data.Read(ac,true);
   Check(data.Total=="0" && data.Forward=="EMPTY" && data.Aft=="EMPTY");
   last.count=1;last.hardpoint=c;last.shownDefinition=null;
   set.hardpoints=new[]{c};data.Ready=false;data.Read(ac,true);
   Check(data.Total=="1" && data.Combined=="CARGO" && data.Aft=="--");
   s.Cargo=false;data.Ready=false;data.Read(ac,true);
   Check(data.Total=="0" && data.Combined=="POD");
   s.Cargo=true;
   var vl=new Aircraft{weaponStations=new[]{s}};
   data.Read(vl,false);
   Check(data.Total=="1" && data.Combined=="--");
   vl.weaponStations=null;data.Ready=false;data.Read(vl,false);
   Check(data.Total=="--");
   Console.WriteLine("Cargo: shared station, detachment, drops, rearm, missing definition and aircraft change passed");
  }
 }
}
