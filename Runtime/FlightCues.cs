using UnityEngine;

namespace CnoExtensions
{
    // Same 1440p reference coordinates and bearing convention as the A12 hooks.
    sealed class FlightCues
    {
        static readonly Color Amber=new Color32(255,202,96,255),
            Red=new Color32(255,99,89,255);
        readonly Vector2[] shown=new Vector2[16];
        const float ChevronScale=.85f;
        public void Draw(Panel p,HmdMask mask,FlightSample flight,int flares){
            if(flares>=0 && flares<=8)
                p.Center(150,930,240,26,flares==0?"FLARE EMPTY":"FLARE LOW",flares<=3?Red:Amber);
            if(!flight.MissileAlert)return;
            p.Center(450,586,240,32*.8f,flight.MissileWarningText,Red);
            var picture=flight.Picture;
            int used=0;
            for(int i=0;i<picture.MissileCount;i++){
                Vector2 d=picture.MissileDirection(i);
                Vector2 pos=d*292;
                for(int j=0;j<used;j++)
                    if((shown[j]-pos).sqrMagnitude<72*72){pos=d*198;break;}
                shown[used++]=pos;
                Vector2 n=new Vector2(-d.y,d.x);
                for(int k=0;k<2;k++){
                    Vector2 tip=pos-d*(18*ChevronScale*k);
                    for(int s=-1;s<=1;s+=2){
                        Vector2 wing=tip+d*(24*ChevronScale)+n*(15*ChevronScale*s);
                        mask.Line(p,tip.x,tip.y,wing.x,wing.y,Red,5*ChevronScale);
                    }
                }
                Vector2 m=pos+d*44;
                p.Center(450+m.x,450+m.y,54,32,"M",mask.Label(m.x,m.y,16,Red));
            }
        }
    }
}
