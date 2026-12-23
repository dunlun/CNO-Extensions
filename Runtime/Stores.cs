using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using CnoEvil.Components;
using UnityEngine;
using UnityEngine.UI;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    sealed class Stores : IDisposable
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly FieldInfo MountField = typeof(Weapon).GetField("hardpoint",Fields);
        static readonly string[] Readouts = {
            "weaponName","weaponAmmo","weaponImage","flaresToggleImage","flaresValue","jammerToggleImage","jammerValue"
        };
        // TMP can render above an opaque UI mesh. Suppress only the original
        // cockpit readouts, leaving WeaponCMStatus subscribed to game events.
        static readonly string[] NativeFields = {
            "weaponName", "weaponAmmo", "weaponImage", "flaresToggleImage", "flaresToggleLabel",
            "flaresValue", "jammerToggleImage", "jammerToggleLabel", "jammerValueBar", "jammerValue"
        };
        readonly List<Graphic> nativeGraphics = new List<Graphic>();
        readonly List<Graphic> suppressed = new List<Graphic>();
        readonly Aircraft ac;
        readonly WeaponManager manager;
        readonly ManualLogSource log;
        readonly Panel ui;
        readonly Image icon;
        readonly int model;
        readonly bool strip,portrait;
        readonly RectTransform background;
        readonly float split;
        static readonly string[] Groups={"FWD","AFT","HTR","WNG"};
        readonly List<Station> points = new List<Station>();
        readonly List<Weapon> guns = new List<Weapon>();
        bool dirty = true;
        float retry;
        public bool Valid { get { return ui && manager && manager == ac.weaponManager; } }

        sealed class Station
        {
            public Hardpoint Mount;
            public float Lateral;
            public List<Weapon> Weapons = new List<Weapon>();
        }

        // Locate only the cockpit readout inside this portal's canvas. The status
        // strip below it and the same app on the pilot HUD must stay untouched.
        public static Stores Attach(TacScreenPortalMFD portal, Aircraft ac, ManualLogSource log,int model)
        {
            if (!ac.weaponManager) return null;
            Canvas canvas=Fleet.CanvasOf(portal);
            if (!canvas) return null;
            var parent=(RectTransform)canvas.transform;
            var apps=new List<Component>(canvas.GetComponentsInChildren<WeaponCMStatus>(true));
            foreach(var app in apps)
            {
                if (!app.gameObject.activeInHierarchy) continue;
                if(model==10){
                    // fastBomber1 samples three rows of this tile side by side.
                    // Its separate, rotated missile light starts at u=956.5.
                    Vector2 unit=new Vector2(parent.rect.width/1024,parent.rect.height/512);
                    var tile=new Rect(parent.rect.min+Vector2.Scale(new Vector2(812,15),unit),
                                      Vector2.Scale(new Vector2(138,170),unit));
                    return new Stores(portal,ac,log,parent,tile,app.name,app,model);
                }
                var local=app.transform as RectTransform;
                if(!local)continue;
                var global=BoundsOfReadouts(app,parent);
                if(!Usable(global,parent))continue;
                // Use the app's local axes: Darkreach stores are turned in the texture.
                var bounds=BoundsOfReadouts(app,local);
                if(bounds.width<=0 || bounds.height<=0){
                    local=parent;
                    bounds=global;
                }
                if(bounds.width<=0 || bounds.height<=0)continue;
                float pad=Mathf.Min(bounds.height*.04f,bounds.width*.025f);
                bounds.xMin-=pad;bounds.xMax+=pad;
                bounds.yMin-=model==4?7:pad;bounds.yMax+=pad;
                return new Stores(portal,ac,log,local,bounds,app.name,app,model);
            }
            // Some cockpit prefabs have a named panel and a separate HUD app.
            if(model==4 && apps.Count==0)foreach(var r in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (!r.gameObject.activeInHierarchy || r.name!="WeaponPanel") continue;
                var b=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,r);
                Rect rect=new Rect(b.min.x,b.min.y,b.size.x,b.size.y);
                if (Usable(rect,parent) && rect.height<parent.rect.height*.36f) return new Stores(portal,ac,log,parent,rect,r.name,null,model);
            }
            log.LogWarning("No matching cockpit weapons area (weapon apps: "+apps.Count+
                           ", canvas "+parent.rect+"). Keeping original readout.");
            return null;
        }

        static Rect BoundsOfReadouts(Component app, RectTransform parent)
        {
            Vector3[] corners=new Vector3[4];
            Rect bounds=new Rect();
            int seen=0;
            foreach(string name in Readouts)
            {
                var f=app.GetType().GetField(name,Fields);
                Component c=f==null?null:f.GetValue(app) as Component;
                if (!c || !c.transform.IsChildOf(parent)) continue;
                var rt=c.transform as RectTransform;
                if (!rt) continue;
                rt.GetWorldCorners(corners);
                foreach(Vector3 corner in corners)
                {
                    Vector2 v=parent.InverseTransformPoint(corner);
                    if (seen++==0) bounds=new Rect(v,Vector2.zero);
                    bounds=Rect.MinMaxRect(Mathf.Min(bounds.xMin,v.x),Mathf.Min(bounds.yMin,v.y),
                                           Mathf.Max(bounds.xMax,v.x),Mathf.Max(bounds.yMax,v.y));
                }
            }
            return seen>=12?bounds:new Rect();
        }

        static bool Usable(Rect area,RectTransform parent)
        {
            Rect canvas=parent.rect;
            return area.width>canvas.width*.025f && area.width<canvas.width*.8f &&
                   area.height>canvas.height*.018f && area.height<canvas.height*.77f &&
                   area.width*area.height<canvas.width*canvas.height*.18f && canvas.Contains(area.center);
        }

        Stores(TacScreenPortalMFD portal,Aircraft aircraft,ManualLogSource logger,
               RectTransform parent,Rect area,string source,Component app,int index)
        {
            ac=aircraft;
            log=logger;
            manager=ac.weaponManager;
            model=index;strip=index==10;
            portrait=index==0||index==1||index==2||index==3||index==7||index==9;
            float w=strip?138:285,h=strip?170:portrait?310:148;
            split=portrait?182:108;
            background=G.At("CNOX_Weapons",parent,new Vector2(.5f,.5f),area.center-parent.rect.center,new Vector2(w,h));
            background.localScale=new Vector3(area.width/w,area.height/h,1);
            try
            {
                if(!strip)
                {
                    G.Box("Backing",background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(w,h),Panel.Dark);
                    var image=G.At("Rear",background,new Vector2(.5f,.5f),
                        new Vector2(0,h/2-split*.47f+12),new Vector2(270,portrait?102:74)).gameObject.AddComponent<RawImage>();
                    image.raycastTarget=false;
                    image.texture=Fleet.Atlas();
                    image.uvRect=new Rect(.005f,(9-index)*.1f+.001f,.99f,.098f);
                }
                ui=Panel.Create(background,portal.Font,"Stores",Vector2.zero,new Vector2(w,h),w,h);
                if (app)
                {
                    foreach (string field in NativeFields)
                    {
                        var f=app.GetType().GetField(field,Fields);
                        var graphic=f==null?null:f.GetValue(app) as Graphic;
                        if (graphic && graphic.transform.IsChildOf(parent) && !nativeGraphics.Contains(graphic))
                            nativeGraphics.Add(graphic);
                    }
                }
                icon=G.Box("WeaponIcon",ui.transform,new Vector2(.5f,.5f),new Vector2(11,-54),
                           new Vector2(28,81),Panel.Green);
                icon.rectTransform.localEulerAngles=new Vector3(0,0,90);
                manager.OnWeaponsLoaded+=Reload;
                log.LogInfo("Stores attached: "+source+" area "+area+" / canvas "+parent.rect+
                            " / native graphics: "+nativeGraphics.Count);
            }
            catch { Dispose(); throw; }
        }

        void Reload() { dirty=true; }

        void HideNative()
        {
            foreach (Graphic graphic in nativeGraphics)
            {
                if (!graphic || !graphic.enabled) continue;
                if (!suppressed.Contains(graphic)) suppressed.Add(graphic);
                graphic.enabled=false;
            }
        }

        void RestoreNative()
        {
            foreach (Graphic graphic in suppressed)
                if (graphic) graphic.enabled=true;
            suppressed.Clear();
        }

        void ReadMounts()
        {
            points.Clear();
            guns.Clear();
            var lookup=new Dictionary<Hardpoint,Station>();
            foreach(var set in manager.hardpointSets)
            {
                if (set==null || set.hardpoints==null) continue;
                foreach(var hp in set.hardpoints)
                {
                    if (hp==null || !hp.transform || lookup.ContainsKey(hp)) continue;
                    var slot=new Station { Mount=hp, Lateral=ac.transform.InverseTransformPoint(hp.transform.position).x };
                    lookup.Add(hp,slot);
                    points.Add(slot);
                }
            }
            foreach (var station in ac.weaponStations)
            {
                if (station==null || station.Cargo) continue;
                foreach (Weapon weapon in station.Weapons)
                {
                    if (!weapon) continue;
                    var hp=MountField==null?null:MountField.GetValue(weapon) as Hardpoint;
                    Station slot;
                    if (hp!=null && lookup.TryGetValue(hp,out slot))
                        slot.Weapons.Add(weapon);
                    else if (weapon.info && weapon.info.gun) guns.Add(weapon);
                }
            }
            for(int i=points.Count-1;i>=0;i--)
            {
                Station slot=points[i];
                Hardpoint hp=slot.Mount;
                bool builtIn=hp.BuiltInWeapons!=null && hp.BuiltInWeapons.Length>0;
                if (!builtIn && slot.Weapons.Count==0)
                {
                    var obj=hp.GetSpawnedPrefab();
                    if (obj) slot.Weapons.AddRange(obj.GetComponentsInChildren<Weapon>(true));
                }
                if (builtIn || (Mathf.Abs(slot.Lateral)<.7f && slot.Weapons.Count>0 &&
                    slot.Weapons.TrueForAll(IsGun)))
                {
                    guns.AddRange(slot.Weapons);
                    points.RemoveAt(i);
                }
            }
            points.Sort((a,b)=>{
                int order=a.Lateral.CompareTo(b.Lateral);
                return order!=0?order:a.Mount.HardpointIndex.CompareTo(b.Mount.HardpointIndex);
            });
            log.LogInfo(Fleet.Names[model]+" loadout: "+points.Count+" physical mounts, "+guns.Count+" fixed guns.");
            dirty=false;
        }

        static bool IsGun(Weapon item) { return item && item.info && item.info.gun; }

        public void Refresh()
        {
            var current=manager.currentWeaponStation;
            if (current==null || current.Cargo || !current.WeaponInfo || manager.hardpointSets==null)
            {
                RestoreNative();
                if (background.gameObject.activeSelf) background.gameObject.SetActive(false);
                dirty=true;
                return;
            }
            if (dirty || (points.Count==0 && Time.unscaledTime>=retry))
            {
                ReadMounts();
                retry=Time.unscaledTime+5;
            }
            if (!background.gameObject.activeSelf) background.gameObject.SetActive(true);
            ui.Begin();
            WeaponInfo info=current.WeaponInfo;
            string name=string.IsNullOrEmpty(info.shortName)?info.name:info.shortName;
            string ammo=current.GetAmmoReadout();
            if(info.energy){
                var supply=ac.GetPowerSupply();
                if(supply!=null)ammo=Mathf.RoundToInt(100*Mathf.Clamp01(supply.GetCharge()))+"%";
            }
            Color ink=current.Ammo>0||info.energy?Panel.Green:G.Amber;
            if(strip)Strip(current,name,ammo,ink);
            else {
                Frame(2,2,281,ui.H-4,Panel.Edge,1.3f);
                ui.Line(2,split,283,split,Panel.Curve,1.5f);
                if(portrait){
                    ui.Center(142.5f,204,266,Mathf.Min(25,390f/Mathf.Max(1,name.Length)),name,ink);
                    ui.Center(142.5f,282,260,32,ammo,ink);
                }else{
                    ui.Line(108,113,108,142,Panel.Edge);
                    ui.Line(200,113,200,142,Panel.Edge);
                    ui.Center(55,118,100,10,"WPN",Panel.Dim);
                    ui.Center(55,135,100,Mathf.Min(14,150f/Mathf.Max(1,name.Length)),name,ink);
                    ui.Center(242,122,78,Mathf.Min(23,115f/Mathf.Max(1,ammo.Length)),ammo,ink);
                    ui.Center(242,139,78,9,info.energy?"CHARGE":info.gun?"ROUNDS":"STORES",Panel.Dim);
                }
                AircraftDiagram(current);
            }
            WeaponIcon.Refresh(icon,current);
            icon.color=ink;
            icon.rectTransform.localEulerAngles=Vector3.forward*(icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width?90:0);
            icon.rectTransform.anchoredPosition=strip?new Vector2(0,-57):portrait?new Vector2(0,-85):new Vector2(11,-54);
            var size=strip?new Vector2(120,39):portrait?new Vector2(150,37):new Vector2(81,28);
            icon.rectTransform.sizeDelta=icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width?new Vector2(size.y,size.x):size;
            ui.End();
            if (ui.isActiveAndEnabled) HideNative();
            else RestoreNative();
        }

        void Strip(WeaponStation current,string name,string ammo,Color ink)
        {
            // Canvas y runs down here: groups 0..55, weapon 56..113, icon 114..170.
            ui.Fill(0,0,138,170,Panel.Dark);
            Frame(2,59,134,51,Panel.Edge,1.3f);
            Frame(2,116,134,51,Panel.Edge,1.3f);
            ui.Center(69,75,126,Mathf.Min(19,181f/Mathf.Max(1,name.Length)),name,ink);
            ui.Center(69,97,126,Mathf.Min(18,180f/(4+ammo.Length)),"QTY "+ammo,Panel.Green);
            for(int i=0;i<4;i++){
                List<Weapon> group;
                bool selected=false;
                int n=0;
                bool found=manager.HardpointsIndexes.TryGetValue(i,out group);
                if(found)foreach(var weapon in group){
                    if(!weapon || !weapon.IsAttached())continue;
                    selected|=current.Weapons.Contains(weapon);
                    n+=Mathf.Max(0,weapon.GetAmmoTotal());
                }
                float x=4+i*33;
                if(selected)ui.Fill(x,5,30,44,Panel.Green);else Frame(x,5,30,44,Panel.Edge,1);
                ui.Center(x+15,17,28,12,Groups[i],selected?Panel.Dark:Panel.Dim);
                ui.Center(x+15,36,28,15,found?n.ToString():"-",selected?Panel.Dark:Panel.Green);
            }
        }

        void Frame(float x,float y,float w,float h,Color ink,float stroke)
        {
            ui.Line(x,y,x+w,y,ink,stroke);
            ui.Line(x,y+h,x+w,y+h,ink,stroke);
            ui.Line(x,y,x,y+h,ink,stroke);
            ui.Line(x+w,y,x+w,y+h,ink,stroke);
        }

        void Badge(float x,float y,float size,string label,bool active,bool empty)
        {
            float w=18*size,h=20*size;
            if (active) ui.Fill(x-w/2,y-h/2,w,h,Panel.Green);
            else Frame(x-w/2,y-h/2,w,h,empty?Panel.Edge:Panel.Dim,1);
            if (active)
                for(int s=-1;s<=1;s+=2)
                    for(int t=-1;t<=1;t+=2)
                    {
                        float a=x+11*s*size,b=y+13*t*size;
                        ui.Line(a,b,a-s*5*size,b,Panel.Green,1.2f);
                        ui.Line(a,b,a,b-t*5*size,Panel.Green,1.2f);
                    }
            ui.Center(x,y,w,Mathf.Min(15,27f/label.Length)*size,label,active?Panel.Dark:empty?Panel.Dim:Panel.Green);
        }

        void AircraftDiagram(WeaponStation current)
        {
            const float cx=142.5f;
            int n=points.Count;
            float pitch=Mathf.Min(38,176f/Mathf.Max(n,1));
            bool stagger=pitch<15.5f;
            float k=Mathf.Min(stagger?.59f:.84f,pitch*(stagger?2:1)/26f);
            float y=split*.47f-12+(portrait?17:12);
            if(portrait)k*=1.22f;
            if (guns.Count>0)
            {
                bool selected=false;
                foreach (Weapon gun in guns) if (gun && current.Weapons.Contains(gun)) selected=true;
                float offset=model==0?76:model==4||model==2?29:0;
                Badge(cx-offset,portrait?20:16,portrait?1:.78f,"G",selected,false);
            }
            for(int i=0;i<n;i++)
            {
                float dx=(i-(n-1)*.5f)*pitch,x=cx+dx;
                float py=y+(portrait?32:21)-Mathf.Abs(dx)*.055f;
                float ly=stagger?split-36+(i%2)*18:py+(portrait?30:18);
                int remaining=0;
                bool active=false;
                var slot=points[i];
                foreach(Weapon item in slot.Weapons)
                {
                    if (!item || (slot.Mount.part!=null && slot.Mount.part.IsDetached())) continue;
                    int count=Mathf.Max(0,item.GetAmmoTotal());
                    remaining+=count;
                    if (count>0 && current.Weapons.Contains(item)) active=true;
                }
                Color col=active?Panel.Green:remaining>0?Panel.Dim:Panel.Edge;
                float start=Mathf.Abs(dx)<12 ? y+Mathf.Sqrt(144-dx*dx) : y+2-Mathf.Abs(dx)*.023f;
                ui.Line(x,start,x,py-3,col,1.4f);
                if (remaining>0)
                {
                    ui.Line(x-4*k,py-3*k,x+4*k,py+3*k,col,1.4f);
                    ui.Line(x-4*k,py+3*k,x+4*k,py-3*k,col,1.4f);
                    ui.Arc(x,py,3.3f*k,0,360,col,1);
                }
                if (stagger && i%2==1) ui.Line(x,py+4,x,ly-8,col,.7f);
                string mark=remaining>0?remaining.ToString():"-";
                if(remaining>0 && slot.Weapons.Count>0 && slot.Weapons.TrueForAll(IsGun))mark="G";
                Badge(x,ly,k,mark,active,remaining==0);
            }
        }

        public void Dispose()
        {
            RestoreNative();
            if (manager) manager.OnWeaponsLoaded-=Reload;
            if (background) { background.gameObject.SetActive(false); UnityEngine.Object.Destroy(background.gameObject); }
        }
    }
}
