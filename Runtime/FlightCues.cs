using UnityEngine;

namespace CnoExtensions
{
    // Same 1440p reference coordinates and bearing convention as the A12 hooks.
    sealed class FlightCues
    {
        static readonly Color Green=new Color32(151,255,175,255),Amber=new Color32(255,202,96,255),
            Red=new Color32(255,99,89,255);
        readonly Vector2[] ticks=new Vector2[13],shown=new Vector2[16];
        Readout roll,height;
        string lastHeight,radarText;
        public FlightCues(){
            for(int i=0;i<ticks.Length;i++)ticks[i]=Direction((i-6)*10);
        }
        static Vector2 Direction(float degrees){
            float angle=degrees*Mathf.Deg2Rad;
            return new Vector2(Mathf.Sin(angle),-Mathf.Cos(angle));
        }
        public static float Bank(float rightY,float upY){
            return rightY*rightY+upY*upY>1e-6f?Mathf.Atan2(-rightY,upY)*Mathf.Rad2Deg:float.NaN;
        }
        public static bool Warn(float metres,float threshold,bool landed,bool hover){
            return metres>=0 && metres<threshold && !landed && !hover;
        }
        public void Draw(Panel p,HmdMask mask,FlightSample flight,float bank,float altitude,bool low,int flares){
            if(!float.IsNaN(bank)){
                for(int i=0;i<ticks.Length;i++){
                    Vector2 t=ticks[i];
                    float end=i%3==0?458:470;
                    p.Line(450+t.x*482,450+t.y*482,450+t.x*end,450+t.y*end,Green,2.4f);
                }
                float clipped=Mathf.Min(60,Mathf.Max(-60,bank));
                Vector2 d=Direction(clipped),n=new Vector2(-d.y,d.x);
                Color ink=clipped==bank?Green:Amber;
                for(int s=-1;s<=1;s+=2)
                    p.Line(450+d.x*455,450+d.y*455,450+d.x*435+n.x*s*11,450+d.y*435+n.y*s*11,ink,3);
                p.Center(650,-74,140,26,roll.WithUnit(Mathf.RoundToInt(bank),"°"),ink);
            }
            if(altitude>=0 && !float.IsInfinity(altitude)){
                Color ink=low?Red:Green;
                string reading=height.WithUnit(Mathf.RoundToInt(DisplayUnits.Alt(altitude)),DisplayUnits.Height);
                if(lastHeight!=reading){lastHeight=reading;radarText="RALT "+reading;}
                p.Center(450,942,360,30,radarText,ink);
                if(low){
                    for(int s=-1;s<=1;s+=2){
                        p.Line(450+s*200,922,450+s*200,962,ink,3);
                        p.Line(450+s*200,962,450+s*168,962,ink,3);
                    }
                    p.Center(450,996,350,29,"LOW ALTITUDE",ink);
                }
            }
            if(flares>=0 && flares<=8)
                p.Center(150,930,240,26,flares==0?"FLARE EMPTY":"FLARE LOW",flares<=3?Red:Amber);
            if(!flight.MissileAlert)return;
            p.Center(450,586,300,32,flight.MissileWarningText,Red);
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
                    Vector2 tip=pos-d*(18*k);
                    for(int s=-1;s<=1;s+=2){
                        Vector2 wing=tip+d*24+n*(15*s);
                        mask.Line(p,tip.x,tip.y,wing.x,wing.y,Red,5);
                    }
                }
                Vector2 m=pos+d*48;
                p.Center(450+m.x,450+m.y,54,32,"M",mask.Label(m.x,m.y,16,Red));
            }
        }
    }
}
