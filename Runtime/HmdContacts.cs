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
        public readonly Entry[] Items=new Entry[24];
        public int Count;
        public bool Classify;
        public void Clear(){
            Array.Clear(Items,0,Count);
            Count=0;Classify=false;
        }
        public void Add(RwrThreatEntry t,string label){
            if(float.IsNaN(t.RelativeBearing)||float.IsInfinity(t.RelativeBearing))return;
            int i=Count;
            while(i>0){
                var prior=Items[i-1].Threat;
                if((int)prior.State>(int)t.State ||
                   (prior.State==t.State && prior.SignalStrength01>=t.SignalStrength01))break;
                if(i<Items.Length)Items[i]=Items[i-1];
                i--;
            }
            if(i==Items.Length)return;
            Items[i]=new Entry{Threat=t,Label=label};
            if(Count<Items.Length)Count++;
        }
    }

    sealed class HmdContacts
    {
        enum Zone { Unknown, Outside, Inside, Lock, Launch }
        struct Profile { public string Code; public float Reach; }
        struct Cue { public float Angle; public Zone State; public string Code; }
        readonly Dictionary<UnitDefinition,Profile> profiles=new Dictionary<UnitDefinition,Profile>();
        readonly List<Weapon> weapons=new List<Weapon>();
        bool scannedPrefab;
        readonly Cue[] cues=new Cue[24];
        readonly Vector2[] positions=new Vector2[8];
        static readonly Color Green=new Color32(151,255,175,255),Amber=new Color32(255,202,96,255),
            Red=new Color32(255,99,89,255),Unknown=new Color32(195,215,217,255);
        Canvas canvas;
        CanvasGroup pulse;
        Panel steady,flash;
        bool flashing,bright;
        float start;

        static float Reach(WeaponInfo info){
            if(!info || info.effectiveness.antiAir<=0)return 0;
            float range=info.targetRequirements.maxRange;
            return range>0 && !float.IsInfinity(range)?range:0;
        }

        // Only standard prefab data for an identified type. Never read remote
        // weapon stations, ammunition, transforms or selected targets.
        Profile Describe(Unit unit,string fallback){
            UnitDefinition def=unit.definition;
            Profile p;
            if(profiles.TryGetValue(def,out p))return p;
            p=new Profile{Code=fallback};
            if(unit is Aircraft){
                string code=TargetIdentification.GetLabel(unit,IdentTier.High);
                foreach(string model in Fleet.Names)
                    if(string.Equals(model,code,StringComparison.OrdinalIgnoreCase)){
                        p.Code=model.Substring(model.LastIndexOf('-')+1);break;
                    }
            }
            // Spread first encounters across updates, including a busy join.
            if(scannedPrefab)return p;
            scannedPrefab=true;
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
            for(int i=0;i<source.Count;i++){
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
                    Profile p=Describe(unit,label);
                    label=p.Code;
                    if(state==Zone.Unknown && track.HasRecentPreciseContact && !track.LastKnownFromFix){
                        float distance=(track.LastKnownGlobalPosition.ToLocalPosition()-own).magnitude;
                        state=RangeZone(distance,track.UncertaintyRadiusMeters,p.Reach);
                    }
                }
                // Stable priority: guidance, lock, inside, unknown, outside.
                int j=count++;
                while(j>0 && Priority(cues[j-1].State)<Priority(state)){
                    cues[j]=cues[j-1];j--;
                }
                cues[j]=new Cue{Angle=t.RelativeBearing,State=state,Code=label};
            }
            return count;
        }
        static int Priority(Zone z){return z==Zone.Outside?0:z==Zone.Unknown?1:(int)z;}

        void Create(TMP_FontAsset font){
            canvas=new GameObject("CNO HMD contacts",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=10;
            steady=Panel.Create(canvas.transform,font,"Bearings",Vector2.zero,Vector2.one*640,640,640);
            flash=Panel.Create(canvas.transform,font,"Launch",Vector2.zero,Vector2.one*640,640,640);
            pulse=flash.gameObject.AddComponent<CanvasGroup>();
            pulse.blocksRaycasts=false;
        }
        public void Hide(){
            if(canvas && canvas.enabled)canvas.enabled=false;
            flashing=false;
        }
        public void Release(){
            Hide();
            if(canvas)UnityEngine.Object.Destroy(canvas.gameObject);
            canvas=null;steady=flash=null;pulse=null;
            profiles.Clear();weapons.Clear();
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
            if(!flashing)return;
            bool on=Mathf.Repeat(Time.unscaledTime-start,1f/3)<1f/6;
            if(on!=bright){bright=on;pulse.alpha=on?1:.15f;}
        }
        public void Sample(Aircraft ac,ContactBuffer source,TMP_FontAsset font){
            int count=source.Count==0?0:Resolve(ac,source);
            if(count==0){Hide();return;}
            if(!canvas)Create(font);
            float scale=Mathf.Min(Screen.width/880f,Screen.height/1440f);
            Vector3 size=new Vector3(scale,scale,1);
            if(steady.transform.localScale!=size)steady.transform.localScale=flash.transform.localScale=size;
            steady.Begin();flash.Begin();
            int drawn=0;
            bool launch=false;
            for(int i=0;i<count && drawn<positions.Length;i++){
                var cue=cues[i];
                float a=cue.Angle*Mathf.Deg2Rad;
                var d=new Vector2(Mathf.Sin(a),-Mathf.Cos(a));
                float radius=d.y<-.94f?232:254;
                Vector2 pos=d*radius;
                bool crowded=false;
                for(int j=0;j<drawn;j++)
                    if((positions[j]-pos).sqrMagnitude<68*68){crowded=true;break;}
                if(crowded)continue;
                positions[drawn++]=pos;
                var z=cue.State;
                Color ink=z==Zone.Unknown?Unknown:z==Zone.Outside?Green:z==Zone.Inside?Amber:Red;
                float end=radius-42;
                if(z==Zone.Inside){
                    for(int k=0;k<6;k++)Ray(d,end-k*16,10,ink,2.4f);
                }else if(z==Zone.Unknown){
                    // A neutral dot instead of a line: no range conclusion.
                    Ray(d,end,5,ink,5);
                }else Ray(d,end,z==Zone.Outside?44:138,ink,z==Zone.Outside?2.4f:3);
                float x=320+pos.x,y=320+pos.y;
                Panel p=z==Zone.Launch?flash:steady;
                launch|=z==Zone.Launch;
                if(z==Zone.Inside || z==Zone.Lock || z==Zone.Launch){
                    float half=7+cue.Code.Length*7;
                    for(int s=-1;s<=1;s+=2){
                        float edge=x+s*half;
                        p.Line(edge,y-16,edge,y+16,ink,2.5f);
                        p.Line(edge,y-16,edge-s*7,y-16,ink,2.5f);
                        p.Line(edge,y+16,edge-s*7,y+16,ink,2.5f);
                    }
                }
                p.Center(x,y,78,23,cue.Code,ink);
            }
            steady.End();flash.End();
            if(launch && !flashing){start=Time.unscaledTime;bright=true;pulse.alpha=1;}
            flashing=launch;
            if(!canvas.enabled)canvas.enabled=true;
        }
        void Ray(Vector2 d,float end,float length,Color ink,float width){
            steady.Line(320+d.x*end,320+d.y*end,320+d.x*(end-length),320+d.y*(end-length),ink,width);
        }
    }
}
