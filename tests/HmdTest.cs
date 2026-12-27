// Compile with Runtime/HmdContacts.cs and HmdMask.cs. These minimal substitutes exercise
// the contact selection and drawing commands without loading the game.
using System;
using System.Collections.Generic;
using UnityEngine;
using CnoEvil.Components;
using CnoEvil.Core;
static class PlayerSettings {
 public enum UnitSystem {Metric,Imperial}
 public static UnitSystem unitSystem;
}
namespace UnityEngine {
 public class Object {public static implicit operator bool(Object o){return o!=null;}public static void Destroy(object x){}}
 public struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 zero,one=new Vector2(1,1);public float sqrMagnitude{get{return x*x+y*y;}}public static Vector2 operator*(Vector2 v,float n){return new Vector2(v.x*n,v.y*n);}public static Vector2 operator-(Vector2 v,Vector2 u){return new Vector2(v.x-u.x,v.y-u.y);}
 public float magnitude{get{return (float)Math.Sqrt(sqrMagnitude);}}
 public Vector2 normalized{get{return magnitude>0?this*(1/magnitude):zero;}}
  public static float Dot(Vector2 a,Vector2 b){return a.x*b.x+a.y*b.y;}
  public static bool operator!=(Vector2 a,Vector2 b){return !(a==b);}
  public static bool operator==(Vector2 a,Vector2 b){return a.x==b.x&&a.y==b.y;}
  public override bool Equals(object x){return false;}public override int GetHashCode(){return 0;}
 public static Vector2 operator+(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);}
 }
 public struct Vector3{public float x,y,z;public Vector3(float a,float b,float c){x=a;y=b;z=c;} public float magnitude{get{return (float)Math.Sqrt(x*x+y*y+z*z);}} public Vector3 ToLocalPosition(){return this;}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);}public static bool operator!=(Vector3 a,Vector3 b){return !(a==b);}public static bool operator==(Vector3 a,Vector3 b){return a.x==b.x&&a.y==b.y&&a.z==b.z;}public override bool Equals(object x){return false;}public override int GetHashCode(){return 0;}}
 public struct Color{public float a;public static Color white=new Color{a=1};public static implicit operator Color(Color32 x){return new Color{a=1};}
 public static bool operator!=(Color a,Color b){return a.a!=b.a;}public static bool operator==(Color a,Color b){return a.a==b.a;}
 public override bool Equals(object o){return false;}public override int GetHashCode(){return 0;}}
 public class Sprite:Object{public string name;}
 public class Shader:Object{public bool isSupported=true;public static Shader Find(string name){return new Shader();}}
 public class Material:Object{public Material(Shader sh){}}
 public class Renderer:Object{
  public bool enabled=true,activeInHierarchy=true;
  public Renderer gameObject{get{return this;}}
  public Renderer localBounds{get{return this;}}
  public Renderer localToWorldMatrix{get{return this;}}
  public Vector3 MultiplyPoint3x4(Vector3 v){return v;}
  public Vector3 min,max;
 }
 public struct Color32{public byte a;public Color32(int r,int g,int b,int alpha){a=(byte)alpha;}}
 public static class Mathf{public const float Deg2Rad=.01745329252f,Rad2Deg=1/Deg2Rad;
 public const float PI=(float)Math.PI;
 public static float Clamp01(float a){return Math.Max(0,Math.Min(1,a));}
 public static float Sqrt(float a){return (float)Math.Sqrt(a);}
 public static float Abs(float a){return Math.Abs(a);}
 public static int RoundToInt(float a){return (int)Math.Round(a);}
 public static float Atan2(float a,float b){return (float)Math.Atan2(a,b);}
 public static float Cos(float a){return (float)Math.Cos(a);}public static float Sin(float a){return (float)Math.Sin(a);}public static float Max(float a,float b){return Math.Max(a,b);}public static float Min(float a,float b){return Math.Min(a,b);}public static float Repeat(float a,float b){return a-(float)Math.Floor(a/b)*b;}}
 public class GameObject:Object{public int scans;public GameObject(params object[] o){}public T GetComponent<T>() where T:new(){return new T();}public T AddComponent<T>() where T:new(){return new T();}public void GetComponentsInChildren<T>(bool b,List<T> l){scans++;}}
 public class Transform{public Vector3 localScale,forward,right,up;Vector3 pos;public int writes;
  public Vector3 position{get{return pos;}set{pos=value;writes++;}}
  public Vector3 localPosition{get{return position;}set{position=value;}}}public class RectTransform{
  public Transform parent;public Vector2 anchoredPosition,sizeDelta;
  public void SetParent(Transform p,bool world){parent=p;}
 }
 public class Canvas:Object{public RenderMode renderMode;public Transform transform=new Transform();public int sortingOrder;public bool enabled;public GameObject gameObject;}
 public class CanvasGroup{public float alpha;public bool blocksRaycasts;}
 public enum RenderMode{ScreenSpaceOverlay}
 public class Screen{public static int height=1440,width=2560;}public class Time{public static float unscaledTime,time;}
}
namespace TMPro{public class TMP_FontAsset{}
 public class TextMeshPro:UnityEngine.Object{public Transform transform=new Transform();public bool isActiveAndEnabled=true;public string text;}
}
class FlightHud:UnityEngine.Object{
 public static FlightHud i=new FlightHud();
 public GameObject gameObject=new GameObject();
 public CnoEvil.Components.FlightHUDEWIndicator ew;
 public T GetComponent<T>() where T:class{return ew as T;}
}
namespace UnityEngine.UI{
 public class Image:Object{
  public static List<Image> all=new List<Image>();
  public RectTransform rectTransform=new RectTransform();public bool enabled,raycastTarget;
  public Material material;public Sprite sprite;public Color color;
  public Image(){all.Add(this);}
 }
 public class VertexHelper{
  public int currentVertCount,triangles;
  public Vector2[] vertices=new Vector2[8];
  public void AddVert(Vector2 v,Color32 c,Vector2 uv){
   if(c.a!=(currentVertCount<4?102:0))throw new Exception("edge opacity");
   vertices[currentVertCount++]=v;
  }
  public void AddTriangle(int a,int b,int c){
   Vector2 u=vertices[b]-vertices[a],v=vertices[c]-vertices[a];
   if(!(u.x*v.y-u.y*v.x<0))throw new Exception("stroke winding");
   triangles++;
  }
 }
}
public class FactionHQ:UnityEngine.Object{}
public class Unit:UnityEngine.Object{public UnitDefinition definition;public TriangulationTrack track;public bool friend,disabled;}
public class Body:UnityEngine.Object{
 public Vector3 value;public int reads;
 public Vector3 linearVelocity{get{reads++;return value;}}
}
public class Aircraft:Unit{public Body rb;public float radarAlt;public Transform transform=new Transform();public FactionHQ NetworkHQ=new FactionHQ();public Manager weaponManager=new Manager();
}
namespace CnoEvil.Core{public static class PortalMFDGraphics{public static UnityEngine.Color Missile=new UnityEngine.Color{a=1},Amber=new UnityEngine.Color{a=1};
 public static UnityEngine.UI.Image Box(string name,Transform p,Vector2 a,Vector2 b,Vector2 d,Color c){return new UnityEngine.UI.Image();}
}}
public class Manager:UnityEngine.Object{public Set[] hardpointSets={new Set()};}
public class Set{public List<Weapon> weaponOptions=new List<Weapon>{new Weapon()};}
public class Weapon:UnityEngine.Object{public WeaponInfo info=new WeaponInfo();}
public class WeaponInfo:UnityEngine.Object{public Role effectiveness=new Role(),targetRequirements=new Role();}
public class Role{public float antiAir=1,maxRange=5000;}
public class UnitDefinition:UnityEngine.Object{public GameObject unitPrefab=new GameObject();public string code="FS-12";public Sprite hostileIcon;}
public class GameAssets:UnityEngine.Object{public static GameAssets i=new GameAssets();public Sprite aircraftSprite=new Sprite{name="hudIcon_aircraft"};}
public enum CameraMode{cockpit}
public class CameraStateManager:UnityEngine.Object{public static CameraStateManager i=new CameraStateManager();public static CameraMode cameraMode;public Unit followingUnit;}
public class DynamicMap{public static bool mapMaximized;}
namespace NuclearOption.PhysicalHUD{public class PhysicalHUDRoot:UnityEngine.Object{public static PhysicalHUDRoot i=new PhysicalHUDRoot();public bool isActiveAndEnabled=true;public Aircraft CurrentAircraft;public PhysicalHUDRoot HUDOverlayCamera{get{return this;}}
 public PhysicalHUDRoot MainCamera{get{return this;}}
 public Transform transform=new Transform{right=new Vector3(1,0,0),up=new Vector3(0,1,0),forward=new Vector3(0,0,1)};
 public float fieldOfView=90;
 public List<Renderer> parts=new List<Renderer>();
 public void GetComponentsInChildren<T>(bool include,List<T> results){results.Clear();results.AddRange((List<T>)(object)parts);}
  public int projections;
 public float offsetX;
 public int unprojects;
 public Vector3 ViewportToWorldPoint(Vector3 v){unprojects++;return new Vector3((v.x-.5f)*2560-offsetX,(.5f-v.y)*1440,v.z);}
 public Vector3 WorldToViewportPoint(Vector3 v){projections++;return new Vector3(.5f+(v.x+offsetX)/2560,.5f-v.y/1440,v.z);}
}}
namespace CnoEvil.Patches{class UnitMapIcon_UpdateIcon_Patch{public static bool IsLocated(TriangulationTrack t){return t.located;}}}
public class Missile:Unit{}
public class Ship:Unit{}
namespace CnoEvil.Components{
 class FlightHUDEWIndicator:UnityEngine.Object{
  public GameObject gameObject=FlightHud.i.gameObject;
  public bool isActiveAndEnabled=true;
  Aircraft _aircraft;
  TMPro.TextMeshPro _physicalText;
  public FlightHUDEWIndicator(Aircraft ac,TMPro.TextMeshPro label){_aircraft=ac;_physicalText=label;}
 }
  public class RwrThreatEntry{public bool IsActiveSeeker;public float LastGuidanceTime=Time.time,SignalStrength01,RelativeBearing;public Vector3 LastDirection=new Vector3(0,0,1);public RwrThreatState State;public Unit EmitterUnit;}
 public class PhysRWRReceiver:UnityEngine.Object{
  public static PhysRWRReceiver current;
  public static PhysRWRReceiver Get(Aircraft ac){return current;}
  public bool isActiveAndEnabled=true,CanClassifyThreats=true;
  public Aircraft AttachedAircraft;
  public PhysRWRReceiver Capabilities{get{return this;}}
  public List<RwrThreatEntry> ActiveThreats=new List<RwrThreatEntry>();
  public Missile heard;
  public bool HearsMissile(Missile m){return heard==m;}
 }
 public struct GlobalPosition{
  public static Vector3 origin;
  Vector3 world;
  public static implicit operator GlobalPosition(Vector3 p){return new GlobalPosition{world=p};}
  public Vector3 ToLocalPosition(){return world-origin;}
 }
 public class MissileWarningModel{
  public bool Warned,HasKinematics,HasPosition=true;
  public float LastKnown=Time.time;
  public Missile Missile;public GlobalPosition Position;public Vector3 Velocity;
  public static bool KnowsRange(Aircraft ac,Missile m){
   var w=warnings[m];return w.HasKinematics && Time.time-w.LastKnown<=.4f;
  }
  public static Dictionary<Missile,MissileWarningModel> warnings;
  public static Dictionary<Missile,MissileWarningModel> GetWarnings(Aircraft ac){return warnings;}
 }
}
namespace CnoEvil.Core{
 public static class RwrStateLogic{public const float GuidanceHoldSeconds=3f;}
 public enum IdentTier{Low,Mid,High}public enum RwrThreatState{None,Search,Track,MissileGuidance}
 public class TriangulationTrack{public bool located=true,HasRecentPreciseContact=true,LastKnownFromFix;public float LastKnownTime=1,UncertaintyRadiusMeters=100;public Vector3 LastKnownGlobalPosition;public IdentTier tier=IdentTier.High;}
 class TargetIdentification{public static string GetLabel(Unit u,IdentTier t){return u.definition.code;}public static IdentTier GetTier(TriangulationTrack t){return t.tier;}}
 class ThreatClassification{public static bool IsTrackedThreat(Unit u,FactionHQ h){return !u.friend;}}
 class RWRTriangulationProcessor{public static bool TryPeekTrack(FactionHQ h,Unit u,out TriangulationTrack t){t=u.track;return t!=null;}}
}
namespace CnoExtensions{
 static class Instruments{
  public static string F(float n,string fmt){return n.ToString(fmt,System.Globalization.CultureInfo.InvariantCulture);}
  public static int reads,charge=82,selected=1;
  public static int ReadCM(Aircraft ac,int[] cm){
   reads++;cm[0]=48;cm[1]=charge;cm[2]=0;cm[3]=-1;return selected;
  }
 }
 class Fleet{public const int Ibis=11,Chicane=12,Tarantula=13;public static string[] Names={"FS-12","VT-7"};}
  class Panel:UnityEngine.Object{public static Panel steady,flash,flight;public GameObject gameObject=new GameObject();public Transform transform=new Transform();public int lines,text;public float first;public string label;
  public int reserved;
  public bool ReserveLabel(int target){
   if(reserved>=target)return false;
   reserved++;return true;
  }
 public static Color Green=new Color{a=1},Edge=Green,Dim=Green;
 public bool cockpit;
  public int ticks,rays,diamonds;
  public bool flightCue;
  public float warningSize;
  public int tips;
  public void Spearhead(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ink){
   tips++;
   if(Math.Abs((c-a).magnitude-15.3f)>.001 || Math.Abs((d-b).magnitude-22.1f)>.001)throw new Exception("spearhead scale");
   for(int i=0;i<3;i++){
    var mesh=new UnityEngine.UI.VertexHelper();
    HmdStroke.Tip(mesh,new Vector2(a.x,-a.y),new Vector2(b.x,-b.y),new Vector2(c.x,-c.y),new Vector2(d.x,-d.y),new Color32(255,99,89,102),.5f+i);
    if(mesh.triangles!=10)throw new Exception("spearhead geometry");
   }
  }
 public float rayStart,rayEnd;
 public float x,y,tx,ty;
 public void Arc(float x,float y,float r,float a,float b,Color ink,float w){}
 public static Panel Create(Transform a,object b,string name,Vector2 c,Vector2 d,float e,float f){var p=new Panel();if(name=="Launch")flash=p;else if(name=="Flight")flight=p;else steady=p;return p;}
 public float alpha,dimLength;
 public void Begin(float pixel=0){diamonds=ticks=rays=lines=text=0;label=null;dimLength=0;}public void End(){}
 public void Line(float a,float b,float c,float d,Color ink,float w=1,byte caps=3){
 if(cockpit){tx=(a+c)*.5f;ty=(b+d)*.5f;}
  if(cockpit&&w==4)ticks++;
  if(cockpit&&w==1.4f)diamonds++;
  if(cockpit&&(w==1.7f||w==2.4f)){rays++;rayStart=a;rayEnd=c;}
 float length=(float)Math.Sqrt((a-c)*(a-c)+(b-d)*(b-d));
 if(lines++==0)first=length;
 if(ink.a==.4f)dimLength+=length;else if(ink.a!=1)throw new Exception("alpha");
  if(!flightCue&&!cockpit&&(Math.Abs(a-450)>1280||Math.Abs(c-450)>1280||Math.Abs(b-450)>720||Math.Abs(d-450)>720))throw new Exception("offscreen stroke");}
  public void Center(float x,float y,float w,float h,string s,Color c){if(flightCue && y==586)warningSize=h;this.x=x;this.y=y;if(!cockpit&&!flightCue&&!(Math.Abs(x-450)+w/2<=1280 && Math.Abs(y-450)+h/2<=720))throw new Exception("offscreen ID");alpha=c.a;label=s;text++;}}
  class Test{
  static void Check(bool ok,string s){if(!ok)throw new Exception(s);}
 static void MaskTest(){
  var root=NuclearOption.PhysicalHUD.PhysicalHUDRoot.i;
  var mask=new HmdMask();var p=new Panel();var ink=new Color{a=1};
  // Exact binary viewport coordinates. Each row has overlapping pairs
  // plus a gap between pairs. Alternate flat and volumetric bounds.
  for(int row=0;row<8;row++)for(int col=0;col<8;col++){
   float x=-400+200*(col/2)+30*(col%2),y=180+28.125f*row;
   root.parts.Add(new Renderer{min=new Vector3(x,y,1),max=new Vector3(x+40,y+11.25f,1+col%2)});
  }
  root.projections=0;mask.Sample(1);
  int calls=root.projections;
  Check(calls==384,"flat and volumetric projection counts");
  for(int row=0;row<8;row++){
   float y=180+28.125f*row;
   foreach(float dy in new[]{-6f,0,17.25f,19f}){
    bool hit=dy<=17.25f;
    for(int dir=-1;dir<=1;dir+=2){
     p.Begin();mask.Line(p,-420*dir,y+dy,420*dir,y+dy,ink,2);
     Check(Math.Abs(p.dimLength-(hit?328:0))<.002,"merged fade boundary");
     if(row==7)Check(mask.Label(-400,y+dy+14,0,ink).a==(hit?.4f:1),"label boundary");
    }
   }
  }
  var timer=new System.Diagnostics.Stopwatch();
  for(int run=0;run<2;run++){
   double total=0;
   long start=GC.GetAllocatedBytesForCurrentThread();
   timer.Restart();
   for(int i=0;i<100000;i++){
    float x=(i*17%800)-400,y=(i*31%800)-400;
    p.Begin();mask.Line(p,x,y,x+(i%41)-20,y+(i%29)-14,ink,2);
    total+=p.dimLength;
   }
   timer.Stop();
   Check(start==GC.GetAllocatedBytesForCurrentThread(),"mask allocations");
   Check(Math.Abs(total-125101.2932)<.01,"pre-optimization fade replay");
   if(run==1)Console.WriteLine("Mask: {0} projections, 100000 strokes x 64 boxes, {1} ms, faded length {2:F4}",calls,timer.ElapsedMilliseconds,total);
  }
  for(int axes=0;axes<8;axes++){
   root.parts.Clear();mask.Clear();root.projections=0;
   int nx=1+(axes&1),ny=1+((axes>>1)&1),nz=1+((axes>>2)&1);
   root.parts.Add(new Renderer{min=new Vector3(200,225,1),max=new Vector3(200+40*(nx-1),225+45*(ny-1),nz)});
   mask.Sample(1);
   Check(root.projections==nx*ny*nz,"unique corners");
   Check(mask.Label(200+40*(nx-1),225+45*(ny-1),0,ink).a==.4f,"far corner");
   p.Begin();mask.Line(p,200,175,200,315,ink,2);
   Check(Math.Abs(p.dimLength-(12+45*(ny-1)))<.001,"vertical stroke");
   root.parts[0].min.z=-1;
   mask.Sample(1);
   Check(mask.Label(200,225,0,ink).a==1,"behind camera");
  }
  root.parts.Clear();
 }
 static void StrokeTest(){
  var mesh=new UnityEngine.UI.VertexHelper();
  foreach(float scale in new float[]{.5f,.75f,1,1.5f})
  for(int angle=0;angle<360;angle++)
  for(byte caps=0;caps<4;caps++){
   float rad=angle*Mathf.Deg2Rad;
   Vector2 axis=new Vector2(Mathf.Cos(rad),Mathf.Sin(rad));
   Vector2 n=new Vector2(-axis.y,axis.x)*Math.Max(1,.625f/scale);
   mesh.currentVertCount=mesh.triangles=0;
   HmdStroke.Emit(mesh,n,n+axis*120,n*(-1),new Color32(255,255,255,102),1/scale,caps);
   Check(mesh.currentVertCount==8 && mesh.triangles==6+2*(caps&1)+(caps&2),"stroke mesh");
   var v=mesh.vertices;
   float ramp=((v[4]-v[7]).magnitude-(v[0]-v[3]).magnitude)*scale*.5f;
   Check(Math.Abs(ramp-1)<.001,"edge width");
  }
  Console.WriteLine("5760 stroke geometry and alpha checks passed");
 }
 static void FleetTest(){
  // Fleet order, then the second EW-25 and VL-49 page widths.
  // CI-22, trainer and UH-90 use CNO 1.1.9 atlas dimensions.
  float[] widths={341,150f*1023/363-4,416,421.0692f,421.4847f,418.6519f,341,365.9895f,
                  475.3478f,415.6721f,507.4035f,341,341,446.106f,468.0052f,448.2908f};
  for(int i=0;i<widths.Length;i++){
   int model=i==14?7:i==15?13:i;
   float width=widths[i],height=model==0?690f*512/808-4:model==11?690f*385/538-4:
                             model==6?341:model==12?340.1016f:296;
   bool rotor=model>=11;
   float units=rotor?width/340:1,w=width/units,h=height/units;
   foreach(bool receiver in new[]{false,true}){
    var fit=new FleetLayout(model,receiver,w,h,w/2,Math.Min(width,height)/2-16,-2,units);
    Check(Math.Abs(fit.HeaderY*units-12)<.001 && Math.Abs(fit.HeaderBottom*units-22)<.001 &&
          Math.Abs(fit.HeaderTop+fit.HeaderBottom-2*fit.HeaderY)<.001,"native header alignment");
    Check(fit.Outer<w/2 && fit.Center-fit.Outer>0 && fit.Center+fit.Outer<h,"scope bounds "+i);
    // The fallback fixed-wing map uses the original 17-unit warning and side rails.
    Check(receiver||rotor ? fit.Center-fit.Outer>fit.HeaderBottom : fit.Center-fit.Radius>17,"header clearance "+i);
    if(!rotor){
     var map=new MapLayout(w,h);
     Check(map.Center-map.Radius>fit.HeaderBottom && map.Center+map.Radius<h && map.Radius<w/2,"09B bounds");
     Check(fit.Compact==(model==0||model==6),"compact mode");
    }
   }
  }
  for(int n=1;n<=15;n++){
   var s=new StationLayout(n,true,false,1);
   float step=s.Pitch*(s.Stagger?2:1);
   Check(s.Size>0 && step-22*s.Size>=2.199f && (!s.Stagger || 18-26*s.Size>=2.199f),"portrait selection clearance");
  }
  var fs=new StationLayout(7,false,true,199.35f/270);
  Check(!fs.Stagger && Math.Abs(fs.Size-fs.Pitch*199.35f/270/24)<.001,"FS-12 station scale");
  // 0 empty, 1 combined, 2 split.
  for(int l=0;l<=2;l++)for(int r=0;r<=2;r++){
   var bays=new BomberLayout(l==1,r==1,l==2,r==2);
   Check(bays.Left==((l==0?r:l)==1) && bays.Right==((r==0?l:r)==1),"SFB-81 independent racks");
  }
  Console.WriteLine("14 profiles, 16 page sizes: scope and header bounds, portrait brackets and FS-12 scale passed");
 }
  static void MapTest(){
  var panel=new Panel{cockpit=true};
  var center=new Vector2(450,450);
  var velocity=new Vector3(300,42,0);
  Check(!TrackVector.Fresh(100,96) && TrackVector.Fresh(100,96.01f) &&
        !TrackVector.Fresh(100,101) && !TrackVector.Fresh(1,0),"B3 timestamp gates");
  Check(TrackVector.Project(velocity,new Vector3(0,1,0),1).sqrMagnitude==0,"vertical nose");
  long startBytes=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<1800;i++){
   float angle=(i%360)*Mathf.Deg2Rad;
   var nose=new Vector3(.8f*Mathf.Sin(angle),.6f,.8f*Mathf.Cos(angle));
   float km=5*(1<<(i/360)),distance=125.5f*30*300/(km*1000);
   Vector2 projected=TrackVector.Project(velocity,nose,125.5f*30/(km*1000));
   Check(Math.Abs(projected.x-distance*Mathf.Cos(angle))<.001 &&
         Math.Abs(projected.y+distance*Mathf.Sin(angle))<.001,"vector rotation/scale");
   panel.Begin();
   TrackVector.Draw(panel,center,projected.normalized,projected.magnitude,11.4f,Panel.Green);
   Check(panel.lines==(km==80?0:km==40?4:5),"B3 tick count");
   if(panel.lines>0)Check(Math.Abs(panel.first-(distance-11.4f))<.001,"B3 ring gap");
  }
  Check(startBytes==GC.GetAllocatedBytesForCurrentThread(),"vector allocations");
  Console.WriteLine("1800 B3 vectors: heading, pitch, five scales, freshness and zero geometry allocations passed");
  PlayerSettings.unitSystem=PlayerSettings.UnitSystem.Metric;
  var fs=new MapLayout(421.4847f,296);
  Check(fs.Center==158 && fs.Radius==125.5f && fs.ReceiverRadius==fs.Radius,"FS-12 ring alignment");
  int layouts=0;
  foreach(float aspect in new float[]{.79f,1,1.23f,1.4f,1.41f,1.42f,1.57f,1.6f,1.7f})
   for(int height=220;height<=480;height++){
    float width=height*aspect;
    if(width<220)continue;
    var m=new MapLayout(width,height);
    if(aspect>=1.2f){
     float outer=m.ReceiverRadius+Math.Min(9,m.ReceiverRadius*.07f);
     float reach=outer*(float)Math.Sin(76*Math.PI/180);
     Check(m.ReceiverRadius<=m.Radius && m.Center-m.ReceiverRadius>=MapLayout.HeaderBottom+10 &&
           m.Center-reach>MapLayout.HeaderBottom+3.5f && m.Center+reach<height &&
           width/2-outer>=60,"wide RWR header and rail clearance");
    }
    Check(m.Radius>0 && m.Radius+4<Math.Min(m.Center-26,height-4-m.Center) &&
          m.Radius+4<width/2-4 && m.Rail>=m.Radius+11.99f,"TSD ring bounds");
    for(int j=0;j<=8;j++){
     float y=m.Near+(m.Far-m.Near)*j/8;
     float x=m.Reach(y);
     Check(Math.Abs(Math.Sqrt(x*x+y*y)-m.Rail)<.001 && width/2-x>=74*m.Scale,"TSD corner clearance");
    }
    float native=Math.Min(width,height)/2-16;
    foreach(float km in new float[]{5,10,20,40,80})
     foreach(float extent in new float[]{81920,163840}){
      float displayed=extent*(native/(km*1000))*(m.Radius/native);
      Check(Math.Abs(displayed-extent*m.Radius/(km*1000))<.002,"map scale");
     }
    layouts++;
   }
  var c=new MapCard();
  c.Read("FS-20 \nBRG 360\nRNG 19.2 km");
  Check(c.Name=="FS-20"&&c.Bearing=="BRG 000°"&&c.Range=="19.2 km","TSD card");
  c.Read("AIR 31%\nBRG 007\nRNG <10 km");
  Check(c.Name=="AIR 31%"&&c.Bearing=="BRG 007°"&&c.Range=="<10 km","TSD coarse fix");
  var readout=new Readout();
  Check(readout.WithUnit(0,DisplayUnits.Speed)=="0 KM/H" && DisplayUnits.Distance(40,true)=="40 KM","metric scale");
  Check(DisplayUnits.Air(100)==360 && DisplayUnits.Vertical(-1.5f)=="-1.5","metric velocity");
  PlayerSettings.unitSystem=PlayerSettings.UnitSystem.Imperial;
  Check(readout.WithUnit(0,DisplayUnits.Speed)=="0 KT" && DisplayUnits.Distance(40,true)=="21.6 NM","imperial scale");
  Check(DisplayUnits.Coarse("~2 km")=="~1.1 NM" && DisplayUnits.Coarse("<10 km")=="<5.4 NM","rounded range");
  Check(Math.Abs(DisplayUnits.Air(100)-194.384f)<.001f,"imperial velocity");
  PlayerSettings.unitSystem=PlayerSettings.UnitSystem.Metric;
  c.Read("UNK\nBRG ---\nRNG ---");
  Check(c.Name=="UNK"&&c.Bearing=="BRG --"&&c.Range=="--","TSD unlocated");
  c.Read(null);
  Check(c.Name=="--"&&c.Range=="--","TSD deselect");
  c.Read("bad data");
  Check(c.Name=="--"&&c.Range=="--","TSD malformed");
  c.Read("AIR\nBRG 056\nRNG 20 km");
  long before=GC.GetAllocatedBytesForCurrentThread();
  for(int n=0;n<10000;n++)c.Read("AIR\nBRG 056\nRNG 20 km");
  Check(GC.GetAllocatedBytesForCurrentThread()==before,"unchanged map card allocations");
  Console.WriteLine("{0} TSD layouts: corner clearance, range scaling, degraded tracks and cached target card passed",layouts);
 }
 // Exhaustive candidate scan from 0.5.0.25, including clamped repeats.
 static bool ReferencePlace(Vector2[] dirs,Vector2[] points,int n,Vector2 dir,float radius,
                             float min,float max,float gap,out Vector2 pos){
  pos=dir*Math.Min(max,Math.Max(min,radius));
  for(int i=0;i<n;i++){
   if((dir-dirs[i]).sqrMagnitude>.068149f)continue;
   for(int j=0;j<i;j++)
    if((dir-dirs[j]).sqrMagnitude<=.068149f && (dirs[i]-dirs[j]).sqrMagnitude<=.068149f)return false;
  }
  float best=-1;
  for(int trial=0;trial<=64 && best<gap*gap;trial++){
   int step=(trial+1)/2;
   float delta=(max-min)*step/32;
   var candidate=dir*Math.Min(max,Math.Max(min,radius+(trial%2==1?delta:-delta)));
   float clearance=float.MaxValue;
   for(int j=0;j<n;j++)clearance=Math.Min(clearance,(points[j]-candidate).sqrMagnitude);
   if(clearance>best){best=clearance;pos=candidate;}
  }
  return true;
 }
 static void LayoutEquivalence(){
  var rng=new System.Random(412);
  var layout=new MissileLayout();
  var dirs=new Vector2[16];var points=new Vector2[16];
  int attempts=0;
  for(int frame=0;frame<5000;frame++){
   layout.Clear();
   int n=0;
   bool cockpit=frame%2==0;
   float min=cockpit?.26f:36,gap=cockpit?.24f:35;
   for(int i=0;i<32 && n<16;i++){
    float angle=(frame%3==0?rng.Next(-16,17):rng.Next(360))*Mathf.Deg2Rad;
    var dir=new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
    float max=cockpit?.82f:dir.y<0 && Math.Abs(dir.x)<.53f?108:130;
    float radius=i%4==0?min:i%4==1?max:min+(max-min)*(float)rng.NextDouble();
    Vector2 expected,actual;
    bool accepted=ReferencePlace(dirs,points,n,dir,radius,min,max,gap,out expected);
    bool shown=layout.Place(dir,radius,min,max,gap,out actual);
    Check(accepted==shown && expected.x==actual.x && expected.y==actual.y,"missile layout equivalence");
    if(accepted){dirs[n]=dir;points[n++]=expected;}
    attempts++;
   }
  }
  Console.WriteLine("{0} missile placements matched exhaustive search exactly",attempts);
 }
 static void ScopeTest(){
  LayoutEquivalence();
  FleetTest();
  MapTest();
  for(int n=3500;n<=5200;n++){
   float width=n*.1f;
    var header=new ScopeHeader(width);
    Check(header.Half==Math.Min(80,width*.5f-130),"09B warning width");
    float offset=header.SideOffset;
    Check(offset-30>header.Half&&width*.5f-offset-30>59,"TSD side readouts");
   float half=(header.Cell-3)*.5f;
   Check(header.Search-half>51 && header.Search+half<header.Lock-half &&
         header.Lock+half<width*.5f-header.Half &&
         header.Guide-2*half>width*.5f+header.Half && header.Guide+2*half<width-59 &&
         header.Size>=8.5f,"header spacing");
  }
  Console.WriteLine("1701 wide RWR header widths passed");
  var layout=new MissileLayout();
  foreach(float max in new float[]{108,130,.82f}){
   float min=max>1?36:.26f,gap=max>1?35:.24f;
   for(int step=0;step<=100;step++){
    float r=min+(max-min)*step/100;
    Vector2 dir=new Vector2(0,-1),first,second,third;
    layout.Clear();
    Check(layout.Place(dir,r,min,max,gap,out first),"first missile");
    Check(layout.Place(dir,r,min,max,gap,out second)&&(first-second).magnitude>=gap &&
          second.x==0 && -second.y>=min && -second.y<=max,"second missile clearance");
    Check(!layout.Place(dir,max,min,max,gap,out third),"third missile hidden");
   }
  }
  Console.WriteLine("303 co-bearing missile pairs passed for cockpit and Q-4D");
  var own=new Aircraft();var p=new Panel{cockpit=true};var scope=new OpenScope();
  var b=new ContactBuffer{Classify=true};
  var track=new TriangulationTrack();
  var t=new RwrThreatEntry{State=RwrThreatState.MissileGuidance,EmitterUnit=new Aircraft{definition=new UnitDefinition(),track=track}};
  b.Add(new RwrThreatEntry{State=RwrThreatState.Search},"SAM");b.Add(t,"AIR");
  Action draw=()=>{p.Begin();scope.Resolve(own,b);scope.Draw(p,200,200,132,true);};
  draw();Check(p.label=="12"&&p.text==1,"guidance priority");
  track.located=false;draw();Check(p.label=="A","unlocated");
  track.located=true;track.tier=IdentTier.Mid;draw();Check(p.label=="A","class only");
  b.Classify=false;draw();Check(p.label=="U","unclassified");
  scope.Missile(0,1);draw();Check(p.label=="M"&&p.text==1,"missile priority");
  b.Classify=true;track.tier=IdentTier.High;
  Check(scope.Resolve(own,b)=="12","covered primary retains ID");
  b.Clear();
  for(int a=0;a<360;a++){
   scope.Clear();scope.Missile(a,0);draw();
   float u=Mathf.Sin(a*Mathf.Deg2Rad),v=-Mathf.Cos(a*Mathf.Deg2Rad);
   Check(p.text==1&&Math.Abs(p.x-200-34.32f*u)<.001&&Math.Abs(p.y-200-34.32f*v)<.001,"M bearing");
   Check(Math.Abs(p.tx-200-130*u)<.001&&Math.Abs(p.ty-200-130*v)<.001,"rim bearing");
   scope.Missile((a+15)%360,0);draw();
   Check(p.text==2&&p.ticks==2&&p.rays==2,"keep second missile");
   scope.Missile((a+7)%360,1);draw();
   Check(p.text==2&&p.ticks==2&&p.rays==2,"third in 15 degree cone");
   scope.Missile((a+359)%360,1);draw();
   Check(p.text==3,"16 degree span keeps third missile");
  }
  scope.Clear();scope.Missile(90,0);scope.Missile(90,1);draw();
  Check(p.text==2&&p.ticks==1&&p.rays==2,"stacked missile lines");
  scope.Clear();scope.Missile(90,0);
  b.Classify=true;
  b.Add(new RwrThreatEntry{State=RwrThreatState.Search,RelativeBearing=90},"NAV");
  draw();Check(p.text==2&&p.rays==1&&p.rayStart<248&&p.rayEnd>330,"continuous line behind N");
  b.Clear();
  scope.Clear();scope.Missile(float.NaN,0);draw();Check(p.text==0,"invalid bearing");
  Action salvo=()=>{
   scope.Clear();
   for(int j=0;j<100;j++)scope.Missile(90,.1f);
   scope.Missile(270,1);draw();
  };
  salvo();Check(p.text==3&&p.ticks==2&&p.rays==3,"distant bearing after 100 grouped returns");
  for(int i=0;i<20;i++)salvo();
  long baseline=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<1000;i++)salvo();
  long bytes=GC.GetAllocatedBytesForCurrentThread()-baseline;
  Check(bytes==0,"salvo allocations");
  Console.WriteLine("1000 x 101 missile inputs: distant bearing retained, zero allocations after warm-up (mock renderer)");
  scope.Clear();
  for(int i=0;i<24;i++)scope.Missile(i*15,.8f);
  draw();Check(p.text==16 && p.ticks==16,"visible symbol limit");
  scope.Clear();draw();Check(p.text==0,"stale returns");
  Console.WriteLine("Open scope: 360 missile bearings, identification, priority, crowding and reset passed");
 }
 static void ReadoutTest(){
  var f=new FlightSample();var ac=new Aircraft();
  Check(f.LoadText=="G 0.0" && f.PeakText=="MAX 0.0","initial G header");
  f.Load=-1.24f;f.Peak=4.26f;
  Check(f.LoadText=="G -1.2" && f.PeakText=="MAX 4.3","negative G header");
  f.Load=1.02f;
  Check(f.LoadText=="G +1.0" && f.PeakText=="MAX 4.3","positive G header");
  Check(FlightSample.Quantity(0)=="0" && FlightSample.Quantity(255)=="255" &&
        FlightSample.Quantity(750)=="750" && f.Reading(1)=="--","stores independent of RWR");
  for(int i=1;i<=7;i++)FlightSample.Quantity(i);
  long initial=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<10000;i++){
   Check(f.LoadText=="G +1.0" && f.PeakText=="MAX 4.3","unchanged G header");
   for(int j=1;j<=7;j++)Check(FlightSample.Quantity(j).Length==1,"station quantity");
  }
  Check(initial==GC.GetAllocatedBytesForCurrentThread(),"header and station allocations");
  Console.WriteLine("10000 steady G headers and seven station counts: zero allocations");
  var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=ac};
  var t=new RwrThreatEntry{EmitterUnit=new Ship(),State=RwrThreatState.Track,SignalStrength01=.625f};
  receiver.ActiveThreats.Add(t);
  f.SampleWarning(ac,false);
  Check(Instruments.reads==0,"no hidden CM scan");
  Check(FlightSample.Bearing(-1)=="359°"&&FlightSample.Bearing(359.9f)=="000°"&&
        FlightSample.Bearing(float.NaN)=="--","bearing wrap");
  Action step=()=>{
   f.SampleWarning(ac,false);
   for(int view=0;view<3;view++){
    f.Countermeasures(ac);
    Check(f.SelectedCM==1&&f.CMText(0)=="48"&&f.CMText(1,true)=="ECM 82%"&&f.CMText(1)=="82%"&&
          f.CMText(2,true)=="CHAFF 0"&&f.CMText(3)=="--","countermeasures");
    Check(f.SearchText=="SRCH 0"&&f.LockText=="LOCK 1"&&f.GuideText=="GUIDE 0"&&
          f.TrackText=="TRK  1"&&f.SourceText=="SRC  1"&&f.AirText=="AIR 0"&&
          f.SamText=="SAM 0"&&f.OtherText=="OTH 1"&&f.MissileText=="MSL 0"&&
          f.SignalText=="63%"&&f.Reading(f.Other)=="1","readouts");
   }
  };
  step();Check(Instruments.reads==1,"one scan shared across views");
  long baseline=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<10000;i++)step();
  long bytes=GC.GetAllocatedBytesForCurrentThread()-baseline;
  Check(bytes==0&&Instruments.reads==10001,"unchanged receiver text allocations or repeated scans");
  Instruments.selected=2;Instruments.charge=0;receiver.isActiveAndEnabled=false;
  f.SampleWarning(ac,false);f.Countermeasures(ac);
  Check(f.LockText=="LOCK --"&&f.SignalText=="--"&&f.CMText(1,true)=="ECM 0%"&&f.SelectedCM==2,"refresh with receiver off");
  Instruments.charge=-1;f.Countermeasures(new Aircraft());
  Check(f.CMText(1,true)=="ECM --","aircraft change");
  Console.WriteLine("10000 unchanged updates x 3 views: one CM read per update, zero allocations (mock receiver and stations)");
 }
 static void StabilityTest(){
  foreach(bool isDrone in new[]{false,true}){
   var own=new Aircraft();var f=new FlightSample{Enhanced=true};
   var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
   var drone=isDrone?new DroneRwr():null;
   var p=new Panel{cockpit=true};
   var ship=new RwrThreatEntry{EmitterUnit=new Ship(),RelativeBearing=40,SignalStrength01=.51f,State=RwrThreatState.Search};
   var air=new RwrThreatEntry{EmitterUnit=new Aircraft(),RelativeBearing=41,SignalStrength01=.5f,State=RwrThreatState.Search};
   receiver.ActiveThreats.Add(ship);receiver.ActiveThreats.Add(air);
   Action sample=()=>{
    f.SampleWarning(own,true,drone);p.Begin();
    if(isDrone)drone.DrawContacts(p,f.MissileAlert);
    else f.Picture.Draw(p,200,200,132,f.Flash);
   };
   sample();Check(p.label=="N"&&p.text==1,"first signal");
   for(int i=0;i<1000;i++){
    air.SignalStrength01=i%2==0?.53f:.50f;
    receiver.ActiveThreats.Reverse();sample();
    Check(p.text==1&&p.label=="N","no equal-level chatter");
    if(!isDrone){
     Check(f.Primary==ship && f.Kind=="NAV","stable primary");
     Check(f.Contacts.Items[0].Threat==(i%2==0?air:ship),"HMD order unmodified");
    }
   }
   air.SignalStrength01=.56f;sample();Check(p.label=="A","stronger emitter wins");
   ship.State=RwrThreatState.Track;sample();Check(p.label=="N","lock preempts search");
   air.State=RwrThreatState.MissileGuidance;air.SignalStrength01=.49f;
   sample();Check(p.label=="A","guidance preempts lock");
   receiver.CanClassifyThreats=false;sample();Check(p.label=="U","classification loss");
   receiver.CanClassifyThreats=true;receiver.ActiveThreats.Remove(air);
   sample();Check(p.text==1&&p.label=="N","immediate replacement after loss");
   receiver.isActiveAndEnabled=false;sample();Check(p.text==0,"clear retained identity");
   receiver.isActiveAndEnabled=true;air.State=ship.State;air.SignalStrength01=.52f;
   receiver.ActiveThreats.Add(air);sample();Check(p.label=="A","fresh ranking after recovery");
  }
  Console.WriteLine("2000 fluctuating cockpit/Q-4D samples: stable symbols, immediate escalation and loss, HMD priority unchanged");
 }
 static void EmitterTest(){
  var own=new Aircraft();var f=new FlightSample{Enhanced=true};
  var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
  var p=new Panel{cockpit=true};var drone=new DroneRwr();
  for(int j=0;j<100;j++)receiver.ActiveThreats.Add(new RwrThreatEntry{
   EmitterUnit=new Ship(),RelativeBearing=90,SignalStrength01=.9f,State=RwrThreatState.Search});
  receiver.ActiveThreats.Add(new RwrThreatEntry{
   EmitterUnit=new Ship(),RelativeBearing=270,SignalStrength01=.1f,State=RwrThreatState.Search});
  Action sample=()=>{
   f.SampleWarning(own,true);p.Begin();f.Picture.Draw(p,200,200,132,false);
   Check(f.Searches==101 && f.Contacts.Count==101 && p.text==2,"cockpit opposite emitter");
  };
  sample();
  var hmd=new HmdContacts();hmd.Sample(own,f.Contacts,null);
  Check(Panel.steady.text==1,"HMD stays within 24 candidates");
  hmd.Release();
  f.Enhanced=false;f.SampleWarning(own,true);
  Check(f.Contacts.Count==24,"HMD-only limit after switching pages");
  f.SampleWarning(own,false,drone);p.Begin();drone.DrawContacts(p,false);
  Check(p.text==2 && p.x<165,"Q-4D opposite emitter");
  f.Enhanced=true;
  for(int j=0;j<20;j++)sample();
  long baseline=GC.GetAllocatedBytesForCurrentThread();
  for(int j=0;j<1000;j++)sample();
  Check(GC.GetAllocatedBytesForCurrentThread()==baseline,"steady emitter allocations");
  receiver.ActiveThreats.Clear();
  for(int j=0;j<101;j++)receiver.ActiveThreats.Add(new RwrThreatEntry{
   EmitterUnit=new Missile(),RelativeBearing=j==100?270:90,SignalStrength01=j==100?.1f:.9f});
  f.SampleWarning(own,false,drone);p.Begin();drone.DrawContacts(p,true);
  Check(f.Missiles==101 && f.MissileWarningText=="MISSILE 101" && p.text==3 && p.rays==3 && p.x<165,"Q-4D opposite missile");
  Console.WriteLine("101 emitters: both scopes retain opposite bearing, HMD limit preserved, zero allocations after warm-up (mock renderer)");
 }
 static void ReceiverTest(){
  var own=new Aircraft();var f=new FlightSample{Enhanced=true};
  var receiver=new PhysRWRReceiver{AttachedAircraft=own};
  var panel=new Panel{cockpit=true};
  var guiding=new RwrThreatEntry{EmitterUnit=new Ship(),State=RwrThreatState.MissileGuidance};
  var seeker=new RwrThreatEntry{EmitterUnit=new Missile(),RelativeBearing=180,IsActiveSeeker=true};
  Action sample=()=>{f.SampleWarning(own,true);panel.Begin();f.Picture.Draw(panel,200,200,132,f.Flash);};
  for(int mode=0;mode<3;mode++){
   PhysRWRReceiver.current=receiver;receiver.AttachedAircraft=own;receiver.isActiveAndEnabled=true;
   receiver.ActiveThreats.Clear();sample();
   Check(f.HasReceiver&&f.SearchText=="SRCH 0"&&!f.MissileAlert&&panel.text==0,"clear");
   receiver.ActiveThreats.Add(guiding);receiver.ActiveThreats.Add(seeker);sample();
   Check(f.MissileAlert&&f.Guidance==1&&f.Missiles==1&&panel.text==2&&panel.ticks==1,"active");
   if(mode==0)PhysRWRReceiver.current=null;
   if(mode==1)receiver.isActiveAndEnabled=false;
   if(mode==2)receiver.AttachedAircraft=new Aircraft();
   sample();
   Check(!f.HasReceiver&&f.SearchText=="SRCH --"&&f.Reading(f.Tracks)=="--"&&f.Primary==null&&
         f.Contacts.Count==0&&panel.text==0&&panel.ticks==0&&!f.MissileAlert&&!f.Flash,"lost receiver");
  }
  f.Reset();Check(!f.HasReceiver&&f.Kind=="--","reset");
  Console.WriteLine("Receiver loss, recovery, ownership and warning reset passed");
 }
 static void WarningTest(Aircraft own){
  var msg=new TMPro.TextMeshPro();
  var home=new Vector3(-8,-490,4);
  msg.transform.position=home;
  FlightHud.i.ew=new CnoEvil.Components.FlightHUDEWIndicator(own,msg);
  var warning=new HmdWarning();
  warning.Bind(own);
  foreach(var s in new[]{"[ MISSILE ]","[ >> MISSILE << ]","[ PITBULL ]","[ >> PITBULL << ]"}){
   msg.text=s;warning.Frame(own);
   Check((msg.transform.position-new Vector3(0,136,4)).magnitude<.001 && msg.text==s,"native missile placement");
  }
  var camera=NuclearOption.PhysicalHUD.PhysicalHUDRoot.i;
  int writes=msg.transform.writes,unprojects=camera.unprojects;
  long bytes=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<10000;i++){
   camera.offsetX=(i&1)==0?.01f:-.01f;
   msg.text=(i&1)==0?"[ MISSILE ]":"[ >> MISSILE << ]";
   warning.Frame(own);
  }
  Check(msg.transform.writes==writes && camera.unprojects==unprojects &&
        GC.GetAllocatedBytesForCurrentThread()==bytes,"steady warning work");
  camera.offsetX=24;warning.Frame(own);
  Check(Math.Abs(msg.transform.position.x+24)<.001 && msg.transform.writes==writes+1,"camera movement");
  camera.offsetX=0;warning.Frame(own);
  Check(Math.Abs(msg.transform.position.x)<.001,"recenter warning");
  Console.WriteLine("Steady warning: 10000 frames, zero transform writes, inverse projections or mock allocations");
  msg.text="[ ECM ON ]";warning.Frame(own);
  Check(msg.transform.position==home,"restore non-missile EW");
  msg.text="[ MISSILE ]";warning.Frame(own);
  home.y-=7;msg.transform.position=home;warning.Frame(own);
  DynamicMap.mapMaximized=true;warning.Frame(own);DynamicMap.mapMaximized=false;
  Check(msg.transform.position==home,"restore changed compass offset");
  warning.Frame(own);warning.Bind(new Aircraft());
  Check(msg.transform.position==home,"restore on aircraft change");
  warning.Bind(own);warning.Frame(own);warning.Reset();
  Check(msg.transform.position==home,"restore on toggle");
  Console.WriteLine("CNO-EVIL warning: MISSILE, PITBULL, compass offset, map, aircraft and toggle passed");
 }
 static void MinimalHmdTest(){
  Panel.steady=Panel.flash=Panel.flight=null;
  var own=new Aircraft();
  own.transform.forward=new Vector3(0,0,1);
  var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
  receiver.ActiveThreats.Add(new RwrThreatEntry{EmitterUnit=new Aircraft(),State=RwrThreatState.Track,RelativeBearing=65});
  var missile=new RwrThreatEntry{EmitterUnit=new Missile(),IsActiveSeeker=true,RelativeBearing=-90};
  var f=new FlightSample{HmdMissiles=true};
  var h=new HmdContacts();
  MissileWarningModel.warnings=null;
  f.SampleWarning(own,false);
  for(int i=0;i<10;i++)h.Sample(own,null,null,f);
  Check(f.Contacts.Count==0 && !Panel.steady && !Panel.flash && Panel.flight.reserved==2,"no emitter preparation");
  h.Sample(own,null,null,f,8);
  Check(Panel.flight.label=="FLARE LOW"&&!h.HasContacts,"minimal low flares");
  var canvas=(Canvas)typeof(HmdContacts).GetField("canvas",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(h);
  f.MissileAlert=true;h.Sample(own,null,null,f);
  Check(!canvas.enabled,"guidance text alone needs no overlay");
  h.Sample(own,null,null,f,0);
  Check(canvas.enabled && Panel.flight.label=="FLARE EMPTY","guidance with empty flares");
  receiver.ActiveThreats.Add(missile);
  f.SampleWarning(own,false);h.Sample(own,null,null,f,0);
  Check(f.Missiles==1 && f.Picture.MissileCount==1 && Panel.flight.tips==1 &&
        Panel.flight.text==2 && Panel.flight.label=="M" && !h.HasContacts,"minimal missile with RWR page closed");
  f.Enhanced=true;f.SampleWarning(own,false);h.Sample(own,null,null,f);
  Check(f.Contacts.Count==1 && f.Locks==1 && f.Picture.MissileCount==1 && Panel.flight.text==1 &&
        !Panel.steady && !Panel.flash && !h.HasContacts,"cockpit RWR independent of HMD contacts");
  h.Sample(own,f.Contacts,null,f);Check(h.HasContacts && Panel.steady.text==1,"opt-in while warning");
  var oldFlight=Panel.flight;
  h.Sample(own,null,null,f);
  Check(!h.HasContacts && oldFlight!=Panel.flight && Panel.flight.tips==1,"disable emitters during warning");
  h.Release();
  Console.WriteLine("Minimal HMD: independent cockpit RWR, flare and missile cues, opt-in and reset passed");
 }
 static void MissileFeedTest(){
  var own=new Aircraft();
  own.transform.position=new Vector3(120,500,-20);
  own.transform.forward=new Vector3(1,0,0);
  var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
  var m=new Missile();
  var w=new MissileWarningModel{Missile=m,Warned=true,HasKinematics=true,Position=new Vector3(120,500,9980)};
  var warnings=MissileWarningModel.warnings=new Dictionary<Missile,MissileWarningModel>{{m,w}};
  var f=new FlightSample{Enhanced=true};
  var p=new Panel{cockpit=true};
  Action sample=()=>{f.SampleWarning(own,false);p.Begin();f.Picture.Draw(p,200,200,132,f.Flash);};
  sample();Check(f.MissileAlert&&f.Missiles==1&&p.text==1&&Math.Abs(p.x-128.72f)<.01,"relative warning bearing");
  GlobalPosition.origin=new Vector3(5000,0,20000);
  own.transform.position=new Vector3(-4880,500,-20020);
  sample();Check(p.text==1&&Math.Abs(p.x-128.72f)<.01,"origin shift preserves missile geometry");
  GlobalPosition.origin=new Vector3();own.transform.position=new Vector3(120,500,-20);
  w.LastKnown=Time.time-.41f;sample();
  Check(f.MissileAlert&&f.Missiles==1&&p.text==0,"held warning loses stale geometry");
  w.LastKnown=Time.time;w.HasPosition=false;sample();
  Check(f.Missiles==1&&p.text==0,"missing position");
  w.HasPosition=true;m.disabled=true;sample();
  Check(!f.MissileAlert&&f.Missiles==0&&p.text==0,"destroyed missile");
  m.disabled=false;
  receiver.heard=m;sample();
  Check(f.MissileAlert && f.Missiles==1 && f.MissileText=="MSL 1" && p.text==0,"illuminator warning, no seeker bearing");
  var drone=new DroneRwr();
  f.SampleWarning(own,false,drone);p.Begin();drone.DrawContacts(p,true);
  Check(f.Missiles==1 && p.text==0,"Q-4D illuminator count without invented direction");
  receiver.ActiveThreats.Add(new RwrThreatEntry{EmitterUnit=m,RelativeBearing=90,IsActiveSeeker=true});
  sample();Check(f.Missiles==1&&p.ticks==1&&p.x>200,"fresh seeker wins");
  f.SampleWarning(own,false,drone);p.Begin();drone.DrawContacts(p,true);
  Check(f.Missiles==1 && p.text==1 && p.x>165 && p.rays==1 &&
    Math.Abs(p.rayStart-p.x-16)<.001 && Math.Abs(p.rayEnd-315)<.001,"Q-4D seeker handoff and bearing");
  long before=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<10000;i++){receiver.heard=i%2==0?m:null;sample();Check(f.Missiles==1 && p.text==1,"handoff total");}
  Check(GC.GetAllocatedBytesForCurrentThread()==before,"warning handoff allocations");
  receiver.heard=null;sample();Check(f.Missiles==1&&p.ticks==1&&p.x<200,"expired seeker handoff");
  receiver.ActiveThreats.Clear();
  var other=new Missile();
  warnings.Add(other,new MissileWarningModel{Missile=other,Warned=true,HasKinematics=true,Position=w.Position});
  sample();Check(f.Missiles==2&&p.ticks==1&&p.text==2,"same direction distinct missiles");
  warnings.Remove(other);
  w.Position=new Vector3(120,1250,-20);sample();
  Check(f.MissileAlert&&f.Missiles==1&&p.ticks==0&&p.text==0,"vertical warning");
  w.Position=new Vector3(float.NaN,0,0);sample();Check(p.text==0,"invalid warning geometry");
  w.HasKinematics=false;sample();Check(f.MissileAlert&&f.Missiles==1&&p.text==0,"held count without kinematics");
  w.HasKinematics=true;w.Warned=false;sample();Check(!f.MissileAlert&&f.Missiles==0,"unwarned");
  MissileWarningModel.warnings=null;
  var guide=new RwrThreatEntry{EmitterUnit=new Ship(),State=RwrThreatState.MissileGuidance,LastGuidanceTime=10};
  receiver.ActiveThreats.Add(guide);
  Time.time=10;sample();Check(f.MissileAlert&&p.ticks==0&&f.Missiles==0&&f.MissileWarningText=="MISSILE","guidance alone");
  Time.time=12.99f;sample();Check(f.MissileAlert,"guidance hold");
  Time.time=13;sample();Check(!f.MissileAlert,"retained strobe cannot extend guidance");
  guide.LastGuidanceTime=13;sample();Check(f.MissileAlert,"new guidance ping without state transition");
  guide.State=RwrThreatState.Track;sample();Check(!f.MissileAlert,"receiver downgrade");
  guide.State=RwrThreatState.MissileGuidance;guide.EmitterUnit.disabled=true;sample();
  Check(!f.MissileAlert&&f.Guidance==0&&p.text==0,"destroyed emitter");
  Time.time=0;
  Console.WriteLine("Missile feed handoff, origin shift, freshness, destroyed units and 3 s guidance passed");
 }
  static void DroneIdTest(){
   var own=new Aircraft();
   var receiver=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
   var track=new TriangulationTrack();
   var air=new Aircraft{definition=new UnitDefinition(),track=track};
   var t=new RwrThreatEntry{EmitterUnit=air,RelativeBearing=90,SignalStrength01=.64f,State=RwrThreatState.Track};
   receiver.ActiveThreats.Add(t);
   var f=new FlightSample();var drone=new DroneRwr();var p=new Panel{cockpit=true};
   Action sample=()=>{f.SampleWarning(own,false,drone);p.Begin();drone.DrawContacts(p,f.MissileAlert,own);};
   sample();Check(p.label=="12" && p.rays==1,"identified drone contact");
   track.located=false;sample();Check(p.label=="A","lost fix");
   track.located=true;track.tier=IdentTier.Mid;sample();Check(p.label=="A","class only");
   track.tier=IdentTier.High;receiver.CanClassifyThreats=false;sample();Check(p.label=="U","classification unavailable");
   receiver.CanClassifyThreats=true;air.friend=true;sample();Check(p.label=="A","untracked emitter");
   air.friend=false;t.State=RwrThreatState.Search;sample();Check(p.rays==0&&p.label=="12","search only");
   long before=GC.GetAllocatedBytesForCurrentThread();
   for(int i=0;i<10000;i++)sample();
   Check(before==GC.GetAllocatedBytesForCurrentThread(),"Q-4D label allocations");
   t.SignalStrength01=float.PositiveInfinity;sample();
   Check(p.text==0 && f.SignalText=="--" && f.Signal<0,"invalid strength");
   t.EmitterUnit=new Missile();sample();Check(f.Missiles==1 && f.MissileAlert && p.rays==0,"count without false direction");
   Console.WriteLine("Q-4D identification, classification loss, rays and 10000 allocation-free label updates passed");
  }
  static void RotorTest(){
  PlayerSettings.unitSystem=PlayerSettings.UnitSystem.Imperial;
  var ac=new Aircraft{rb=new Body(),radarAlt=100};
  var m=new RotorMotion();
  ac.transform.forward=new Vector3(0,0,1);
  int n=0;
  foreach(float speed in new[]{0f,10f,13f,11f,8f}){
   ac.rb.value=new Vector3(0,1,speed/1.94384f);
   m.Ready=false;
   m.Read(ac);m.Read(ac);m.Read(ac);
   Check(m.Cruising==(n==2||n==3) && Math.Abs(m.Drift.y-speed)<.001f && m.Drift.x==0,"hover thresholds");
   Check(m.Vertical=="+197" && m.Altitude=="328" && ac.rb.reads==++n,"shared rotor motion");
  }
  ac.transform.forward=new Vector3(1,0,0);
  m.Ready=false;m.Read(ac);
  Check(Math.Abs(m.Drift.x+8)<.001f && m.Drift.y==0 && m.Heading.StartsWith("HDG 090"),"rotated drift");
  PlayerSettings.unitSystem=PlayerSettings.UnitSystem.Metric;
  m.Ready=false;m.Read(ac);
  Check(!m.Cruising && Math.Abs(m.Drift.x+8)<.001f && m.Vertical=="+1.0" && m.Altitude=="100" && m.GroundSpeed=="GS 15","metric rotor readings");
  ac.rb=null;m.Ready=false;m.Read(ac);
  Check(!m.Available && m.Vertical=="--" && m.GroundSpeed=="GS --","missing rotor body");
  Console.WriteLine("Rotor motion: three consumers, one velocity read, hover transitions, heading and loss passed");
 }
 static void CombatTest(){
  foreach(int count in new[]{0,16,64,101}){
   var own=new Aircraft();var sample=new FlightSample{Enhanced=true};
   var rx=PhysRWRReceiver.current=new PhysRWRReceiver{AttachedAircraft=own};
   for(int i=0;i<count;i++)rx.ActiveThreats.Add(new RwrThreatEntry{
    EmitterUnit=new Ship(),RelativeBearing=i*137%360,SignalStrength01=(i%20+1)*.05f,
    State=i%8==0?RwrThreatState.MissileGuidance:i%4==0?RwrThreatState.Track:RwrThreatState.Search});
   int missiles=count/8;
   for(int i=0;i<missiles;i++)rx.ActiveThreats.Add(new RwrThreatEntry{
    EmitterUnit=new Missile(),RelativeBearing=i*41%360,SignalStrength01=.9f});
   var panels=new[]{new Panel{cockpit=true},new Panel{cockpit=true},new Panel{cockpit=true}};
   foreach(int views in new[]{1,3}){
    Action tick=()=>{
     foreach(var t in rx.ActiveThreats)t.RelativeBearing=(t.RelativeBearing+.35f)%360;
     sample.SampleWarning(own,true);
     for(int i=0;i<views;i++){
      var p=panels[i];p.Begin();sample.Picture.Draw(p,200,200,132,false);
      Check(p.text==panels[0].text,"view mismatch");
     }
    };
    for(int i=0;i<50;i++)tick();
    Check(sample.Air+sample.Sam+sample.Other==count && sample.Missiles==missiles,"combat totals");
    var timer=new System.Diagnostics.Stopwatch();
    long start=GC.GetAllocatedBytesForCurrentThread();
    timer.Start();
    for(int i=0;i<2000;i++)tick();
    timer.Stop();
    long bytes=GC.GetAllocatedBytesForCurrentThread()-start;
    Check(bytes==0,"combat steady allocations");
    Console.WriteLine("Mock: {0} emitters + {1} missiles, {2} views: {3:F2} us/refresh, {4} bytes",count,missiles,views,timer.Elapsed.TotalMilliseconds/2,bytes);
   }
  }
 }
 static void DefenseTest(){
  var f=new FlightSample{MissileAlert=true,Missiles=2};
  var pic=f.Picture;pic.Beams=true;
  var own=new Aircraft();
  var p=new Panel{cockpit=true,flightCue=true};
  var mask=new HmdMask();var cues=new FlightCues();
  f.MissileAlert=false;
  p.Begin();cues.Draw(p,mask,f,9);
  Check(p.text==0 && p.lines==0,"no additional flight indicators");
  f.MissileAlert=true;
  for(int a=0;a<360;a++){
   pic.Clear();pic.Missile(a,.6f);pic.Missile(a,.4f);pic.ResolveMissiles();
   p.Begin();pic.Draw(p,200,200,132,a%2==0,true);
   Check(p.diamonds==2 && p.text==2,"shared perpendicular pair");
   Vector2 aim=new Vector2(p.tx-200,p.ty-200);
   Check(Math.Abs(Vector2.Dot(aim,pic.MissileDirection(0)))<.001,"perpendicular to missile");
   p.Begin();p.tips=0;cues.Draw(p,mask,f,6);
    Check(p.text==3 && p.label=="M" && p.lines==4 && p.tips==2,"two spearheads and flare warning");
    Check(Math.Abs(p.first-.85*Math.Sqrt(16*16+14*14))<.001 && p.warningSize==0,"no duplicate warning; chevron scale");
   pic.Missile(a+45,.5f);pic.ResolveMissiles();
   p.Begin();pic.Draw(p,200,200,132,true,true);
   Check(p.diamonds==4,"two independent missile axes");
  }
  pic.Clear();f.Contacts.Add(new RwrThreatEntry{EmitterUnit=new Aircraft(),State=RwrThreatState.Track,RelativeBearing=30},"AIR");
  pic.Resolve(own,f.Contacts);p.Begin();pic.Draw(p,200,200,132,true);
  Check(p.diamonds==2,"before launch lock reference");
  p.Begin();pic.Draw(p,200,200,132,true,true);
  Check(p.diamonds==0,"no invented missile direction");
  pic.Clear();p.Begin();pic.Draw(p,200,200,132,true);
  Check(p.diamonds==0 && p.text==0,"no stale beam");
  Console.WriteLine("Defense: 360 bearings, beam pairs, reduced salvo chevrons and HMD warning size passed");
 }
 static void IfritTest(){
  var plan=new FuelPlan();
  plan.Update(.5f,3000,1,120000,200,true);
  Check(plan.Flow=="60 KG/MIN" && plan.Level=="50%" && plan.Hours=="0:50" && plan.Margin=="+35.0 MIN","direct return with reserve");
  plan.Update(.1f,600,1,120000,200,false);
  Check(plan.Low && plan.Flow=="132 LB/MIN" && plan.Margin=="-5.0 MIN","imperial reserve deficit");
  plan.Update(.1f,600,1,-1,200,true);
  Check(plan.Margin=="--" && plan.Hours=="0:10","base unavailable");
  plan.Update(.1f,600,1,12000,0,true);
  Check(plan.Margin=="--","no groundspeed");
  plan.Update(.1f,600,0,12000,200,true);
  Check(plan.Margin=="--" && plan.Hours=="--" && plan.Flow=="--","refuel or no sample");
  Console.WriteLine("KR-67: fuel units, reserve and missing readings passed");
 }
 static void VortexTest(){
  float[] roots={49.25f,49,55.75f,65,65,55.75f,49,49.25f};
  for(int n=1;n<=16;n++){
   var layout=new StationLayout(n,false,false,1);
   for(int i=0;i<n;i++){
    float x=(i-(n-1)*.5f)*layout.Pitch,y=StationLayout.VortexRoot(x);
    Check(y==StationLayout.VortexRoot(-x) && y<68.76f-Math.Abs(x)*.055f,"Vortex connector");
    if(n==8)Check(Math.Abs(y-roots[i])<.2f,"Vortex artwork");
   }
  }
  Console.WriteLine("FS-20: connectors for 1-16 mounts passed");
 }
 static void FormationTest(){
  var layout=new HybridLabels();var ids=new object[16];
  var pos=new Vector2[16];var labels=new Vector2[32];var heights=new float[32];var widths=new float[32];
  for(int i=0;i<16;i++)ids[i]=new object();
  HybridLabels.Placement q;
  layout.Begin(210,132);
  layout.Reserve(new Vector2(30,40),10,10);
  Check(layout.Place(ids[0],new Vector2(30,40),true,1,8.91f,24,20,out q)&&!q.Leader&&
        q.Speed.x==30&&q.Altitude.x==30&&q.Speed.y<40&&q.Altitude.y>40,"B3 centered when clear");
  layout.Begin(210,132);
  Check(layout.Place(ids[1],new Vector2(45,50),false,1,7.695f,0,20,out q)&&!q.Leader&&q.Altitude.x==45,"altitude only");
  Check(!layout.Place(ids[1],Vector2.zero,false,1,7.695f,0,0,out q),"no stale labels");
   int cases=0;
   Check(HybridLabels.TextSize(true,100)==8.91f && HybridLabels.TextSize(false,100)==7.695f,"original text sizes");
   foreach(int selectedPercent in new[]{90,100,130})foreach(int otherPercent in new[]{90,100,130})
   foreach(int n in new[]{2,4,8,16})foreach(int edge in new[]{0,-1,1})
  foreach(float spacing in new[]{0f,5f,15f,28f})foreach(int pattern in new[]{0,1,2,3})
  foreach(float width in new[]{148f,210f})foreach(bool metric in new[]{true,false}){
   layout.Begin(width,132);
   for(int i=0;i<n;i++){
    float x=pattern==2?0:pattern==0?i%4:i,y=pattern==1?0:pattern==0?i/4:i;
    float dx=Math.Min(spacing,120f/n)*x;
    pos[i]=new Vector2(edge==0?dx:edge*(width-8-dx),-63+Math.Min(spacing,120f/n)*y);
    layout.Reserve(pos[i],i==0?10:6,i==0?10:6);
   }
   for(int i=0;i<n;i++){
     float size=HybridLabels.TextSize(i==0,i==0?selectedPercent:otherPercent);
     float sw=size*.31f*(metric?9:6)+1,aw=size*.31f*(metric?7:8)+1;
    Check(layout.Place(ids[i],pos[i],i==0,1,size,sw,aw,out q),"hybrid lost a pair");
    labels[2*i]=q.Speed;labels[2*i+1]=q.Altitude;
    widths[2*i]=sw;widths[2*i+1]=aw;heights[2*i]=heights[2*i+1]=size*.48f+1;
   }
   for(int i=0;i<2*n;i++){
    Check(Math.Abs(labels[i].x)+widths[i]<=width-3.99f&&Math.Abs(labels[i].y)+heights[i]<=132.01f,"labels within map");
    for(int j=0;j<i;j++){
     var diff=labels[i]-labels[j];
     Check(Math.Abs(diff.x)>=widths[i]+widths[j]-.001f||Math.Abs(diff.y)>=heights[i]+heights[j]-.001f,"overlapping readings");
    }
   }
   cases++;
  }
  var clock=new System.Diagnostics.Stopwatch();
  long bytes=GC.GetAllocatedBytesForCurrentThread();
  for(int frame=0;frame<=2000;frame++){
   layout.Begin(210,132);
   var point=new Vector2(35,-51);
   for(int i=0;i<16;i++)layout.Reserve(point,10,10);
   for(int i=0;i<16;i++){
    Check(layout.Place(ids[i],point,i==0,1,i==0?8.91f:7.695f,22,18,out q),"stacked formation");
    if(frame==0)labels[i]=q.Speed;
    else Check((q.Speed-labels[i]).sqrMagnitude<.001f,"stationary label moved");
   }
   if(frame==0)clock.Start();
  }
  clock.Stop();
  Check(bytes==GC.GetAllocatedBytesForCurrentThread(),"formation allocations");
  Console.WriteLine("Hybrid D: {0} formation cases, 16 coincident tracks {1:F2} us/layout, zero steady allocations",cases,clock.Elapsed.TotalMilliseconds*.5);
 }
 public static void Main(){
  foreach(int model in new[]{0,1,2,4,6}){
   for(int n=1;n<=16;n++){
    var layout=new StationLayout(n,model<=2,model==4,1);
    for(int i=0;i<n;i++){
     float x=layout.Offset(model,n,i),y=StationLayout.Root(model,x,0);
     Check(x==-layout.Offset(model,n,n-1-i) && (i==0||x>layout.Offset(model,n,i-1)),"station order");
     Check(y==StationLayout.Root(model,-x,0) && y<(model<=2?119.54f:model==4?68.76f:73)-Math.Abs(x)*.055f,"rear contour");
     if(n==6 && (model==1||model==2)){
      int pair=Math.Min(i,5-i);
      float expected=model==1?new float[]{94,62,176f/12}[pair]:new float[]{176f*5/12,44,176f/12}[pair];
      float root=model==1?new float[]{82,83,106}[pair]:new float[]{91,88,108}[pair];
      Check(Math.Abs(Math.Abs(x)-expected)<.01f && Math.Abs(y-root)<.2f,"Compass/Vagrant wing stations");
     }
    }
   }
  }
  Check(StationLayout.Root(0,75,0)<81 && StationLayout.Root(1,73,0)<83 &&
        StationLayout.Root(4,73,0)==54 && StationLayout.Root(6,77,0)<59,"clean wing connectors");
  VortexTest();
  FormationTest();
  IfritTest();
  DefenseTest();
  MaskTest();
  RotorTest();
  CombatTest();
  ReadoutTest();
  StabilityTest();
  EmitterTest();
   MinimalHmdTest();
   MissileFeedTest();
   DroneIdTest();
  ReceiverTest();
  ScopeTest();
 StrokeTest();
 var own=new Aircraft();var h=new HmdContacts();var b=new ContactBuffer{Classify=true};
  var quiet=new FlightSample();
  Panel.flight=null;
  int reserved=0;
  for(int i=0;i<15;i++){
   h.Sample(own,b,null,quiet);
   int total=Panel.steady.reserved+Panel.flash.reserved+(Panel.flight?Panel.flight.reserved:0);
   Check(!h.HasContacts && total-reserved<=1,"quiet HMD setup budget");
   reserved=total;
  }
  Check(reserved==7 && Panel.flight.reserved==2 && Panel.flash.reserved==1,"bounded HMD pools");
  long idle=GC.GetAllocatedBytesForCurrentThread();
  for(int i=0;i<10000;i++)h.Sample(own,b,null,quiet);
  Check(GC.GetAllocatedBytesForCurrentThread()==idle,"idle HMD allocations");
 var track=new TriangulationTrack();var def=new UnitDefinition();var t=new RwrThreatEntry{State=RwrThreatState.Search,EmitterUnit=new Aircraft{definition=def,track=track}};
  b.Add(t,"AIR");Action draw=()=>h.Sample(own,b,null);
  t.State=RwrThreatState.Track;draw();
  Check(h.HasContacts && Panel.steady.label=="12" && def.unitPrefab.scans==0,"lock ID without range scan");
  t.State=RwrThreatState.MissileGuidance;draw();
  Check(Panel.flash.label=="12" && def.unitPrefab.scans==0,"guidance without range scan");
  t.State=RwrThreatState.Search;track.HasRecentPreciseContact=false;draw();
  Check(def.unitPrefab.scans==0,"stale track without range scan");
  track.HasRecentPreciseContact=true;track.LastKnownFromFix=true;draw();
  Check(def.unitPrefab.scans==0,"bearing fix without range scan");
  track.LastKnownFromFix=false;
 track.LastKnownGlobalPosition=new Vector3(7000,0,0);draw();
 Check(Panel.steady.label=="12"&&Panel.steady.first==8&&Panel.steady.lines==1,"far");
 track.LastKnownGlobalPosition=new Vector3(5000,0,0);draw();Check(Panel.steady.first==4,"threshold");
  track.LastKnownGlobalPosition=new Vector3(4000,0,0);draw();Check(Panel.steady.lines==2&&Math.Abs(Panel.steady.first-16f/3)<.001,"inside");
  Check(def.unitPrefab.scans==1,"one deferred scan for eligible searches");
  h.Sample(own,null,null);Check(!h.HasContacts,"contact gap resets first sample");
 track.HasRecentPreciseContact=false;draw();Check(Panel.steady.first==4,"stale");
 track.tier=IdentTier.Mid;draw();Check(Panel.steady.label=="AIR","ident");
 var icon=UnityEngine.UI.Image.all.Find(v=>v.enabled && v.rectTransform.parent==Panel.steady.transform);
 Check(icon!=null && icon.sprite==GameAssets.i.aircraftSprite && !icon.raycastTarget,"native aircraft triangle");
 var aircraftEmitter=t.EmitterUnit;
 t.EmitterUnit=new Unit();b.Items[0].Label="RDR";draw();
 Check(!icon.enabled && Panel.steady.label=="RDR" && Panel.steady.lines==5,"hollow radar square plus search dot");
 b.Items[0].Label="SAM";draw();Check(!icon.enabled && Panel.steady.lines==9,"SAM not radar");
 t.EmitterUnit=new Ship();b.Items[0].Label="NAV";draw();
 Check(!icon.enabled && Panel.steady.label=="NAV" && Panel.steady.lines==9,"sea brackets");
 t.EmitterUnit=aircraftEmitter;b.Items[0].Label="AIR";
 b.Classify=false;draw();Check(Panel.steady.label=="U"&&!icon.enabled,"unclassified");
 t.State=RwrThreatState.Track;draw();Check(Math.Abs(Panel.steady.first-68f/3)<.001&&Panel.flash.text==0,"lock");
 t.State=RwrThreatState.MissileGuidance;draw();Check(Panel.steady.lines==1&&Panel.flash.label=="U","launch");
 var parts=NuclearOption.PhysicalHUD.PhysicalHUDRoot.i.parts;
 parts.Add(new Renderer{min=new Vector3(-10,-43,1),max=new Vector3(10,-41,1)});
 parts.Add(new Renderer{min=new Vector3(-10,-41,1),max=new Vector3(10,-39,1)});
 parts.Add(new Renderer{min=new Vector3(-10,43,1),max=new Vector3(10,48,1)});
 Time.unscaledTime=1;draw();
 Check(Math.Abs(Panel.steady.dimLength-16)<.001 && Panel.flash.alpha==.4f && Panel.flash.lines==10,"overlap");
 foreach(var part in parts)part.enabled=false;
 draw();Check(Panel.steady.dimLength==0&&Panel.flash.alpha==1,"restore");
 parts.Clear();Time.unscaledTime=2;
 t.EmitterUnit.friend=true;var canvas=(Canvas)typeof(HmdContacts).GetField("canvas",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(h);draw();Check(!canvas.enabled,"friend");
 t.EmitterUnit.friend=false;track.tier=IdentTier.High;b.Classify=true;
 var hudRoot=NuclearOption.PhysicalHUD.PhysicalHUDRoot.i;
  hudRoot.CurrentAircraft=own;CameraStateManager.i.followingUnit=own;
  WarningTest(own);
 t.LastDirection=new Vector3(.5f,.25f,1);draw();
 Check(Math.Abs(Panel.flash.x-810)<.01 && Math.Abs(Panel.flash.y-302)<.01 && icon.rectTransform.parent==Panel.flash.transform,"camera projection");
 hudRoot.fieldOfView=60;h.Frame(own);Check(Panel.flash.x>1000,"zoom between samples");
 hudRoot.fieldOfView=90;
 hudRoot.transform.right=new Vector3(0,0,-1);hudRoot.transform.forward=new Vector3(1,0,0);
 h.Frame(own);Check(Panel.flash.x<0 && Panel.flash.lines==4,"turn right moves cue to left edge");
 hudRoot.transform.right=new Vector3(1,0,0);hudRoot.transform.forward=new Vector3(0,0,1);
 hudRoot.transform.right=new Vector3(0,1,0);hudRoot.transform.up=new Vector3(-1,0,0);
 h.Frame(own);Check(Math.Abs(Panel.flash.x-630)<.01 && Math.Abs(Panel.flash.y-842)<.01,"roll and upright ID offset");
 hudRoot.transform.right=new Vector3(1,0,0);hudRoot.transform.up=new Vector3(0,1,0);
 hudRoot.transform.forward=new Vector3(0,.6f,.8f);hudRoot.transform.up=new Vector3(0,.8f,-.6f);
 t.LastDirection=hudRoot.transform.forward;draw();
 Check(Panel.flash.x==450 && Panel.flash.y==482,"look directly at elevated emitter");
 hudRoot.transform.up=new Vector3(0,1,0);hudRoot.transform.forward=new Vector3(0,0,1);
 t.LastDirection=new Vector3(0,0,-1);draw();
 Check(Panel.flash.x>1500 && Panel.flash.lines==4,"rear lock stays off center");
 t.LastDirection=new Vector3(float.NaN,0,0);draw();
 Check(Panel.flash.label=="12 AZ" && Panel.flash.y>1000,"bearing only");
 for(int i=-360;i<=360;i++){
  t.RelativeBearing=i;t.LastDirection=new Vector3(Mathf.Sin(i*Mathf.Deg2Rad),0,Mathf.Cos(i*Mathf.Deg2Rad));
  draw();Check(Panel.flash.text==1,"rotation");
 }
 var entries=new RwrThreatEntry[256];for(int i=0;i<256;i++)entries[i]=new RwrThreatEntry{EmitterUnit=new Aircraft{track=track,definition=def},RelativeBearing=i*47%360,SignalStrength01=i/256f,State=RwrThreatState.Search};
 foreach(var e in entries)e.LastDirection=new Vector3(Mathf.Sin(e.RelativeBearing*Mathf.Deg2Rad),0,Mathf.Cos(e.RelativeBearing*Mathf.Deg2Rad));
 Action step=()=>{b.Clear();b.Classify=true;foreach(var e in entries)b.Add(e,"AIR");b.Add(t,"AIR");draw();};
 for(int i=0;i<100;i++)step();Check(b.Count==24&&b.Items[0].Threat==t&&Panel.steady.text==7&&Panel.flash.text==1,"capacity");
 var clock=System.Diagnostics.Stopwatch.StartNew();long start=GC.GetAllocatedBytesForCurrentThread();
 for(int i=0;i<10000;i++)step();
 long alloc=GC.GetAllocatedBytesForCurrentThread()-start;clock.Stop();
 Check(alloc==0,"HMD refresh allocations");
 Console.WriteLine("Passed; 10000 x 257 simulated inputs, {0} ms, {1} allocated bytes (mock renderer)",clock.ElapsedMilliseconds,alloc);
 int beforeScans=def.unitPrefab.scans,projections=hudRoot.projections;
 start=GC.GetAllocatedBytesForCurrentThread();
 for(int i=0;i<10000;i++){
  float a=i*.01f;
  hudRoot.transform.forward=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
  hudRoot.transform.right=new Vector3(Mathf.Cos(a),0,-Mathf.Sin(a));
  h.Frame(own);
  Check(Panel.flash.text==1 && Panel.steady.text<=7,"turning contact limit");
 }
 Check(GC.GetAllocatedBytesForCurrentThread()==start && def.unitPrefab.scans==beforeScans && hudRoot.projections==projections,"camera-only work");
 DynamicMap.mapMaximized=true;h.Frame(own);Check(!canvas.enabled&&!h.HasContacts,"hide during map");
 Console.WriteLine("Open Corners: pitch, roll, zoom, rear, AZ, map and 10000 allocation-free camera updates passed");
 }}
}
