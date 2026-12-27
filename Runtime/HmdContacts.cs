using System;
using System.Collections.Generic;
using CnoEvil.Components;
using CnoEvil.Core;
using NuclearOption.PhysicalHUD;
using TMPro;
using UnityEngine;

namespace CnoExtensions
{
    // Collect during the normal receiver pass. No polling of the unit registry.
    sealed class ContactBuffer
    {
        public struct Entry { public RwrThreatEntry Threat; public string Label; }
        public const int HmdLimit=24;
        public Entry[] Items=new Entry[HmdLimit];
        public int Count;
        public bool Classify;
        public void Clear(){
            Array.Clear(Items,0,Count);
            Count=0;Classify=false;
        }
        public void Add(RwrThreatEntry t,string label,bool cockpit=false){
            if(float.IsNaN(t.RelativeBearing)||float.IsInfinity(t.RelativeBearing))return;
            if(float.IsNaN(t.SignalStrength01)||float.IsInfinity(t.SignalStrength01))return;
            // A crowded sector may consume all HMD candidates before the
            // cockpit has even one return from a different bearing.
            int low=0,high=Count;
            while(low<high){
                int mid=(low+high)/2;
                var prior=Items[mid].Threat;
                if((int)prior.State>(int)t.State ||
                   (prior.State==t.State && prior.SignalStrength01>=t.SignalStrength01))low=mid+1;
                else high=mid;
            }
            if(!cockpit && low>=HmdLimit)return;
            if(cockpit && Count==Items.Length)Array.Resize(ref Items,Count*2);
            if(cockpit || Count<HmdLimit)Count++;
            if(low+1<Count)Array.Copy(Items,low,Items,low+1,Count-low-1);
            Items[low]=new Entry{Threat=t,Label=label};
        }
    }

    sealed class HmdContacts
    {
        enum Zone { Unknown, Outside, Inside, Lock, Launch }
        struct Profile { public string Code; public float Reach; public bool Measured; }
        enum Mark { Other,Air,Sea,Radar }
        struct Cue { public Vector3 Direction; public float Bearing; public Zone State; public string Code; public Mark Icon; }
        readonly Dictionary<string,string> azimuthLabels=new Dictionary<string,string>();
        HmdView view;
        int visibleCount;
        float strokePixel;
        readonly Dictionary<UnitDefinition,Profile> profiles=new Dictionary<UnitDefinition,Profile>();
        readonly List<Weapon> weapons=new List<Weapon>();
        bool scannedPrefab;
        public bool HasContacts {get;private set;}
        readonly Cue[] cues=new Cue[ContactBuffer.HmdLimit];
        readonly Vector2[] positions=new Vector2[8];
        static readonly Color Green=new Color32(164,255,188,255),Amber=new Color32(255,204,137,255),
            Red=new Color32(255,130,155,255),Unknown=new Color32(215,244,223,255);
        Canvas canvas;
        CanvasGroup pulse;
        Panel steady,flash,flightPanel;
        readonly FlightCues instruments=new FlightCues();
        TMP_FontAsset currentFont;
        readonly HmdMask mask=new HmdMask();
        readonly EmitterArt art=new EmitterArt();
        bool flightVisible;
        bool flashing,bright;
        float start;

        static float Reach(WeaponInfo info){
            if(!info || info.effectiveness.antiAir<=0)return 0;
            float range=info.targetRequirements.maxRange;
            return range>0 && !float.IsInfinity(range)?range:0;
        }

        // Only standard prefab data for an identified type. Never read remote
        // weapon stations, ammunition, transforms or selected targets.
        Profile Describe(Unit unit,bool needReach){
            UnitDefinition def=unit.definition;
            Profile p;
            if(!profiles.TryGetValue(def,out p)){
                if(unit is Aircraft)p.Code=OpenScope.ModelCode(unit,null);
                profiles.Add(def,p);
            }
            // Locks and launches already have a definitive line style. Save the
            // single prefab lookup budget for a search that can use range.
            if(!needReach || p.Measured || scannedPrefab)return p;
            scannedPrefab=true;
            p.Measured=true;
            var prefab=def.unitPrefab;
            if(prefab){
                weapons.Clear();
                prefab.GetComponentsInChildren<Weapon>(true,weapons);
                foreach(var w in weapons)if(w)p.Reach=Mathf.Max(p.Reach,Reach(w.info));
                weapons.Clear();
                var plane=prefab.GetComponent<Aircraft>();
                var manager=plane?plane.weaponManager:null;
                if(manager && manager.hardpointSets!=null)
                    foreach(var set in manager.hardpointSets){
                        if(set==null || set.weaponOptions==null)continue;
                        foreach(var mount in set.weaponOptions)
                            if(mount)p.Reach=Mathf.Max(p.Reach,Reach(mount.info));
                    }
            }
            profiles[def]=p;
            return p;
        }

        static Zone RangeZone(float distance,float uncertainty,float reach){
            if(!(reach>0) || !(uncertainty>=0) || !(distance>=0) || float.IsInfinity(distance))return Zone.Unknown;
            if(distance+uncertainty<=reach)return Zone.Inside;
            if(distance-uncertainty>reach)return Zone.Outside;
            return Zone.Unknown;
        }

        int Resolve(Aircraft ac,ContactBuffer source){
            var hq=ac.NetworkHQ;
            if(!hq)return 0;
            scannedPrefab=false;
            int count=0;
            Vector3 own=ac.transform.position;
            var nose=ac.transform.forward;
            float heading=Mathf.Atan2(nose.x,nose.z);
            for(int i=0;i<source.Count && i<cues.Length;i++){
                var entry=source.Items[i];
                var t=entry.Threat;
                Unit unit=t.EmitterUnit;
                if(!ThreatClassification.IsTrackedThreat(unit,hq))continue;
                Zone state=t.State==RwrThreatState.MissileGuidance?Zone.Launch:
                    t.State==RwrThreatState.Track?Zone.Lock:Zone.Unknown;
                string label=source.Classify?entry.Label:"U";
                TriangulationTrack track;
                if(source.Classify && unit.definition &&
                   RWRTriangulationProcessor.TryPeekTrack(hq,unit,out track) && track.LastKnownTime>0 &&
                   CnoEvil.Patches.UnitMapIcon_UpdateIcon_Patch.IsLocated(track) &&
                   TargetIdentification.GetTier(track)==IdentTier.High){
                    bool range=state==Zone.Unknown && track.HasRecentPreciseContact && !track.LastKnownFromFix;
                    Profile p=Describe(unit,range);
                    label=p.Code??label;
                    if(range && p.Reach>0){
                        float distance=(track.LastKnownGlobalPosition.ToLocalPosition()-own).magnitude;
                        state=RangeZone(distance,track.UncertaintyRadiusMeters,p.Reach);
                    }
                }
                // Stable priority: guidance, lock, inside, unknown, outside.
                int j=count++;
                while(j>0 && Priority(cues[j-1].State)<Priority(state)){
                    cues[j]=cues[j-1];j--;
                }
                Mark icon=!source.Classify?Mark.Other:unit is Aircraft?Mark.Air:unit is Ship?Mark.Sea:
                    label=="RDR"?Mark.Radar:Mark.Other;
                cues[j]=new Cue{Direction=t.LastDirection,Bearing=heading+t.RelativeBearing*Mathf.Deg2Rad,Icon=icon,
                    State=state,Code=string.IsNullOrEmpty(label)?"U":label};
            }
            return count;
        }
        static int Priority(Zone z){return z==Zone.Outside?0:z==Zone.Unknown?1:(int)z;}

        void Create(TMP_FontAsset font,bool emitters){
            currentFont=font;
            canvas=new GameObject("CNO HMD contacts",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.enabled=false;
            canvas.sortingOrder=10;
            if(!emitters)return;
            steady=Panel.Create(canvas.transform,font,"Bearings",Vector2.zero,Vector2.one*900,900,900);
            flash=Panel.Create(canvas.transform,font,"Launch",Vector2.zero,Vector2.one*900,900,900);
            pulse=flash.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts=false;
        }
        void Prepare(TMP_FontAsset font,bool emitters,bool warnings){
            if(!canvas){Create(font,emitters);return;}
            if(emitters && steady.ReserveLabel(1))return;
            if(warnings){
                if(!flightPanel){
                    flightPanel=Panel.Create(canvas.transform,font,"Flight",Vector2.zero,Vector2.one*900,900,900);
                    return;
                }
                if(flightPanel.ReserveLabel(2))return;
            }
            if(emitters && !flash.ReserveLabel(1) && !steady.ReserveLabel(4))art.Warm(steady);
        }
        public void Hide(){
            HasContacts=false;
            visibleCount=0;
            if(canvas && canvas.enabled)canvas.enabled=false;
            flashing=false;
        }
        public void Release(){
            Hide();
            if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);
            canvas=null;steady=flash=flightPanel=null;pulse=null;
            currentFont=null;
            art.Clear();flightVisible=false;
            profiles.Clear();weapons.Clear();mask.Clear();azimuthLabels.Clear();
        }
        public static bool Visible(Aircraft ac){
            var root=PhysicalHUDRoot.i;
            return root && root.isActiveAndEnabled && root.CurrentAircraft==ac &&
                root.HUDOverlayCamera && root.HUDOverlayCamera.isActiveAndEnabled &&
                CameraStateManager.cameraMode==CameraMode.cockpit && !DynamicMap.mapMaximized &&
                CameraStateManager.i && CameraStateManager.i.followingUnit==ac;
        }
        public void Frame(Aircraft ac){
            if(!canvas || !canvas.enabled)return;
            if(!ac || !Visible(ac)){Hide();return;}
            if(visibleCount>0){
                var next=HmdView.Read();
                if(!view.Same(next)){view=next;Draw();}
            }
            if(!flashing)return;
            bool on=Mathf.Repeat(Time.unscaledTime-start,1f/3)<1f/6;
            if(on!=bright){bright=on;pulse.alpha=on?1:.15f;}
        }
        public void Sample(Aircraft ac,ContactBuffer source,TMP_FontAsset font,FlightSample flight=null,int flares=-1,FrameWindow timing=null){
            // A temporary gap with neither feed should retain the warmed panels.
            if(source==null && flight==null){Hide();return;}
            int count=source==null || source.Count==0?0:Resolve(ac,source);
            if(count==0)timing=null;
            if(timing!=null)timing.Timer.Resolved(System.Diagnostics.Stopwatch.GetTimestamp());
            bool warnings=flight!=null;
            // Guidance text lives on CNO's physical HUD. A warning without
            // a bearing needs no separate canvas unless flares are low.
            if(warnings && (flares<0 || flares>8) &&
               (!flight.MissileAlert || flight.Picture.MissileCount==0))flight=null;
            bool emitters=source!=null;
            if(canvas && (currentFont!=font || (steady!=null)!=emitters))Release();
            if(count==0 && flight==null){
                Hide();
                Prepare(font,emitters,warnings);
                return;
            }
            if(!canvas)Create(font,emitters);
            float scale=Mathf.Min(Screen.width/900f,Screen.height/1440f);
            if(timing!=null)timing.Timer.Prepared(System.Diagnostics.Stopwatch.GetTimestamp());
            if(count>0 || (flight!=null && flight.Picture.MissileCount>0))mask.Sample(scale);
            if(timing!=null)timing.Timer.Projected(System.Diagnostics.Stopwatch.GetTimestamp());
            Vector3 size=new Vector3(scale,scale,1);
            if(emitters && steady.transform.localScale!=size)steady.transform.localScale=flash.transform.localScale=size;
            float pixel=1f/Mathf.Max(.01f,scale);
            if(flight!=null){
                if(!flightPanel)flightPanel=Panel.Create(canvas.transform,font,"Flight",Vector2.zero,Vector2.one*900,900,900);
                if(flightPanel.transform.localScale!=size)flightPanel.transform.localScale=size;
                flightPanel.Begin(pixel);
                instruments.Draw(flightPanel,mask,flight,flares);
                flightPanel.End();
            }else if(flightVisible){flightPanel.Begin();flightPanel.End();}
            flightVisible=flight!=null;
            if(timing!=null)timing.Timer.Warnings(System.Diagnostics.Stopwatch.GetTimestamp());
            visibleCount=count;strokePixel=pixel;
            if(count>0)view=HmdView.Read();
            if(emitters)Draw();
            HasContacts=count>0;
            if(!canvas.enabled)canvas.enabled=true;
        }
        bool Free(Vector2 pos,int drawn){
            for(int j=0;j<drawn;j++){
                Vector2 delta=positions[j]-pos;
                if(Mathf.Abs(delta.x)<100 && Mathf.Abs(delta.y)<92)return false;
            }
            return true;
        }
        bool Place(ref Vector2 pos,int drawn,bool edge){
            if(Free(pos,drawn))return true;
            if(!edge)return false;
            // Stagger edge arrows only. Never slide an in-view measured direction.
            bool vertical=!view.Fits(pos+new Vector2(pos.x<0?-3:3,0));
            for(int n=1;n<=drawn;n++)for(int s=-1;s<=1;s+=2){
                Vector2 other=pos+(vertical?new Vector2(0,98):new Vector2(120,0))*(s*n);
                if(view.Fits(other) && Free(other,drawn)){pos=other;return true;}
            }
            return false;
        }
        void Draw(){
            float pixel=strokePixel;
            steady.Begin(pixel);flash.Begin(pixel);
            float thin=Mathf.Max(1.5f,1.05f*pixel),heavy=thin;
            int drawn=0;
            bool launch=false;
            for(int i=0;view.Valid && i<visibleCount && drawn<positions.Length;i++){
                var cue=cues[i];
                bool az=!HmdView.Direction(cue.Direction),edge=false;
                int side=0;
                Vector2 arrow=Vector2.zero;
                Vector2 pos=az?view.Strip(cue.Bearing,out side):view.Project(cue.Direction,out arrow,out edge);
                if(!Place(ref pos,drawn,edge))continue;
                positions[drawn++]=pos;
                var z=cue.State;
                Color ink=z==Zone.Unknown?Unknown:z==Zone.Outside?Green:z==Zone.Inside?Amber:Red;
                Vector2 d=edge?arrow*(-1):new Vector2(0,-1);
                mask.Focus(pos,d);
                float end=edge?39:30;
                if(z==Zone.Inside){
                    for(int k=0;k<2;k++)Ray(pos,d,end+k*32f/3,16f/3,ink,thin);
                }else if(z==Zone.Unknown){
                    Ray(pos,d,end,4,ink,3);
                }else Ray(pos,d,end,z==Zone.Outside?8:68f/3,ink,thin);
                Panel p=z==Zone.Launch?flash:steady;
                launch|=z==Zone.Launch;
                float x=pos.x,y=pos.y;
                string code=cue.Code;
                bool critical=z==Zone.Lock || z==Zone.Launch;
                if(az){
                    if(!azimuthLabels.TryGetValue(cue.Code,out code))
                        azimuthLabels[cue.Code]=code=cue.Code+" AZ";
                    mask.Line(p,x-32,y+21,x+32,y+21,ink,thin);
                    if(side!=0)Chevron(p,pos,new Vector2(side,0),62,ink,thin);
                }else if(edge){
                    Chevron(p,pos,arrow,28,ink,heavy);
                    if(critical)Chevron(p,pos,arrow,39,ink,heavy);
                }else{
                    bool sprite=cue.Icon==Mark.Air && art.Draw(p,pos,mask.Label(x,y,15,ink));
                    for(int s=-1;s<=1;s+=2){
                        if(cue.Icon==Mark.Radar){
                            mask.Line(p,x-14,y+s*14,x+14,y+s*14,ink,thin);
                            mask.Line(p,x+s*14,y-14,x+s*14,y+14,ink,thin);
                        }else if(cue.Icon==Mark.Sea){
                            mask.Line(p,x+s*6,y-12,x+s*12,y-12,ink,thin);
                            mask.Line(p,x+s*12,y-12,x+s*12,y-6,ink,thin);
                            mask.Line(p,x+s*15,y-3,x+s*9,y+8,ink,thin);
                        }else if(!sprite)for(int t=-1;t<=1;t+=2){
                            mask.Line(p,x+s*8,y+t*16,x+s*16,y+t*16,ink,thin);
                            mask.Line(p,x+s*16,y+t*16,x+s*16,y+t*8,ink,thin);
                        }
                        if(critical)mask.Line(p,x+s*8,y-26,x,y-21,ink,thin);
                    }
                    if(cue.Icon==Mark.Sea){
                        mask.Line(p,x-9,y+8,x+9,y+8,ink,thin);
                        mask.Line(p,x-13,y+14,x+13,y+14,ink,thin);
                    }
                    y+=32;
                }
                p.Center(450+x,450+y,az?126:78,19,code,mask.Label(x,y,code.Length*6,ink));
            }
            mask.Unfocus();
            art.End();
            steady.End();flash.End();
            if(launch && !flashing){start=Time.unscaledTime;bright=true;pulse.alpha=1;}
            flashing=launch;
        }
        void Chevron(Panel p,Vector2 pos,Vector2 d,float offset,Color ink,float width){
            Vector2 a=pos+d*offset,b=a+d*14;
            for(int s=-1;s<=1;s+=2)
                mask.Line(p,a.x-s*d.y*14,a.y+s*d.x*14,b.x,b.y,ink,width);
        }
        void Ray(Vector2 pos,Vector2 d,float start,float length,Color ink,float width){
            Vector2 a=pos+d*start,b=a+d*length;
            mask.Line(steady,a.x,a.y,b.x,b.y,ink,width);
        }
    }
}
