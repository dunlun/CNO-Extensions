using System;
using BepInEx.Logging;
using CnoEvil.Components;
using CnoEvil.Core;
using TMPro;
using UnityEngine;
using G=CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    // The Hammerhead doesn't need a PortalMFD to use its existing local receiver.
    sealed class DroneRwr
    {
        struct Return {
            public float bearing,radius;
            public int priority;
            public string id;
        }
        readonly Return[] returns=new Return[16];
        readonly Vector2[] placed=new Vector2[16];
        readonly MissileLayout layout=new MissileLayout();
        static readonly Color Green=new Color32(131,255,171,255),Red=new Color32(255,99,89,255),
            Amber=new Color32(255,202,96,255),Dim=new Color32(144,194,171,255);
        const float Mid=165;
        int count;
        Canvas canvas;
        RectTransform anchor;
        Panel bezel,scope;
        float scale;

        public static bool Matches(Aircraft ac){
            return ac.definition && ac.definition.jsonKey=="UCAV1" && ac.definition.code=="Q-4D";
        }
        public static bool Visible(Aircraft ac){
            var mode=CameraStateManager.cameraMode;
            return ac && !ac.disabled && CameraStateManager.i && CameraStateManager.i.followingUnit==ac &&
                !DynamicMap.mapMaximized && (mode==CameraMode.cockpit || mode==CameraMode.chase || mode==CameraMode.orbit);
        }
        public void Hide(){if(canvas && canvas.enabled)canvas.enabled=false;}
        public void Release(){
            Hide();
            if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);
            canvas=null;anchor=null;bezel=scope=null;scale=0;count=0;
        }
        void Create(CockpitType lettering,bool useFont,string dll,ManualLogSource log){
            canvas=new GameObject("CNOX Q-4D RWR",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=10;
            var font=TMP_Settings.defaultFontAsset;
            if(useFont){
                lettering.Apply(canvas,null,font,dll,log);
                if(lettering.Face)font=lettering.Face;
            }
            Vector2 size=Vector2.one*330;
            anchor=G.At("Clear glass",canvas.transform,new Vector2(1,0),Vector2.zero,size);
            G.Shape("Tint",anchor,Vector2.one*.5f,Vector2.zero,322,PortalShape.DiscFilled,new Color32(4,16,15,74));
            bezel=Panel.Create(anchor,font,"Rim",Vector2.zero,size,330,330);
            scope=Panel.Create(anchor,font,"Contacts",Vector2.zero,size,330,330);
            scale=0;
            log.LogInfo("Q-4D Clear Glass RWR attached (420 px at 1440p).");
        }
        void Layout(){
            float s=Mathf.Min(Screen.height/1440f,Screen.width/492f)*420f/330f;
            if(s==scale || s<=0)return;
            scale=s;
            anchor.localScale=new Vector3(s,s,1);
            anchor.anchoredPosition=new Vector2(-246,246)*(s*330/420);
            bezel.Begin(1/s);
            bezel.Arc(Mid,Mid,151,0,360,new Color32(11,47,39,255),4);
            bezel.Arc(Mid,Mid,151,0,360,Green,2.3f);
            bezel.Line(165,302,165,316,Green,2.2f);
            for(int side=-1;side<=1;side+=2){
                for(int sign=-1;sign<=1;sign+=2)
                    bezel.Line(Mid+side*151,Mid+sign*7.9f,Mid+side*136,Mid+sign*7.1f,Green,3);
                bezel.Line(Mid,16,Mid+side*7,27,Green,2);
            }
            for(int y=18;y<28;y++){
                float half=(y-16)*.63f;
                bezel.Line(Mid-half,y,Mid+half,y,Green,1.3f);
            }
            bezel.Line(155,165,175,165,Green,1.8f);
            bezel.Line(165,155,165,175,Green,1.8f);
            bezel.End();
        }

        public void Begin(){count=0;}
        public void Ping(RwrThreatEntry t,string label){
            bool missile=label=="M";
            int priority=missile?4:t.State==RwrThreatState.MissileGuidance?3:t.State==RwrThreatState.Track?2:1;
            string id=missile?"M":label=="AIR"?"A":label=="SAM"?"S":label=="NAV"?"N":
                      label=="AAA"?"G":label=="UNK"||label=="U"?"U":"R";
            Add(t.RelativeBearing,130-94*Mathf.Sqrt(Mathf.Clamp01(t.SignalStrength01)),priority,id);
        }
        public void Warning(float bearing,float distance){
            Add(bearing,36+94*distance,4,"M");
        }
        void Add(float bearing,float radius,int priority,string id){
            if(float.IsNaN(bearing)||float.IsInfinity(bearing)||float.IsNaN(radius))return;
            int i=count;
            while(i>0){
                Return prev=returns[i-1];
                if(prev.priority>priority || (prev.priority==priority && prev.radius<=radius))break;
                if(i<returns.Length)returns[i]=prev;
                i--;
            }
            if(i==returns.Length)return;
            returns[i]=new Return{bearing=bearing,radius=radius,priority=priority,id=id};
            if(count<returns.Length)count++;
        }
        public void Draw(FlightSample f,CockpitType lettering,bool useFont,string dll,ManualLogSource log){
            if(!canvas)Create(lettering,useFont,dll,log);
            Layout();
            if(scale<=0)return;
            scope.Begin(1/scale);
            int n=0;
            layout.Clear();
            for(int i=0;i<count;i++){
                Return item=returns[i];
                float a=item.bearing*Mathf.Deg2Rad;
                Vector2 dir=new Vector2(Mathf.Sin(a),-Mathf.Cos(a)),pos=dir*item.radius;
                if(item.priority==4){
                    float max=f.MissileAlert && dir.y<0 && Mathf.Abs(dir.x)<.53f?108:130;
                    if(!layout.Place(dir,Mathf.Min(max,item.radius),36,max,35,out pos))continue;
                }else{
                    bool overlap=false;
                    for(int j=0;j<n;j++)if((placed[j]-pos).sqrMagnitude<34*34){overlap=true;break;}
                    if(overlap || (f.MissileAlert && pos.y< -108 && Mathf.Abs(pos.x)<66))continue;
                }
                placed[n++]=pos;
                float x=Mid+pos.x,y=Mid+pos.y;
                bool missile=item.priority==4,locked=item.priority>=2;
                Color ink=item.priority>=3?Red:locked?Amber:item.id=="U"?Dim:Green;
                if(missile)scope.Arc(x,y,16,0,360,Red,2.5f);
                else if(locked){
                    for(int sign=-1;sign<=1;sign+=2){
                        scope.Line(x,y-19,x+sign*18,y,ink,2.2f);
                        scope.Line(x,y+19,x+sign*18,y,ink,2.2f);
                    }
                    scope.Line(x+dir.x*19,y+dir.y*19,Mid+dir.x*147,Mid+dir.y*147,ink,2.4f);
                }
                scope.Center(x,y,32,locked?20:23,item.id,ink);
            }
            if(!f.HasReceiver || f.MissileAlert){
                Color ink=f.HasReceiver?Red:Amber;
                scope.Line(114,27,216,27,new Color32(4,16,15,255),26);
                scope.Line(114,14,216,14,ink,2);
                scope.Line(114,40,216,40,ink,2);
                scope.Center(Mid,27,100,17,f.HasReceiver?"MISSILE":"RWR OFF",f.Flash?Color.white:ink);
                if(f.MissileAlert)scope.Arc(Mid,Mid,162,242,298,f.Flash?Red:(Color)new Color32(255,99,89,80),5);
            }
            scope.End();
            if(!canvas.enabled)canvas.enabled=true;
        }
    }
}
