using System;
using CnoEvil.Components;
using CnoEvil.Core;
using UnityEngine;

namespace CnoExtensions
{
    // One normalized picture per receiver sample, shared by all cockpit pages.
    sealed class OpenScope
    {
        struct Mark {
            public Vector2 direction,position;
            public string id;
            public int level;
        }
        readonly Mark[] marks=new Mark[16];
        readonly Vector2[] bearings=new Vector2[16];
        readonly float[] distances=new float[16];
        readonly Vector2[] rim=new Vector2[16];
        int missiles,count,rimCount;
        // A radial line can be split at most once per other visible symbol.
        struct Segment {public Vector2 a,b;public int level;}
        readonly Segment[] lines=new Segment[16*16];
        int lineCount;
        static readonly string[] codes=Codes();
        static string[] Codes(){
            var result=new string[Fleet.Names.Length];
            for(int i=0;i<result.Length;i++){
                string name=Fleet.Names[i];
                result[i]=name.Substring(name.LastIndexOf('-')+1);
            }
            return result;
        }
        public void Clear(){missiles=count=rimCount=lineCount=0;}
        public void Missile(float bearing,float distance){
            if(float.IsNaN(distance)||float.IsInfinity(distance)||float.IsNaN(bearing)||float.IsInfinity(bearing))return;
            int i=missiles;
            while(i>0 && distances[i-1]>distance){
                if(i<distances.Length){distances[i]=distances[i-1];bearings[i]=bearings[i-1];}
                i--;
            }
            if(i==distances.Length)return;
            float a=bearing*Mathf.Deg2Rad;
            bearings[i]=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
            distances[i]=Math.Max(0,Math.Min(1,distance));
            if(missiles<distances.Length)missiles++;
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
            Unit unit=entry.Threat.EmitterUnit;
            var hq=ac.NetworkHQ;
            TriangulationTrack track;
            if(hq && unit is Aircraft && unit.definition && ThreatClassification.IsTrackedThreat(unit,hq) &&
               RWRTriangulationProcessor.TryPeekTrack(hq,unit,out track) && track.LastKnownTime>0 &&
               CnoEvil.Patches.UnitMapIcon_UpdateIcon_Patch.IsLocated(track) && TargetIdentification.GetTier(track)==IdentTier.High){
                string name=TargetIdentification.GetLabel(unit,IdentTier.High);
                for(int i=0;i<codes.Length;i++)
                    if(string.Equals(name,Fleet.Names[i],StringComparison.OrdinalIgnoreCase))return codes[i];
            }
            return "A";
        }
        bool Place(Vector2 direction,float distance,int level){
            Vector2 pos=direction*(.26f+.56f*distance);
            for(int j=0;j<count;j++)
                if((marks[j].position-pos).sqrMagnitude<.27f*.27f)return false;
            marks[count++]=new Mark{position=pos,direction=direction,level=level,id="M"};
            return true;
        }
        public string Resolve(Aircraft ac,ContactBuffer source){
            count=rimCount=lineCount=0;
            for(int i=0;i<missiles;i++){
                Place(bearings[i],distances[i],4);
                // A tick needs only its own width at the rim, even when two
                // circled M labels cannot fit near the center. Handles north wrap.
                int j=0;
                while(j<rimCount && (rim[j]-bearings[i]).sqrMagnitude>=.16f*.16f)j++;
                if(j==rimCount)rim[rimCount++]=bearings[i];
            }
            string primary=null;
            for(int i=0;i<source.Count && (i==0 || count<marks.Length);i++){
                var entry=source.Items[i];
                var t=entry.Threat;
                float a=t.RelativeBearing*Mathf.Deg2Rad;
                int level=t.State==RwrThreatState.MissileGuidance?3:t.State==RwrThreatState.Track?2:1;
                if(float.IsNaN(t.SignalStrength01))continue;
                float d=1-(float)Math.Sqrt(Math.Max(0,Math.Min(1,t.SignalStrength01)));
                bool visible=count<marks.Length && Place(new Vector2(Mathf.Sin(a),-Mathf.Cos(a)),d,level);
                if(!visible && i!=0)continue;
                string id=Identify(ac,entry,source.Classify);
                if(visible)marks[count-1].id=id;
                if(i==0 && entry.Label=="AIR" && id!="A" && id!="U")primary=id;
            }
            for(int i=count-1;i>=0;i--)if(marks[i].level>1)BuildLine(i);
            return primary;
        }
        void BuildLine(int index){
            Mark m=marks[index];
            Vector2 dir=m.direction;
            float start=m.position.magnitude+(m.level==4?13:17)/132f;
            const float end=131/132f;
            // Project each symbol's clearance circle onto this ray. Emit only
            // the gaps, so a line never strikes through an intervening label.
            for(int part=0;part<count && start<end;part++){
                float stop=end,resume=end;
                for(int j=0;j<count;j++){
                    if(index==j)continue;
                    Vector2 p=marks[j].position;
                    float along=p.x*dir.x+p.y*dir.y;
                    float across=p.x*dir.y-p.y*dir.x;
                    float clearance=(marks[j].level==4?15:19)/132f;
                    if(along+clearance<=start || Math.Abs(across)>=clearance)continue;
                    float half=(float)Math.Sqrt(clearance*clearance-across*across);
                    if(along+half<=start || along-half>=stop)continue;
                    stop=along-half;resume=along+half;
                }
                if(stop>start)lines[lineCount++]=new Segment{a=dir*start,b=dir*stop,level=m.level};
                start=resume;
            }
        }
        static readonly Color Red=new Color32(255,99,89,255),Amber=new Color32(255,192,83,255);
        public void Draw(Panel ui,float x,float y,float r,bool flash){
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
            for(int i=0;i<lineCount;i++){
                Segment s=lines[i];
                ui.Line(x+r*s.a.x,y+r*s.a.y,x+r*s.b.x,y+r*s.b.y,s.level>=3?Red:Amber,1.7f*k);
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
                float tx=x+dx*(r-2*k),ty=y+dy*(r-2*k);
                ui.Line(tx-9*k*dy,ty+9*k*dx,tx+9*k*dy,ty-9*k*dx,Red,4*k);
            }
        }
    }
}
