using System;
using System.Globalization;
using UnityEngine;

namespace CnoExtensions
{
    // Both gauges share the local aircraft's existing five-second fuel sample
    // and one-second friendly base lookup. Time is simulation time.
    sealed class FuelPlan
    {
        public string Level="--",Flow="--",Hours="--",Margin="--";
        public float Minutes=float.NaN;
        public bool Low;
        Readout level,flow;
        public void Update(float level01,float kg,float burn,float metres,float speed,bool metric){
            Level=level01>=0 && level01<=1?level.WithUnit(Mathf.RoundToInt(level01*100),"%"):"--";
            Low=level01>=0 && level01<=.15f;
            Flow=Hours=Margin="--";
            Minutes=float.NaN;
            if(!(kg>=0 && kg<1e7f && burn>.0001f && burn<1e5f))return;
            Flow=flow.WithUnit(Mathf.RoundToInt(burn*(metric?60f:132.27736f)),metric?" KG/MIN":" LB/MIN");
            float minutes=kg/(burn*60);
            if(!(minutes<6000))return;
            int whole=(int)minutes;
            Hours=(whole/60).ToString(CultureInfo.InvariantCulture)+":"+(whole%60).ToString("00",CultureInfo.InvariantCulture);
            if(!(metres>=0 && metres<1e7f && speed>5 && speed<1e4f))return;
            Minutes=minutes-metres/(speed*60)-5;
            Margin=Minutes.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture)+" MIN";
        }
    }

    sealed class StoresDamage
    {
        // Only named structural parts on verified prefabs. Never include
        // attached weapons, accessories or generic children of another unit.
        readonly int model;
        readonly AeroPart[] parts;
        readonly int[] zones;
        readonly int[] states=new int[5];
        static readonly string[] damaged={"L WING DMG","R WING DMG","L ENG DMG","R ENG DMG"};
        static readonly string[] critical={"L WING CRIT","R WING CRIT","L ENG CRIT","R ENG CRIT"};
        public static int Zone(string name){
            switch(name){
                case "wingRoot_L":case "wing1_L":case "wing2_L":case "wingtip_L":case "wing1_FL":case "wing2_FL":return 0;
                case "wingRoot_R":case "wing1_R":case "wing2_R":case "wingtip_R":case "wing1_FR":case "wing2_FR":return 1;
                case "engine_L":return 2;
                case "engine_R":return 3;
                default:return -1;
            }
        }
        static int RevokerZone(string name){
            switch(name){
                case "wing1a_L":case "wing1b_L":case "wing2_L":case "wingtip_L":case "aileron_L":case "flap_L":return 0;
                case "wing1a_R":case "wing1b_R":case "wing2_R":case "wingtip_R":case "aileron_R":case "flap_R":return 1;
                case "tail":case "vstab1":case "vstab2":case "rudder":return 2;
                default:return -1;
            }
        }
        static int VortexZone(string name){
            switch(name){
                case "wingRoot_L":case "wing1a_L":case "wing1b_L":case "wing2a_L":case "wing2b_L":
                case "wingtip_L":case "aileron_L":case "elevator_L":return 0;
                case "wingRoot_R":case "wing1a_R":case "wing1b_R":case "wing2a_R":case "wing2b_R":
                case "wingtip_R":case "aileron_R":case "elevator_R":return 1;
                case "tail_L":case "vstab_L":case "rudder_L":return 2;
                case "tail_R":case "vstab_R":case "rudder_R":return 3;
                case "engine":case "nozzle":return 4;
                default:return -1;
            }
        }
        public StoresDamage(Aircraft ac,int model){
            this.model=model;
            var all=ac.GetComponentsInChildren<AeroPart>(true);
            parts=new AeroPart[all.Length];zones=new int[all.Length];
            foreach(var part in all){
                if(!part || part.parentUnit!=ac)continue;
                int zone=model==4?RevokerZone(part.name):model==5?VortexZone(part.name):Zone(part.name);
                if(zone<0)continue;
                parts[count]=part;zones[count++]=zone;
            }
        }
        int count;
        public static int Severity(float hp,bool detached){
            return detached || hp<=25?2:hp<100?1:0;
        }
        // Coordinates measured on the 540 x 200 rear projection, relative
        // to its centerline. The lines share the original artwork's transform.
        static readonly Vector2[] wingEdge={
            new Vector2(102,128),new Vector2(242,131),new Vector2(253,136),
            new Vector2(247,141),new Vector2(241,139),new Vector2(157,139),
            new Vector2(161,157),new Vector2(106,159),new Vector2(100,143)
        };
        static readonly Vector2[] flapEdge={new Vector2(155,157),new Vector2(151,136),new Vector2(101,134)};
        static readonly Vector2[] finEdge={new Vector2(8,91),new Vector2(5,14),new Vector2(0,9)};
        static void Trace(Panel p,Vector2[] points,float sx,float top,Color ink){
            for(int j=1;j<points.Length;j++){
                Vector2 a=points[j-1],b=points[j];
                p.Line(142.5f+a.x*sx,top+a.y*.37f,142.5f+b.x*sx,top+b.y*.37f,ink,1.9f);
            }
        }
        static void Revoker(Panel p,int zone,bool bad,Color ink,float scale,float center){
            float sx=scale*.5f,top=center-37;
            if(zone==2){
                Trace(p,finEdge,sx,top,ink);Trace(p,finEdge,-sx,top,ink);
                p.Center(191,16,65,9.5f,bad?"TAIL CRIT":"TAIL DMG",ink);
                p.Line(163,16,155,16,ink,1.2f);
                p.Line(155,16,147,24,ink,1.2f);
                return;
            }
            float sign=zone==0?-1:1,x=142.5f+74*sign;
            Trace(p,wingEdge,sx*sign,top,ink);
            Trace(p,flapEdge,sx*sign,top,ink);
            p.Center(x,28,78,9.5f,bad?critical[zone]:damaged[zone],ink);
            p.Line(x,35,x,41,ink,1.2f);
            p.Line(x,41,x+9*sign,48,ink,1.2f);
        }
        // FS-20 labels share a side only when a wing and its fin are both hit.
        // Keep the gun badge at center and the hardpoints below the projection.
        void Vortex(Panel p,int zone,bool bad,Color ink){
            const float cx=142.5f;
            float s=zone%2==0?-1:1;
            if(zone==4){
                p.Line(cx-20.5f,41.5f,cx+20.5f,41.5f,ink,1.8f);
                p.Line(cx-20.5f,61,cx+20.5f,61,ink,1.8f);
                for(int j=-1;j<=1;j+=2)p.Line(cx+j*20.5f,41,cx+j*20.5f,61,ink,1.8f);
                p.Arc(cx,51.25f,10,0,360,ink,1.7f);
                string label=bad?"ENG CRIT":"ENG DMG";
                if(states[1]==0 && states[3]==0){
                    p.Center(246,20,65,9.5f,label,ink);
                    p.Line(246,27,211,27,ink,1.2f);
                    p.Line(211,27,165,43,ink,1.2f);
                }else{
                    p.Center(cx,31,49,8.5f,label,ink);
                    p.Line(cx,36,cx,41,ink,1.2f);
                }
            }else if(zone<2){
                bool both=states[zone+2]>0;
                float x=cx+s*99;
                p.Line(cx+s*36,43.75f,cx+s*122,46.5f,ink,1.8f);
                p.Line(cx+s*122,46.5f,cx+s*127,49.25f,ink,1.8f);
                p.Line(cx+s*127,49.25f,cx+s*49,48.5f,ink,1.8f);
                p.Line(cx+s*49,48.5f,cx+s*36,45.5f,ink,1.5f);
                p.Center(x,both?13:21,70,9.5f,bad?critical[zone]:damaged[zone],ink);
                float lead=both?cx+s*129:x;
                p.Line(lead,both?20:28,lead,36,ink,1.2f);
                p.Line(lead,36,lead+(both?-8:9)*s,45,ink,1.2f);
            }else{
                bool both=states[zone-2]>0;
                float x=cx+s*(both?94:104),y=both?32:20;
                p.Line(cx+s*32,42,cx+s*69,7,ink,1.9f);
                p.Line(cx+s*69,7,cx+s*73,6,ink,1.9f);
                p.Line(cx+s*73,6,cx+s*36,43.5f,ink,1.9f);
                p.Center(x,y,62,9.5f,zone==2?(bad?"L TAIL CRIT":"L TAIL DMG"):
                    (bad?"R TAIL CRIT":"R TAIL DMG"),ink);
                float elbow=cx+s*(both?57:69);
                p.Line(x,y+7,elbow,y+7,ink,1.2f);
                p.Line(elbow,y+7,cx+s*(both?45:57),y+1,ink,1.2f);
            }
        }
        public void Draw(Panel p,float scale,float center){
            Array.Clear(states,0,states.Length);
            for(int i=0;i<count;i++){
                var part=parts[i];
                if(!part)continue;
                int zone=zones[i];
                states[zone]=Math.Max(states[zone],Severity(part.hitPoints,part.IsDetached()));
            }
            for(int i=0;i<states.Length;i++){
                if(states[i]==0)continue;
                bool wing=i<2,bad=states[i]==2;
                float sign=i%2==0?-1:1;
                Color ink=bad?CnoEvil.Core.PortalMFDGraphics.Missile:CnoEvil.Core.PortalMFDGraphics.Amber;
                if(model==5){
                    Vortex(p,i,bad,ink);
                    continue;
                }
                if(model==4){
                    Revoker(p,i,bad,ink,scale,center);
                    continue;
                }
                // Rear.png: 270 x 74 at (142.5,43). Leave the gun at x=142.5
                // and all mount connectors above the damage layer.
                float x=142.5f+sign*(wing?108:45);
                p.Center(x,wing?27:16,wing?54:62,9,bad?critical[i]:damaged[i],ink);
                float mid=142.5f+sign*(wing?67:27);
                if(wing){
                    p.Line(x,33,x,52,ink,1.3f);
                    p.Line(142.5f+sign*45,53,142.5f+sign*126,55,ink,2.4f);
                    p.Line(mid-sign*22,60,mid,73,ink,2);
                    p.Line(mid,73,mid+sign*17,66,ink,2);
                }else{
                    p.Line(x,22,mid,42,ink,1.3f);
                    p.Line(mid-14,48,mid+14,48,ink,2);
                    p.Line(mid-14,59,mid+14,59,ink,2);
                }
                float y=wing?62:53;
                if(bad)for(int j=-1;j<=1;j+=2)p.Line(mid-4,y-j*4,mid+4,y+j*4,ink,2);
            }
        }
    }
}
