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

    sealed class IfritDamage
    {
        // Only named structural parts on the Multirole1 prefab. Never include
        // attached weapons, accessories or generic children of another unit.
        readonly AeroPart[] parts;
        readonly int[] zones;
        readonly int[] states=new int[4];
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
        public IfritDamage(Aircraft ac){
            var all=ac.GetComponentsInChildren<AeroPart>(true);
            parts=new AeroPart[all.Length];zones=new int[all.Length];
            foreach(var part in all){
                if(!part || part.parentUnit!=ac)continue;
                int zone=Zone(part.name);
                if(zone<0)continue;
                parts[count]=part;zones[count++]=zone;
            }
        }
        int count;
        public static int Severity(float hp,bool detached){
            return detached || hp<=25?2:hp<100?1:0;
        }
        public void Draw(Panel p){
            Array.Clear(states,0,4);
            for(int i=0;i<count;i++){
                var part=parts[i];
                if(!part)continue;
                int zone=zones[i];
                states[zone]=Math.Max(states[zone],Severity(part.hitPoints,part.IsDetached()));
            }
            for(int i=0;i<4;i++){
                if(states[i]==0)continue;
                bool wing=i<2,bad=states[i]==2;
                float sign=i%2==0?-1:1;
                Color ink=bad?CnoEvil.Core.PortalMFDGraphics.Missile:CnoEvil.Core.PortalMFDGraphics.Amber;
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
