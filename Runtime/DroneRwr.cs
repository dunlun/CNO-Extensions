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
        readonly ScopeReturns returns=new ScopeReturns();
        readonly Vector2[] placed=new Vector2[16];
        readonly int[] visible=new int[16];
        readonly Vector2[] bearings=new Vector2[16];
        readonly MissileLayout layout=new MissileLayout();
        readonly EmitterOrder order=new EmitterOrder();
        static readonly Color Green=new Color32(131,255,171,255),Red=new Color32(255,99,89,255),
            Amber=new Color32(255,202,96,255),Dim=new Color32(144,194,171,255);
        const float Mid=165;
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
        public void Hide(){order.Reset();if(canvas && canvas.enabled)canvas.enabled=false;}
        public void Release(){
            Hide();
            if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);
            canvas=null;anchor=null;bezel=scope=null;scale=0;returns.Clear();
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

        public void Begin(){returns.Clear();}
        public void Ping(RwrThreatEntry t,string label){
            if(float.IsNaN(t.SignalStrength01) || float.IsInfinity(t.SignalStrength01))return;
            bool missile=label=="M";
            int priority=missile?4:t.State==RwrThreatState.MissileGuidance?3:t.State==RwrThreatState.Track?2:1;
            string id=missile?"M":label=="AIR"?"A":label=="SAM"?"S":label=="NAV"?"N":
                       label=="AAA"?"G":label=="RDR"?"R":"U";
            returns.Add(t.RelativeBearing,130-94*Mathf.Sqrt(Mathf.Clamp01(t.SignalStrength01)),priority,id,
                        missile?null:t.EmitterUnit,t.SignalStrength01);
        }
        public void Warning(float bearing,float distance){
            returns.Add(bearing,36+94*distance,4,"M");
        }
        internal void DrawContacts(Panel scope,bool alert,Aircraft owner=null){
            int n=0;
            layout.Clear();
            order.BeginRanking();
            for(int i=0;i<returns.Count;i++){
                var entry=returns[i];
                order.Add(i,entry.emitter,entry.priority,entry.strength);
            }
            order.BeginVisible();
            for(int i=0;i<returns.Count && n<placed.Length;i++){
                var item=returns[order[i]];
                float a=item.bearing*Mathf.Deg2Rad;
                Vector2 dir=new Vector2(Mathf.Sin(a),-Mathf.Cos(a)),pos=dir*item.radius;
                if(item.priority==4){
                    float max=alert && dir.y<0 && Mathf.Abs(dir.x)<.53f?108:130;
                    if(!layout.Place(dir,Mathf.Min(max,item.radius),36,max,35,out pos))continue;
                }else{
                    bool overlap=false;
                    for(int j=0;j<n;j++){
                        float dx=placed[j].x-pos.x,dy=placed[j].y-pos.y;
                        if(dx*dx+dy*dy<34*34){overlap=true;break;}
                    }
                    if(overlap || (alert && pos.y< -108 && Mathf.Abs(pos.x)<66))continue;
                    order.Remember(item.emitter);
                }
                placed[n]=pos;
                visible[n]=order[i];
                bearings[n++]=dir;
            }
            // Draw the strongest rays last, beneath all transparent symbols.
            for(int i=n-1;i>=0;i--){
                var item=returns[visible[i]];
                if(item.priority<2)continue;
                Vector2 dir=bearings[i],start=placed[i]+dir*(item.priority==4?16:19);
                scope.Line(Mid+start.x,Mid+start.y,Mid+dir.x*150,Mid+dir.y*150,
                    item.priority>=3?Red:Amber,2.4f);
            }
            for(int i=0;i<n;i++){
                var item=returns[visible[i]];
                Vector2 pos=placed[i];
                float x=Mid+pos.x,y=Mid+pos.y;
                bool missile=item.priority==4,locked=item.priority>=2;
                Color ink=item.priority>=3?Red:locked?Amber:item.id=="U"?Dim:Green;
                if(missile)scope.Arc(x,y,16,0,360,Red,2.5f);
                else if(locked){
                    for(int sign=-1;sign<=1;sign+=2){
                        scope.Line(x,y-19,x+sign*18,y,ink,2.2f);
                        scope.Line(x,y+19,x+sign*18,y,ink,2.2f);
                    }
                }
                string id=item.id=="A"?OpenScope.AircraftId(owner,item.emitter as Unit):item.id;
                scope.Center(x,y,32,locked?20:23,id,ink);
            }
        }
        public void Draw(Aircraft owner,FlightSample f,CockpitType lettering,bool useFont,string dll,ManualLogSource log){
            if(!canvas)Create(lettering,useFont,dll,log);
            Layout();
            if(scale<=0)return;
            scope.Begin(1/scale);
            DrawContacts(scope,f.MissileAlert,owner);
            if(!f.HasReceiver || f.MissileAlert){
                Color ink=f.HasReceiver?Red:Amber;
                if(f.HasReceiver){
                    scope.Band(114,216,14,104,226,40,
                        f.Flash?new Color32(204,10,16,255):new Color32(64,4,9,255));
                    for(int side=-1;side<=1;side+=2){
                        scope.Line(Mid+side*51,14,Mid+side*61,40,ink,2);
                        scope.Line(Mid+side*48,19,Mid+side*54,35,ink,2);
                    }
                }else scope.Line(114,27,216,27,new Color32(4,16,15,255),26);
                scope.Line(114,14,216,14,ink,2);
                float half=f.HasReceiver?61:51;
                scope.Line(Mid-half,40,Mid+half,40,ink,2);
                string label=f.HasReceiver?f.MissileWarningText:"RWR OFF";
                scope.Center(Mid,27,100,Mathf.Min(17,145f/label.Length),label,f.Flash?Color.white:ink);
                if(f.MissileAlert)scope.Arc(Mid,Mid,162,242,298,f.Flash?Red:(Color)new Color32(255,99,89,80),5);
            }
            scope.End();
            if(!canvas.enabled)canvas.enabled=true;
        }
    }
}
