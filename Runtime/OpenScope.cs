using System;
using CnoEvil.Components;
using CnoEvil.Core;
using UnityEngine;

namespace CnoExtensions
{
    // Reserve the native title (x=5..51) and status chip (last 59 units).
    // Keep counters stationary when the central warning appears.
    struct ScopeHeader
    {
        public readonly float Half,Cell,Search,Lock,Guide,Size,SideOffset;
        public ScopeHeader(float width){
            float center=width*.5f;
            Half=Math.Min(80,Math.Max(26,center-130));
            // Midpoint between the title/button margin and the sloped
            // bracket at the text baseline (halfway down its 21% taper).
            SideOffset=(center+Half*.895f-52)*.5f;
            Cell=(center-Half-54)*.5f;
            Search=52+Cell*.5f;
            Lock=Search+Cell;
            Guide=(center+Half+width-59)*.5f;
            Size=Math.Min(11,(Cell-3)/4.1f);
        }
    }

    // Called in receiver priority order, before ordinary emitter decluttering.
    sealed class MissileLayout
    {
        readonly Vector2[] directions=new Vector2[16],positions=new Vector2[16];
        int count;
        public void Clear(){count=0;}

        static bool Near(Vector2 a,Vector2 b){
            // Squared chord for 15 degrees, including the boundary and north wrap.
            float x=a.x-b.x,y=a.y-b.y;
            return x*x+y*y<=.068149f;
        }
        float Clearance(Vector2 p,float best){
            float nearest=float.MaxValue;
            for(int i=0;i<count;i++){
                float x=positions[i].x-p.x,y=positions[i].y-p.y;
                float squared=x*x+y*y;
                // Adding more neighbours can only reduce the minimum.
                if(squared<=best)return squared;
                if(squared<nearest)nearest=squared;
            }
            return nearest;
        }
        public bool Place(Vector2 dir,float radius,float min,float max,float gap,out Vector2 pos){
            pos=dir*Math.Min(max,Math.Max(min,radius));
            // All three must fit in one 15-degree arc, not a +/-15-degree fan.
            for(int i=0;i<count;i++){
                if(!Near(dir,directions[i]))continue;
                for(int j=0;j<i;j++)
                    if(Near(dir,directions[j]) && Near(directions[i],directions[j]))return false;
            }
            float best=Clearance(pos,-1),required=gap*gap;
            bool atMax=radius>=max,atMin=radius<=min;
            // Only move along the actual bearing. Prefer outward on equal offsets.
            for(int step=1;step<=32 && best<required;step++){
                float delta=(max-min)*step/32;
                for(int sign=1;sign>=-1 && best<required;sign-=2){
                    if(sign>0?atMax:atMin)continue;
                    float trial=radius+delta*sign;
                    if(sign>0 && trial>=max)atMax=true;
                    if(sign<0 && trial<=min)atMin=true;
                    Vector2 candidate=dir*Math.Min(max,Math.Max(min,trial));
                    float clearance=Clearance(candidate,best);
                    if(clearance>best){best=clearance;pos=candidate;}
                }
                if(atMax && atMin)break;
            }
            directions[count]=dir;positions[count++]=pos;
            return true;
        }
    }

    // One normalized picture per receiver sample, shared by all cockpit pages.
    sealed class OpenScope
    {
        struct Mark {
            public Vector2 direction,position;
            public string id;
            public int level,trend;
        }
        readonly Mark[] marks=new Mark[16];
        readonly ScopeReturns missiles=new ScopeReturns();
        readonly Vector2[] rim=new Vector2[16];
        readonly MissileLayout layout=new MissileLayout();
        readonly EmitterOrder order=new EmitterOrder();
        public int PrimaryIndex { get; private set; }
        public void Forget(){order.Reset();}
        int count,rimCount;
        public bool Beams;
        public int MissileCount {get;private set;}
        public Vector2 MissileDirection(int i){return marks[i].direction;}
        Vector2 lockDirection;
        static readonly string[] codes=Codes();
        static string[] Codes(){
            var result=new string[Fleet.Names.Length];
            for(int i=0;i<result.Length;i++){
                string name=Fleet.Names[i];
                result[i]=name.Substring(name.LastIndexOf('-')+1);
            }
            return result;
        }
        public void Clear(){missiles.Clear();count=rimCount=MissileCount=0;lockDirection=Vector2.zero;}
        public void Missile(float bearing,float distance,int trend=0){
            if(!float.IsInfinity(distance))missiles.Add(bearing,.26f+.56f*Mathf.Clamp01(distance),4,"M",trend:trend);
        }
        static string Identify(Aircraft ac,ContactBuffer.Entry entry,bool classify){
            if(!classify)return "U";
            switch(entry.Label){
                case "SAM":return "S";
                case "NAV":return "N";
                case "AAA":return "G";
                case "AIR":break;
                case "RDR":return "R";
                default:return "U";
            }
            return AircraftId(ac,entry.Threat.EmitterUnit);
        }
        // Only called after the receiver has supplied the AIR classification.
        internal static string AircraftId(Aircraft ac,Unit unit){
            if(!ac)return "A";
            var hq=ac.NetworkHQ;
            TriangulationTrack track;
            if(hq && unit is Aircraft && unit.definition && ThreatClassification.IsTrackedThreat(unit,hq) &&
               RWRTriangulationProcessor.TryPeekTrack(hq,unit,out track) && track.LastKnownTime>0 &&
               CnoEvil.Patches.UnitMapIcon_UpdateIcon_Patch.IsLocated(track) && TargetIdentification.GetTier(track)==IdentTier.High){
                return ModelCode(unit,"A");
            }
            return "A";
        }
        // Call only after the caller has verified high-quality identification.
        internal static string ModelCode(Unit unit,string fallback){
            string name=TargetIdentification.GetLabel(unit,IdentTier.High);
            for(int i=0;i<codes.Length;i++)
                if(string.Equals(name,Fleet.Names[i],StringComparison.OrdinalIgnoreCase))return codes[i];
            return fallback;
        }
        bool Place(Vector2 direction,float distance,int level){
            Vector2 pos=direction*(.26f+.56f*distance);
            for(int j=0;j<count;j++){
                float x=marks[j].position.x-pos.x,y=marks[j].position.y-pos.y;
                if(x*x+y*y<.27f*.27f)return false;
            }
            marks[count++]=new Mark{position=pos,direction=direction,level=level,id="M"};
            return true;
        }
        public void ResolveMissiles(){
            count=rimCount=0;
            layout.Clear();
            for(int i=0;i<missiles.Count && count<marks.Length;i++){
                var entry=missiles[i];
                float a=entry.bearing*Mathf.Deg2Rad;
                Vector2 dir=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                Vector2 pos;
                if(!layout.Place(dir,entry.radius,.26f,.82f,.24f,out pos))continue;
                marks[count++]=new Mark{position=pos,direction=dir,level=4,id="M",trend=entry.trend};
                // Nearly identical directions share a tick but retain both M labels.
                int j=0;
                while(j<rimCount && (rim[j]-dir).sqrMagnitude>=.16f*.16f)j++;
                if(j==rimCount)rim[rimCount++]=dir;
            }
            MissileCount=count;
            lockDirection=Vector2.zero;
        }
        public string Resolve(Aircraft ac,ContactBuffer source){
            ResolveMissiles();
            string primary=null;
            order.BeginRanking();
            for(int i=0;i<source.Count;i++){
                var threat=source.Items[i].Threat;
                order.Add(i,threat.EmitterUnit,(int)threat.State,threat.SignalStrength01);
            }
            order.BeginVisible();
            PrimaryIndex=source.Count==0?-1:order[0];
            for(int i=0;i<source.Count && (i==0 || count<marks.Length);i++){
                var entry=source.Items[order[i]];
                var t=entry.Threat;
                float a=t.RelativeBearing*Mathf.Deg2Rad;
                int level=t.State==RwrThreatState.MissileGuidance?3:t.State==RwrThreatState.Track?2:1;
                if(float.IsNaN(t.SignalStrength01)||float.IsNaN(a)||float.IsInfinity(a))continue;
                float d=1-(float)Math.Sqrt(Math.Max(0,Math.Min(1,t.SignalStrength01)));
                var dir=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                if(i==0 && level==2)lockDirection=dir;
                bool visible=count<marks.Length && Place(dir,d,level);
                if(!visible && i!=0)continue;
                string id=Identify(ac,entry,source.Classify);
                if(visible){
                    marks[count-1].id=id;
                    order.Remember(t.EmitterUnit);
                }
                if(i==0 && entry.Label=="AIR" && id!="A" && id!="U")primary=id;
            }
            return primary;
        }
        static readonly Color Red=new Color32(255,99,89,255),Amber=new Color32(255,192,83,255);
        // Fixed for the lifetime of a fitted page. Keep these vertices out
        // of the mesh invalidated by moving contacts and flashing warnings.
        public static void DrawGrid(Panel ui,float x,float y,float r){
            float k=r/132;
            ui.Arc(x,y,r,0,360,Panel.Green,1.4f);
            ui.Arc(x,y,r*.5f,0,360,Panel.Edge,1);
            for(int i=0;i<12;i++){
                if(i==3||i==9)continue;
                float a=i*30*Mathf.Deg2Rad,u=Mathf.Sin(a),v=-Mathf.Cos(a),end=r-(i%3==0?10:5)*k;
                ui.Line(x+r*u,y+r*v,x+end*u,y+end*v,Panel.Dim);
            }
            ui.Line(x-6*k,y,x+6*k,y,Panel.Green);
            ui.Line(x,y-6*k,x,y+6*k,Panel.Green);
        }
        public void Draw(Panel ui,float x,float y,float r,bool flash,bool warning=false){
            float k=r/132;
            // Continuous rays beneath the glyphs. No knockout around other contacts.
            for(int i=count-1;i>=0;i--){
                Mark m=marks[i];
                if(m.level<2)continue;
                Vector2 dir=m.direction;
                Vector2 start=m.position*r+dir*((m.level==4?13:17)*k);
                ui.Line(x+start.x,y+start.y,x+dir.x*131*k,y+dir.y*131*k,m.level>=3?Red:Amber,1.7f*k);
            }
            for(int i=count-1;i>=0;i--){
                Mark m=marks[i];
                float u=x+r*m.position.x,v=y+r*m.position.y;
                Color ink=m.level>=3?Red:m.level==2?Amber:m.id=="U"?Panel.Dim:Panel.Green;
                if(m.level>1){
                    bool missile=m.level==4;
                    float gap=(missile?13:17)*k;
                    if(missile){
                        ui.Arc(u,v,gap,0,360,Red,2*k);
                        if(Beams && m.trend!=0){
                            Vector2 d=m.direction*(m.trend*k);
                            for(int s=-1;s<=1;s+=2)
                                ui.Line(u+d.x*16-s*d.y*5,v+d.y*16+s*d.x*5,u+d.x*21,v+d.y*21,Red,1.8f*k);
                        }
                    }else{
                        if(m.level==3 && !flash)ink=new Color32(209,76,68,255);
                        for(int s=-1;s<=1;s+=2){
                            ui.Line(u,v-gap,u+s*gap,v,ink,1.8f*k);
                            ui.Line(u,v+gap,u+s*gap,v,ink,1.8f*k);
                        }
                    }
                }
                ui.Center(u,v,34*k,(m.level==1?17:14)*k,m.id,ink);
            }
            for(int i=0;i<rimCount;i++){
                float dx=rim[i].x,dy=rim[i].y;
                if(Beams){
                    float angle=Mathf.Atan2(dy,dx)*Mathf.Rad2Deg;
                    ui.Arc(x,y,r-4*k,angle-8,angle+8,Red,4*k);
                    continue;
                }
                float tx=x+dx*(r-2*k),ty=y+dy*(r-2*k);
                ui.Line(tx-9*k*dy,ty+9*k*dx,tx+9*k*dy,ty-9*k*dx,Red,4*k);
            }
            if(!Beams)return;
            if(!warning && MissileCount==0 && lockDirection.sqrMagnitude>.9f)Beam(ui,x,y,k,lockDirection);
            for(int i=0;i<MissileCount;i++){
                Vector2 d=marks[i].direction;
                int j=0;
                while(j<i && Mathf.Abs(Vector2.Dot(d,marks[j].direction))<.99999f)j++;
                if(j==i)Beam(ui,x,y,k,d);
            }
        }
        static void Beam(Panel ui,float x,float y,float k,Vector2 d){
            for(int sign=-1;sign<=1;sign+=2){
                Vector2 axis=new Vector2(-d.y,d.x)*(sign*k);
                Vector2 mid=new Vector2(x,y)+axis*122;
                for(int s=-1;s<=1;s+=2){
                    Vector2 tip=mid+axis*(s*7);
                    ui.Line(tip.x,tip.y,mid.x+5*k*d.x,mid.y+5*k*d.y,Panel.Green,1.8f*k);
                    ui.Line(tip.x,tip.y,mid.x-5*k*d.x,mid.y-5*k*d.y,Panel.Green,1.8f*k);
                }
                ui.Line(x+axis.x*112,y+axis.y*112,x+axis.x*103,y+axis.y*103,Panel.Green,1.4f*k);
            }
        }
    }
}
