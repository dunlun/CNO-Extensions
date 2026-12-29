// Standalone mocks. The renderer and the collision checks come from Runtime.
using System;
using System.Collections.Generic;
using System.IO;
using System.Web.Script.Serialization;
using UnityEngine;

namespace UnityEngine {
    class Object {
        public static implicit operator bool(Object o){return o!=null;}
        public static void Destroy(object o){}
    }
    struct Vector2 {
        public float x,y;
        public Vector2(float x,float y){this.x=x;this.y=y;}
        public static readonly Vector2 zero=new Vector2(0,0);
        public float sqrMagnitude {get{return x*x+y*y;}}
        public float magnitude {get{return (float)Math.Sqrt(sqrMagnitude);}}
        public static Vector2 operator *(Vector2 a,float s){return new Vector2(a.x*s,a.y*s);}
        public static Vector2 operator +(Vector2 a,Vector2 b){return new Vector2(a.x+b.x,a.y+b.y);}
        public static Vector2 operator -(Vector2 a,Vector2 b){return new Vector2(a.x-b.x,a.y-b.y);}
        public static float Dot(Vector2 a,Vector2 b){return a.x*b.x+a.y*b.y;}
    }
    struct Color {public byte r;public static implicit operator Color(Color32 c){return new Color{r=c.r};}}
    struct Color32 {public byte r;public Color32(byte r,byte g,byte b,byte a){this.r=r;}}
    class Mathf {
        public const float Deg2Rad=.01745329252f;
        public static float Abs(float x){return Math.Abs(x);}
        public static float Min(float a,float b){return Math.Min(a,b);}
        public static float Max(float a,float b){return Math.Max(a,b);}
        public static float Cos(float a){return (float)Math.Cos(a);}
        public static float Sin(float a){return (float)Math.Sin(a);}
    }
    class Point:Object {
        public float x,z;
        public static int reads;
        public Point(float east,float north){x=east;z=north;}
        public Point GlobalPosition(){reads++;return this;}
    }
    class RectTransform:Object {
        public bool activeInHierarchy=true,activeSelf=true;
        public RectTransform gameObject {get{return this;}}
        public void SetActive(bool value){activeSelf=value;}
        public RectTransform parent;
        public int childCount,index;
        public int GetSiblingIndex(){return index;}
        public void SetAsLastSibling(){index=parent.childCount-1;}
        public Vector2 anchoredPosition;
        public struct Rotation {public float z,w;}
        public Rotation localRotation;
    }
    static class Time {public static float unscaledTime;}
    static class Debug {public static void LogWarning(string s){throw new Exception(s);}}
}

class Faction:UnityEngine.Object {public string name;}
class FactionHQ:UnityEngine.Object {
    public Faction faction;
    public FactionHQ(string name){faction=new Faction{name=name};}
    public bool ContainsAirbase(Airbase b){return b.listed && b.CurrentHQ==this;}
}
static class FactionHelper {public const string Boscali="Boscali",Primeva="Primeva";}
static class FactionRegistry {
    public static FactionHQ[] hqs={new FactionHQ("Boscali"),new FactionHQ("Primeva")};
    public static FactionHQ[] GetAllHQs(){return hqs;}
    public static Dictionary<string,Airbase> airbaseLookup=new Dictionary<string,Airbase>();
}
class Aircraft {public FactionHQ NetworkHQ=FactionRegistry.hqs[0];}
class Airbase:UnityEngine.Object {
    public class Runway {public Point Start,End;public bool Landing,Takeoff,Reversable;}
    public Runway[] runways;
    public bool listed=true,disabled,AttachedAirbase,BuiltIn=true,isActiveAndEnabled=true;
    public bool UnitDestroyed(){return false;}
    public FactionHQ CurrentHQ;
}

namespace CnoExtensions {
    class MapPosition {
        public Vector2 center;
        public Vector2 Offset(Aircraft a,float scale){return center*(-scale);}
    }
    class Panel:UnityEngine.Object {
        public float W,H,scale,firstWidth;
        public bool enabled=true;
        public int lines,dashes,triangles;
        public Vector2 first,second,firstDash;
        public byte ink;
        public RectTransform transform=new RectTransform();
        public RectTransform gameObject {get{return transform;}}
        public static Panel Create(RectTransform parent,object font,string title,Vector2 pos,Vector2 size,float w,float h){
            var p=new Panel{W=w,H=h,scale=size.x/w};
            p.transform.parent=parent;
            p.transform.index=parent.childCount++;
            return p;
        }
        public void Begin(){lines=dashes=triangles=0;}
        public void End(){}
        public void Triangle(Vector2 a,Vector2 b,Vector2 c,Color color){triangles++;}
        public void Line(float x,float y,float a,float b,Color color,float width){
            if(float.IsNaN(x+y+a+b+width)||float.IsInfinity(x+y+a+b+width))throw new Exception("invalid geometry");
            if(lines++==0){first=new Vector2(x,y);second=new Vector2(a,b);firstWidth=width;ink=color.r;}
            if(width==.75f && dashes++==0)firstDash=new Vector2(x,y);
        }
    }
    sealed partial class Instruments {
        class TrackLayer {
            public HybridLabels Layout=new HybridLabels();
            public List<int> Live=new List<int>();
        }
        class Symbol {public RectTransform Root=new RectTransform(),Lock=new RectTransform();}
        readonly List<Symbol> mapSymbols=new List<Symbol>();
        TrackLayer tracks;
        readonly Instruments Page;
        float RangeState=10,w=421.4847f,h=296,cy=158,nativeMapRadius=132,radius=125.5f,outer=114;
        bool rotor;
        object terrainDetail=new object();
        Instruments(){
            Page=this;
            Runways=new RunwaySurvey();
            runwayTerrain=new RectTransform{parent=new RectTransform()};
        }
        static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
        static Airbase.Runway Lane(float x,float z,float u,float v,bool landing=true){
            return new Airbase.Runway{Start=new Point(x,z),End=new Point(u,v),
                Landing=landing,Takeoff=true,Reversable=true};
        }
        void Exercise(){
            var ac=new Aircraft();
            var position=new MapPosition();
            var own=ac.NetworkHQ;
            var other=FactionRegistry.hqs[1];
            var main=Lane(0,4000,0,6000);
            var field=new Airbase{CurrentHQ=own,runways=new[]{null,new Airbase.Runway(),
                Lane(0,0,0,0),Lane(float.NaN,100,0,0),Lane(-4000,5000,4000,5000,false),
                Lane(-500,5000,500,5000),main,Lane(100,4000,100,5500)}};
            var lookup=FactionRegistry.airbaseLookup;
            lookup.Add("test",field);
            lookup.Add("disabled",new Airbase{CurrentHQ=own,disabled=true,runways=field.runways});
            lookup.Add("carrier",new Airbase{AttachedAirbase=true,CurrentHQ=other,runways=field.runways});
            lookup.Add("unlisted",new Airbase{CurrentHQ=other,listed=false,runways=field.runways});
            lookup.Add("unknown faction",new Airbase{CurrentHQ=new FactionHQ("other"),runways=field.runways});
            lookup.Add("custom unowned",new Airbase{BuiltIn=false,runways=field.runways});
            lookup.Add("invalid",new Airbase{runways=new[]{Lane(float.PositiveInfinity,0,5,0)}});
            Check(Runways.Read(own,0).Count==1,"field availability");
            DrawRunways(ac,position);
            Panel p=runwayPanel;
            Check(p.transform.parent==runwayTerrain && Math.Abs(p.scale*radius-nativeMapRadius)<.001f,"terrain inheritance");
            Check(p.ink==134 && p.dashes>0 && p.firstDash.y>p.first.y && p.firstWidth==4,"friendly/near end");
            Check(Math.Abs(p.first.y-h*.5f+50.2f)<.001f && Math.Abs(p.second.y-h*.5f+75.3f)<.001f,"endpoint scale");
            var strips=Runways.Read(own,0);
            var near=strips[0];near.Center=new Vector2(3000,0);
            strips.Add(near);
            DrawRunways(ac,position);
            Check(p.firstDash.x>w*.5f+30 && p.dashes<=21,"only nearest eligible guide");
            strips.RemoveAt(1);
            int sampled=Point.reads;
            var crew=new Instruments{Runways=Runways,RangeState=40};
            crew.DrawRunways(ac,position);
            Check(crew.runwayPanel.dashes==0 && Point.reads==sampled,"independent copilot zoom/shared survey");
            runwayTerrain.childCount+=2;
            position.center=new Vector2(0,10000);
            DrawRunways(ac,position);
            Check(p.firstDash.y<p.second.y && p.transform.index==2,"reciprocal end / layer order");
            main.Reversable=false;
            Time.unscaledTime=1;DrawRunways(ac,position);
            Check(p.firstDash.y>p.first.y,"one-way approach");
            field.CurrentHQ=other;
            Time.unscaledTime=2;DrawRunways(ac,position);
            Check(p.ink==255 && p.dashes==0 && p.triangles==2,"capture");
            ac.NetworkHQ=other;DrawRunways(ac,position);
            Check(p.ink==134 && p.dashes>0,"instant side change");
            field.CurrentHQ=null;
            Time.unscaledTime=3;DrawRunways(ac,position);
            Check(p.ink==196 && p.lines==2 && p.dashes==0,"neutral");
            field.CurrentHQ=other;field.listed=false;
            Time.unscaledTime=4;DrawRunways(ac,position);
            Check(!p.enabled,"lost membership");
            field.listed=true;
            Time.unscaledTime=5;
            position.center=Vector2.zero;
            tracks=new TrackLayer();tracks.Live.Add(1);
            tracks.Layout.Begin(w/2,132);
            tracks.Layout.Reserve(new Vector2(0,-62),25,6);
            DrawRunways(ac,position);
            Check(p.enabled && p.lines==0,"yields to contact readings");
            tracks=null;
            var item=new Symbol();item.Root.anchoredPosition=new Vector2(0,66);mapSymbols.Add(item);
            DrawRunways(ac,position);
            Check(p.lines==0,"yields to native contact without B3");
            mapSymbols.Clear();
            runwayTerrain.parent.localRotation=new RectTransform.Rotation{z=.70710678f,w=.70710678f};
            terrainDetail=null;
            rotor=true;w=340;radius=109;
            ReleaseRunways();DrawRunways(ac,position);
            Check(!p.gameObject.activeSelf && runwayPanel.dashes>0,"rotor and cleanup");
            runwayTerrain.activeInHierarchy=false;DrawRunways(ac,position);
            Check(!runwayPanel.enabled,"terrain off");
            runwayTerrain.activeInHierarchy=true;
            Runways=null;DrawRunways(ac,position);
            Check(runwayPanel==null,"disable");
            Console.WriteLine("Runways: fixed fields, capture, reciprocal, hidden data, pilot/copilot, rotor, masks and cleanup passed");
        }
        public class Example { public float[][] strips {get;set;} }
        static void Examples(string file){
            if(!File.Exists(file))return;
            string data=File.ReadAllText(file).Trim();
            var maps=new JavaScriptSerializer().Deserialize<Example[][]>(data.Substring(data.IndexOf('=')+1).TrimEnd(';'));
            var chart=new HybridLabels();
            var p=new Panel{W=421.4847f,H=296};
            var list=new List<Airstrip>(1);
            int fields=0,lanes=0,views=0;
            foreach(var map in maps)foreach(var example in map){
                fields++;lanes+=example.strips.Length;
                var options=new List<Airbase.Runway>();
                foreach(var s in example.strips){
                    var lane=Lane(s[0],s[1],s[2],s[3],s[6]==1);
                    lane.Reversable=s[5]==1;lane.Takeoff=s[7]==1;
                    options.Add(lane);
                }
                Airstrip strip;
                Check(Airstrip.TrySelect(options.ToArray(),FieldSide.Friendly,out strip),"missing field");
                list.Clear();list.Add(strip);
                foreach(float km in new float[]{5,10,20,40,80})for(int a=0;a<360;a+=5){
                    float k=125.5f/(km*1000),angle=a*Mathf.Deg2Rad;
                    Vector2 heading=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
                    Vector2 shift=strip.Axis*60-strip.Center*k;
                    chart.Begin(p.W*.5f,132);p.Begin();
                    RunwayMap.Draw(p,list,chart,shift,heading,125.5f,km);
                    Check(p.lines>=2 && p.firstWidth==4 && (p.dashes>0)==(km<=20&&strip.Landing),"range or approach");
                    Vector2 center=new Vector2(p.W*.5f,p.H*.5f)+strip.Center*k;
                    Check(((p.first+p.second)*.5f-center).magnitude<.002f &&
                          ((p.second-p.first)-strip.Axis*(strip.Length*k)).magnitude<.002f,"angle/length");
                    views++;
                }
            }
            Check(maps.Length==3 && fields==33 && lanes==44,"scene coverage");
            Console.WriteLine("Runways: {0} projections of {1} fields / {2} strips across three installed maps",views,fields,lanes);
        }
        static void Main(string[] args){
            new Instruments().Exercise();
            Examples(args[0]);
            var test=new Instruments();
            var pos=new MapPosition();var ac=new Aircraft{NetworkHQ=FactionRegistry.hqs[1]};
            test.DrawRunways(ac,pos);
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<10000;i++)test.DrawRunways(ac,pos);
            Check(start==GC.GetAllocatedBytesForCurrentThread(),"steady allocations");
            Console.WriteLine("Runways: 10,000 steady mock updates, zero allocations");
        }
    }
}
