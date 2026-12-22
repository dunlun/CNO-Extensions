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
        static readonly FieldInfo CanvasField = typeof(TacScreenPortalMFD).GetField("_canvas",Fields);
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
        public static Stores Attach(TacScreenPortalMFD portal, Aircraft ac, ManualLogSource log)
        {
            if (!ac.weaponManager || CanvasField==null) return null;
            Canvas canvas=CanvasField.GetValue(portal) as Canvas;
            if (!canvas) return null;
            var parent=(RectTransform)canvas.transform;
            var apps=canvas.GetComponentsInChildren<WeaponCMStatus>(true);
            foreach(var app in apps)
            {
                if (!app.gameObject.activeInHierarchy) continue;
                var bounds=BoundsOfReadouts(app,parent);
                if (!Usable(bounds,parent)) continue;
                // Include the native frame without covering the switches below it.
                bounds.xMin-=4;
                bounds.xMax+=4;
                bounds.yMin-=7;
                bounds.yMax+=3;
                return new Stores(portal,ac,log,parent,bounds,app.name,app);
            }
            // Some cockpit prefabs have a named panel and a separate HUD app.
            foreach(var r in canvas.GetComponentsInChildren<RectTransform>(true))
            {
                if (!r.gameObject.activeInHierarchy || r.name!="WeaponPanel") continue;
                var b=RectTransformUtility.CalculateRelativeRectTransformBounds(parent,r);
                Rect rect=new Rect(b.min.x,b.min.y,b.size.x,b.size.y);
                if (Usable(rect,parent)) return new Stores(portal,ac,log,parent,rect,r.name,null);
            }
            log.LogWarning("No matching cockpit weapons area (WeaponCMStatus count: "+apps.Length+
                           ", canvas "+parent.rect+"). Keeping original readout.");
            return null;
        }

        static Rect BoundsOfReadouts(WeaponCMStatus app, RectTransform parent)
        {
            Vector3[] corners=new Vector3[4];
            Rect bounds=new Rect();
            int seen=0;
            foreach(string name in Readouts)
            {
                var f=typeof(WeaponCMStatus).GetField(name,Fields);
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
            return area.width>canvas.width*.05f && area.width<canvas.width*.65f &&
                   area.height>canvas.height*.05f && area.height<canvas.height*.36f &&
                   area.center.y<canvas.yMin+canvas.height*.31f && canvas.Contains(area.center);
        }

        Stores(TacScreenPortalMFD portal,Aircraft aircraft,ManualLogSource logger,
               RectTransform parent,Rect area,string source,WeaponCMStatus app)
        {
            ac=aircraft;
            log=logger;
            manager=ac.weaponManager;
            ui=Panel.Create(parent,portal.Font,"Stores",area.center-parent.rect.center,area.size,285,148);
            try
            {
                if (app)
                {
                    foreach (string field in NativeFields)
                    {
                        var f=typeof(WeaponCMStatus).GetField(field,Fields);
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
            points.Sort((a,b)=>a.Lateral.CompareTo(b.Lateral));
            log.LogInfo("FS-12 loadout: "+points.Count+" physical mounts, "+guns.Count+" fixed guns.");
            dirty=false;
        }

        static bool IsGun(Weapon item) { return item && item.info && item.info.gun; }

        public void Refresh()
        {
            var current=manager.currentWeaponStation;
            if (current==null || current.Cargo || !current.WeaponInfo || manager.hardpointSets==null)
            {
                RestoreNative();
                if (ui.gameObject.activeSelf) ui.gameObject.SetActive(false);
                dirty=true;
                return;
            }
            if (dirty || (points.Count==0 && Time.unscaledTime>=retry))
            {
                ReadMounts();
                retry=Time.unscaledTime+5;
            }
            if (!ui.gameObject.activeSelf) ui.gameObject.SetActive(true);
            ui.Begin();
            ui.Fill(0,0,285,148,Panel.Dark);
            Frame(2,2,281,144,Panel.Edge,1.3f);
            ui.Line(2,108,283,108,Panel.Edge,1.5f);
            ui.Line(108,113,108,142,Panel.Edge);
            ui.Line(200,113,200,142,Panel.Edge);
            WeaponInfo info=current.WeaponInfo;
            string name=string.IsNullOrEmpty(info.shortName)?info.name:info.shortName;
            string ammo=current.GetAmmoReadout();
            Color ink=current.Ammo>0?Panel.Green:G.Amber;
            ui.Center(55,118,100,10,"WPN",Panel.Dim);
            ui.Center(55,135,100,Mathf.Min(14,150f/Mathf.Max(1,name.Length)),name,ink);
            ui.Center(242,122,78,Mathf.Min(23,115f/Mathf.Max(1,ammo.Length)),ammo,ink);
            ui.Center(242,139,78,9,info.gun?"ROUNDS":"STORES",Panel.Dim);
            WeaponIcon.Refresh(icon,current);
            icon.color=ink;
            icon.rectTransform.localEulerAngles=Vector3.forward*(icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width?90:0);
            icon.rectTransform.sizeDelta=icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width?
                new Vector2(28,81):new Vector2(81,28);
            AircraftDiagram(current);
            ui.End();
            if (ui.isActiveAndEnabled) HideNative();
            else RestoreNative();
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
            float y=stagger?42:45;
            Color ink=G.MidGreen;
            for(int sign=-1;sign<=1;sign+=2)
            {
                float s=sign;
                ui.Line(cx+6*s,y-5,cx+22*s,y-39,ink,1.2f);
                ui.Line(cx+22*s,y-39,cx+27*s,y-39,ink,1.2f);
                ui.Line(cx+27*s,y-39,cx+19*s,y-5,ink,1.2f);
                ui.Line(cx+13*s,y-8,cx+43*s,y-14,ink);
                ui.Line(cx+43*s,y-14,cx+40*s,y-10,ink);
                ui.Line(cx+40*s,y-10,cx+19*s,y-5,ink);
                ui.Line(cx+10*s,y-7,cx+89*s,y-3,ink,1.2f);
                ui.Line(cx+89*s,y-3,cx+89*s,y,ink,1.2f);
                ui.Line(cx+89*s,y,cx+19*s,y+2,ink,1.2f);
                ui.Line(cx+19*s,y+2,cx+10*s,y+8,ink,1.2f);
                ui.Line(cx+22*s,y-4,cx+80*s,y-1.6f,Panel.Edge);
            }
            ui.Arc(cx,y,12,0,360,ink,1.3f);
            ui.Arc(cx,y,8.5f,0,360,Panel.Curve,1);
            ui.Arc(cx,y,4.7f,0,360,Panel.Curve,1);
            if (guns.Count>0)
            {
                bool selected=false;
                foreach (Weapon gun in guns) if (gun && current.Weapons.Contains(gun)) selected=true;
                Badge(cx,y-25,.78f,"G",selected,false);
            }
            for(int i=0;i<n;i++)
            {
                float dx=(i-(n-1)*.5f)*pitch,x=cx+dx;
                float py=stagger?60:y+22-Mathf.Abs(dx)*.115f;
                float ly=stagger?74+(i%2)*18:py+18;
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
                Badge(x,ly,k,remaining>0?remaining.ToString():"-",active,remaining==0);
            }
        }

        public void Dispose()
        {
            RestoreNative();
            if (manager) manager.OnWeaponsLoaded-=Reload;
            if (ui) { ui.gameObject.SetActive(false); UnityEngine.Object.Destroy(ui.gameObject); }
        }
    }
}
