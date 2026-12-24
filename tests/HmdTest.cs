// Compile only with Runtime/HmdContacts.cs. These minimal substitutes exercise
// the contact selection and drawing commands without loading the game.
using System;
using System.Collections.Generic;
using UnityEngine;
using CnoEvil.Components;
using CnoEvil.Core;
namespace UnityEngine {
 public class Object {public static implicit operator bool(Object o){return o!=null;}public static void Destroy(object x){}}
 public struct Vector2{public float x,y;public Vector2(float x,float y){this.x=x;this.y=y;}public static Vector2 zero,one=new Vector2(1,1);public float sqrMagnitude{get{return x*x+y*y;}}public static Vector2 operator*(Vector2 v,float n){return new Vector2(v.x*n,v.y*n);}public static Vector2 operator-(Vector2 v,Vector2 u){return new Vector2(v.x-u.x,v.y-u.y);}}
 public struct Vector3{float x;public Vector3(float a,float b,float c){x=a;} public float magnitude{get{return Math.Abs(x);}} public Vector3 ToLocalPosition(){return this;}public static Vector3 operator-(Vector3 a,Vector3 b){return new Vector3(a.x-b.x,0,0);}public static bool operator!=(Vector3 a,Vector3 b){return a.x!=b.x;}public static bool operator==(Vector3 a,Vector3 b){return a.x==b.x;}public override bool Equals(object x){return false;}public override int GetHashCode(){return 0;}}
 public struct Color{public static implicit operator Color(Color32 x){return new Color();}}
 public struct Color32{public Color32(int a,int b,int c,int d){}}
 public static class Mathf{public const float Deg2Rad=.01745329252f;public static float Cos(float a){return (float)Math.Cos(a);}public static float Sin(float a){return (float)Math.Sin(a);}public static float Max(float a,float b){return Math.Max(a,b);}public static float Min(float a,float b){return Math.Min(a,b);}public static float Repeat(float a,float b){return a%b;}}
 public class GameObject:Object{public GameObject(params object[] o){}public T GetComponent<T>() where T:new(){return new T();}public T AddComponent<T>() where T:new(){return new T();}public void GetComponentsInChildren<T>(bool b,List<T> l){}}
 public class Transform{public Vector3 position,localScale;}public class RectTransform{}
 public class Canvas:Object{public RenderMode renderMode;public Transform transform=new Transform();public int sortingOrder;public bool enabled;public GameObject gameObject;}
 public class CanvasGroup{public float alpha;public bool blocksRaycasts;}
 public enum RenderMode{ScreenSpaceOverlay}
 public class Screen{public static int height=1440,width=2560;}public class Time{public static float unscaledTime;}
}
namespace TMPro{public class TMP_FontAsset{}}
public class FactionHQ:UnityEngine.Object{}
public class Unit:UnityEngine.Object{public UnitDefinition definition;public TriangulationTrack track;public bool friend;}
public class Aircraft:Unit{public Transform transform=new Transform();public FactionHQ NetworkHQ=new FactionHQ();public Manager weaponManager=new Manager();}
public class Manager:UnityEngine.Object{public Set[] hardpointSets={new Set()};}
public class Set{public List<Weapon> weaponOptions=new List<Weapon>{new Weapon()};}
public class Weapon:UnityEngine.Object{public WeaponInfo info=new WeaponInfo();}
public class WeaponInfo:UnityEngine.Object{public Role effectiveness=new Role(),targetRequirements=new Role();}
public class Role{public float antiAir=1,maxRange=5000;}
public class UnitDefinition:UnityEngine.Object{public GameObject unitPrefab=new GameObject();public string code="FS-12";}
public enum CameraMode{cockpit}
public class CameraStateManager:UnityEngine.Object{public static CameraStateManager i=new CameraStateManager();public static CameraMode cameraMode;public Unit followingUnit;}
public class DynamicMap{public static bool mapMaximized;}
namespace NuclearOption.PhysicalHUD{public class PhysicalHUDRoot:UnityEngine.Object{public static PhysicalHUDRoot i=new PhysicalHUDRoot();public bool isActiveAndEnabled=true;public Aircraft CurrentAircraft;public PhysicalHUDRoot HUDOverlayCamera{get{return this;}}}}
namespace CnoEvil.Patches{class UnitMapIcon_UpdateIcon_Patch{public static bool IsLocated(TriangulationTrack t){return t.located;}}}
namespace CnoEvil.Components{public class RwrThreatEntry{public float SignalStrength01,RelativeBearing;public RwrThreatState State;public Unit EmitterUnit;}}
namespace CnoEvil.Core{
 public enum IdentTier{Low,Mid,High}public enum RwrThreatState{None,Search,Track,MissileGuidance}
 public class TriangulationTrack{public bool located=true,HasRecentPreciseContact=true,LastKnownFromFix;public float LastKnownTime=1,UncertaintyRadiusMeters=100;public Vector3 LastKnownGlobalPosition;public IdentTier tier=IdentTier.High;}
 class TargetIdentification{public static string GetLabel(Unit u,IdentTier t){return u.definition.code;}public static IdentTier GetTier(TriangulationTrack t){return t.tier;}}
 class ThreatClassification{public static bool IsTrackedThreat(Unit u,FactionHQ h){return !u.friend;}}
 class RWRTriangulationProcessor{public static bool TryPeekTrack(FactionHQ h,Unit u,out TriangulationTrack t){t=u.track;return t!=null;}}
}
namespace CnoExtensions{
 class Fleet{public static string[] Names={"FS-12","VT-7"};}
 class Panel{public static Panel steady,flash;public GameObject gameObject=new GameObject();public Transform transform=new Transform();public int lines,text;public float first;public string label;
 public static Panel Create(Transform a,object b,string name,Vector2 c,Vector2 d,float e,float f){var p=new Panel();if(name=="Launch")flash=p;else steady=p;return p;}
 public void Begin(){lines=text=0;label=null;}public void End(){}
 public void Line(float a,float b,float c,float d,Color ink,float w=1){if(lines++==0)first=(float)Math.Sqrt((a-c)*(a-c)+(b-d)*(b-d));}
 public void Center(float x,float y,float w,float h,string s,Color c){if(x<38||x>602||y<20||y>620)throw new Exception("bounds");label=s;text++;}}
 class Test{
 static void Check(bool ok,string s){if(!ok)throw new Exception(s);}
 public static void Main(){
 var own=new Aircraft();var h=new HmdContacts();var b=new ContactBuffer{Classify=true};
 var track=new TriangulationTrack();var def=new UnitDefinition();var t=new RwrThreatEntry{State=RwrThreatState.Search,EmitterUnit=new Aircraft{definition=def,track=track}};
 b.Add(t,"AIR");Action draw=()=>h.Sample(own,b,null);
 track.LastKnownGlobalPosition=new Vector3(7000,0,0);draw();
 Check(Panel.steady.label=="12"&&Panel.steady.first==44,"far");
 track.LastKnownGlobalPosition=new Vector3(5000,0,0);draw();Check(Panel.steady.first==5,"threshold");
 track.LastKnownGlobalPosition=new Vector3(4000,0,0);draw();Check(Panel.steady.lines==12&&Panel.steady.first==10,"inside");
 track.HasRecentPreciseContact=false;draw();Check(Panel.steady.first==5,"stale");
 track.tier=IdentTier.Mid;draw();Check(Panel.steady.label=="AIR","ident");
 b.Classify=false;draw();Check(Panel.steady.label=="U","unclassified");
 t.State=RwrThreatState.Track;draw();Check(Panel.steady.first==138&&Panel.flash.text==0,"lock");
 t.State=RwrThreatState.MissileGuidance;draw();Check(Panel.steady.lines==1&&Panel.flash.label=="U","launch");
 t.EmitterUnit.friend=true;var canvas=(Canvas)typeof(HmdContacts).GetField("canvas",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(h);draw();Check(!canvas.enabled,"friend");
 t.EmitterUnit.friend=false;track.tier=IdentTier.High;b.Classify=true;
 for(int i=-360;i<=360;i++){t.RelativeBearing=i;draw();Check(Panel.flash.text==1,"rotation");}
 var entries=new RwrThreatEntry[256];for(int i=0;i<256;i++)entries[i]=new RwrThreatEntry{EmitterUnit=new Aircraft{track=track,definition=def},RelativeBearing=i*47%360,SignalStrength01=i/256f,State=RwrThreatState.Search};
 Action step=()=>{b.Clear();b.Classify=true;foreach(var e in entries)b.Add(e,"AIR");b.Add(t,"AIR");draw();};
 for(int i=0;i<100;i++)step();Check(b.Count==24&&b.Items[0].Threat==t&&Panel.steady.text==7&&Panel.flash.text==1,"capacity");
 var clock=System.Diagnostics.Stopwatch.StartNew();long start=GC.GetAllocatedBytesForCurrentThread();
 for(int i=0;i<10000;i++)step();
 long alloc=GC.GetAllocatedBytesForCurrentThread()-start;clock.Stop();
 Console.WriteLine("Passed; 10000 x 257 simulated inputs, {0} ms, {1} allocated bytes (mock renderer)",clock.ElapsedMilliseconds,alloc);
 }}
}
