using System;
using System.Collections.Generic;
using UnityEngine;

namespace CnoExtensions
{
    enum FieldSide { Unknown, Friendly, Enemy }

    // Global east / minus north, matching Panel's downward Y axis. Do not retain
    // local Unity coordinates across floating-origin changes.
    struct Airstrip
    {
        public Vector2 Center,Axis;
        public float Length;
        public bool Landing,Reversible;
        public FieldSide Side;

        public static bool TrySelect(Airbase.Runway[] lanes,FieldSide side,out Airstrip best){
            best=default(Airstrip);
            if(lanes==null)return false;
            foreach(var lane in lanes){
                if(lane==null || !(lane.Landing || lane.Takeoff) || !lane.Start || !lane.End ||
                   (!lane.Landing && best.Landing))continue;
                var start=lane.Start.GlobalPosition();
                var end=lane.End.GlobalPosition();
                var delta=new Vector2(end.x-start.x,start.z-end.z);
                float length=delta.magnitude;
                if(!(length>1 && length<float.MaxValue) ||
                   (best.Landing==lane.Landing && length<=best.Length))continue;
                best=new Airstrip{
                    Center=new Vector2(start.x,-start.z)+delta*.5f,Axis=delta*(1/length),
                    Length=length,Landing=lane.Landing,Reversible=lane.Reversable,Side=side
                };
            }
            return best.Length>0;
        }
    }

    // Shared by active pilot and copilot pages. Read the game's synchronized
    // fixed-field lists only. No unit search, clearance request or network call.
    sealed class RunwaySurvey
    {
        readonly List<Airstrip> strips=new List<Airstrip>(24);
        FactionHQ own;
        float next;
        public void Reset(){own=null;strips.Clear();next=0;}

        public List<Airstrip> Read(FactionHQ local,float now){
            if(!local){Reset();return strips;}
            if(local==own && now<next && next-now<=1)return strips;
            own=local;
            next=now+1;
            strips.Clear();
            // InfoPanel_Faction exposes the player's HQ and the opposing
            // Boscali / Primeva panel. Never infer hostility from a missing HQ.
            FactionHQ other=null;
            if(local.faction){
                string name=local.faction.name;
                string opponent=name==FactionHelper.Boscali?FactionHelper.Primeva:
                                name==FactionHelper.Primeva?FactionHelper.Boscali:null;
                if(opponent!=null)foreach(var hq in FactionRegistry.GetAllHQs()){
                    if(hq && hq!=local && hq.faction && hq.faction.name==opponent){other=hq;break;}
                }
            }
            foreach(var field in FactionRegistry.airbaseLookup.Values){
                if(!field || !field.isActiveAndEnabled || field.disabled || field.AttachedAirbase ||
                   field.UnitDestroyed() || field.runways==null || field.runways.Length==0)continue;
                var owner=field.CurrentHQ;
                FieldSide side=FieldSide.Unknown;
                if(owner){
                    // Skip unsynchronized or unlisted fields, including a
                    // capture between removal from one HQ and addition to another.
                    if((owner!=local && owner!=other) || !owner.ContainsAirbase(field))continue;
                    side=owner==local?FieldSide.Friendly:FieldSide.Enemy;
                }else if(!field.BuiltIn)continue;
                Airstrip strip;
                if(Airstrip.TrySelect(field.runways,side,out strip))strips.Add(strip);
            }
            return strips;
        }
    }

    // Draw in the terrain's coordinate system. Heading-up coordinates are
    // needed only for decluttering; the existing terrain transform moves the
    // finished mesh continuously between display updates.
    static class RunwayMap
    {
        public const float Width=4;
        static readonly Color Friend=new Color32(134,239,255,255);
        static readonly Color Enemy=new Color32(255,120,108,255);
        static readonly Color Unknown=new Color32(196,210,215,255);
        static readonly Color Shade=new Color32(3,25,33,255);

        static Vector2 Turn(Vector2 p,Vector2 heading){
            return new Vector2(p.x*heading.y+p.y*heading.x,p.y*heading.y-p.x*heading.x);
        }
        static void Line(Panel panel,Vector2 a,Vector2 b,Color ink,float width){
            panel.Line(a.x,a.y,b.x,b.y,ink,width);
        }
        static void Symbol(Panel panel,Vector2 p,Vector2 axis,float length,FieldSide side){
            const float edge=.6f;
            float half=length*.5f;
            Vector2 across=new Vector2(-axis.y,axis.x);
            Vector2 a=p-axis*half,b=p+axis*half;
            if(side==FieldSide.Unknown){
                Vector2 rail=across*((Width-edge)*.5f);
                Line(panel,a-rail,b-rail,Unknown,edge);
                Line(panel,a+rail,b+rail,Unknown,edge);
                return;
            }
            if(side==FieldSide.Enemy){
                float tip=Mathf.Min(Width*.5f,length*.21f);
                Vector2 l=a+axis*tip,r=b-axis*tip,wing=across*(Width*.5f);
                Line(panel,l,r,Enemy,Width);
                panel.Triangle(a,l-wing,l+wing,Enemy);
                panel.Triangle(b,r+wing,r-wing,Enemy);
                Vector2 cap=axis*Mathf.Min(edge,length*.11f);
                Line(panel,l+cap,r-cap,Shade,Width-2*edge);
                if(length>=2*Width)Line(panel,p-axis*(length*.17f),p+axis*(length*.17f),Enemy,.48f);
                return;
            }
            Line(panel,a,b,Friend,Width);
            Vector2 inset=axis*Mathf.Min(edge,length*.23f);
            Line(panel,a+inset,b-inset,Shade,Width-2*edge);
            if(length<Width)return;
            Vector2 bar=across*(Width*.5f),offset=axis*(half-Mathf.Min(1.56f,length*.21f));
            float thickness=Mathf.Min(edge,length*.095f);
            Line(panel,p-offset-bar,p-offset+bar,Friend,thickness);
            Line(panel,p+offset-bar,p+offset+bar,Friend,thickness);
        }

        public static void Draw(Panel panel,List<Airstrip> strips,HybridLabels mask,
                                Vector2 shift,Vector2 heading,float radius,float km){
            if(!(km>=5 && km<=80 && radius>0))return;
            float k=radius/(km*1000);
            Vector2 origin=new Vector2(panel.W*.5f,panel.H*.5f);
            float closest=float.MaxValue;
            Vector2 start=Vector2.zero,outward=Vector2.zero;
            foreach(var t in strips){
                Vector2 center=t.Center*k,rel=center+shift;
                Vector2 p=Turn(rel,heading),dir=Turn(t.Axis,heading);
                float length=t.Length*k,half=length*.5f;
                if(!mask.ClearStrip(p,dir,half,Width*.5f))continue;
                Symbol(panel,origin+center,t.Axis,length,t.Side);
                mask.Reserve(p,Mathf.Abs(dir.x)*half+Mathf.Abs(dir.y)*2+.5f,
                               Mathf.Abs(dir.y)*half+Mathf.Abs(dir.x)*2+.5f);
                if(km>20 || t.Side!=FieldSide.Friendly || !t.Landing || rel.sqrMagnitude>=closest)continue;
                closest=rel.sqrMagnitude;
                // Only a reversible runway can be approached from the far end.
                outward=t.Axis*(t.Reversible && Vector2.Dot(rel,t.Axis)<0?1:-1);
                start=center+outward*half;
            }
            if(closest==float.MaxValue)return;
            Vector2 direction=Turn(outward,heading);
            float end=5000*k;
            for(float d=1.5f;d<end;d+=3){
                float stop=Mathf.Min(end,d+1.5f);
                Vector2 mid=Turn(start+shift+outward*((stop+d)*.5f),heading);
                if(!mask.ClearStrip(mid,direction,(stop-d)*.5f,1))continue;
                Vector2 a=origin+start+outward*d,b=origin+start+outward*stop;
                Line(panel,a,b,Shade,1.65f);
                Line(panel,a,b,Friend,.75f);
            }
        }
    }
}
