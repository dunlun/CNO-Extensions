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
    sealed partial class Stores : IDisposable
    {
        const BindingFlags Fields = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static readonly FieldInfo MountField = typeof(Weapon).GetField("hardpoint",Fields);
        // fighter1_targetScreen: center on u=889, above SystemIcons (v<=33.90).
        // Compensate for the glass's unequal horizontal and vertical UV scales.
        static readonly Rect RevokerTile=new Rect(797,34,184,110.5f);
        static readonly string[] Readouts = {
            "weaponName","weaponAmmo","weaponImage","flaresToggleImage","flaresValue","jammerToggleImage","jammerValue"
        };
        // TMP can render above an opaque UI mesh. Suppress only the original
        // cockpit readouts, leaving WeaponCMStatus subscribed to game events.
        static readonly string[] NativeFields = {
            "weaponName", "weaponAmmo", "weaponImage", "flaresToggleImage", "flaresToggleLabel",
            "flaresValue", "jammerToggleImage", "jammerToggleLabel", "jammerValueBar", "jammerValue",
            "cargoImage","parachuteImage"
        };
        readonly List<Graphic> nativeGraphics = new List<Graphic>();
        readonly List<Graphic> suppressed = new List<Graphic>();
        readonly Aircraft ac;
        readonly WeaponManager manager;
        readonly ManualLogSource log;
        readonly Panel ui;
        readonly Image icon;
        readonly WeaponIcon weapons=new WeaponIcon();
        readonly Image chute;
        readonly int model;
        readonly bool strip,portrait;
        readonly RectTransform background;
        readonly float split;
        readonly float diagramScale=1;
        StationLayout stations;
        BomberLayout bomber;
        static readonly string[] Groups={"FWD","AFT","HTR","WNG"};
        // The combined inner racks and split inner racks are alternatives.
        static readonly string[] Darkreach={"weaponbay_LL","weaponbay_L","weaponbay_R","weaponbay_RR",
            "weaponbay_L1","weaponbay_R1","weaponbay_L2","weaponbay_R2"};
        static readonly string[] Mercator={"weaponBay_FL","weaponBay_FR","weaponBay_RL","weaponBay_RR",
            "noseMount","cargoMount1","hardpoint_dorsal"};
        readonly Dictionary<string,Station> byName=new Dictionary<string,Station>(StringComparer.OrdinalIgnoreCase);
        readonly List<Station> points = new List<Station>();
        readonly List<Weapon> guns = new List<Weapon>();
        bool dirty = true;
        float retry;
        public bool Valid { get { return ui && manager && manager == ac.weaponManager && (glass==null || glass.Valid); } }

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
                if(model==4){
                    // The native rotated icon and labels can change bounds between
                    // spawns. Only the glass determines where the overlay belongs.
                    if(parent.rect.width<=1 || parent.rect.height<=1)return null;
                    var unit=new Vector2(parent.rect.width/1024,parent.rect.height/512);
                    var tile=new Rect(parent.rect.min+Vector2.Scale(RevokerTile.min,unit),
                                      Vector2.Scale(RevokerTile.size,unit));
                    return new Stores(portal,ac,log,parent,tile,app.name,app,model);
                }
                if(model==6){
                    // multirole1_tacScreen: the rotated icon and native labels
                    // extend left of the glass. Use the complete rounded UV tile.
                    Vector2 unit=new Vector2(parent.rect.width/1024,parent.rect.height/512);
                    var tile=new Rect(parent.rect.min+Vector2.Scale(new Vector2(790,243.1f),unit),
                                      Vector2.Scale(new Vector2(205,118.6f),unit));
                    return new Stores(portal,ac,log,parent,tile,app.name,app,model);
                }
                if(model==10){
                    Vector2 unit=new Vector2(parent.rect.width/1024,parent.rect.height/512);
                    var glass=new StripGlass();
                    try{glass.Attach(portal,parent);}
                    catch(Exception ex){
                        glass.Dispose();glass=null;
                        log.LogWarning("Keeping compact AB-4 strip: "+ex.Message);
                    }
                    if(glass!=null){
                        var full=new Rect(parent.rect.min+Vector2.Scale(new Vector2(809,10),unit),
                                          Vector2.Scale(new Vector2(210,174),unit));
                        try{return new Stores(portal,ac,log,parent,full,app.name,app,model,glass);}
                        catch{glass.Dispose();throw;}
                    }
                    // Retain the three original tiles if the mesh changes.
                    var tile=new Rect(parent.rect.min+Vector2.Scale(new Vector2(812,15),unit),
                                      Vector2.Scale(new Vector2(138,170),unit));
                    return new Stores(portal,ac,log,parent,tile,app.name,app,model);
                }
                var local=app.transform as RectTransform;
                if(!local)continue;
                // Native children can extend beyond the frame. Use the actual glass
                // in the app's local axes, keeping the sibling status strip clear.
                if((model==0 || model==7 || model==8 || model==9) && local.rect.width>1 && local.rect.height>1)
                    return new Stores(portal,ac,log,local,local.rect,app.name,app,model);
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
                bounds.yMin-=pad;bounds.yMax+=pad;
                return new Stores(portal,ac,log,local,bounds,app.name,app,model);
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
               RectTransform parent,Rect area,string source,Component app,int index,StripGlass fullStrip=null)
        {
            ac=aircraft;
            log=logger;
            manager=ac.weaponManager;
            model=index;strip=index==10;
            glass=fullStrip;
            portrait=index==0||index==1||index==2||index==3||index==7||index==9;
            float w=glass!=null?210:strip?138:285,h=glass!=null?174:strip?170:portrait?310:148;
            split=portrait?182:108;
            background=G.At("CNOX_Weapons",parent,new Vector2(.5f,.5f),area.center-parent.rect.center,new Vector2(w,h));
            background.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            background.localScale=new Vector3(area.width/w,area.height/h,1);
            try
            {
                if(!strip)
                {
                    G.Box("Backing",background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(w,h),Panel.Dark);
                    // Crop unused sky above the low-profile silhouettes so the
                    // opaque image stays inside the frame and clear of switches.
                    float center=index==8?27:index==9?39:index==6?43:split*.47f-12;
                    float imageHeight=index==8?44:index==9?68:portrait?102:74;
                    float fraction=index==8?.058f:index==9?.065f:.098f;
                    var crop=new Rect((index/5)*.5f+.0025f,(4-index%5)*.2f+.002f,.495f,2*fraction);
                    var atlas=Fleet.Atlas();
                    // The FS-12 crop contains the entire rear projection. Fit
                    // its pixel aspect and use the same transform for mounts.
                    if(index==4 && atlas)
                        diagramScale=Mathf.Min(1,imageHeight*atlas.width*crop.width/(270*atlas.height*crop.height));
                    var image=G.At("Rear",background,new Vector2(.5f,.5f),
                        new Vector2(0,h/2-center),new Vector2(270*diagramScale,imageHeight)).gameObject.AddComponent<RawImage>();
                    image.raycastTarget=false;
                    image.texture=atlas;
                    image.uvRect=crop;
                }
                Transform iconParent;
                if(glass!=null){
                    G.Box("Backing",background,new Vector2(.5f,.5f),Vector2.zero,new Vector2(w,h),Panel.Dark);
                    ui=StripPanel(portal,"Racks",812,120,202,427);
                    weaponLabel=StripPanel(portal,"Weapon",812,67,121,218);
                    quantityLabel=StripPanel(portal,"Quantity",937,67,77,139);
                    iconParent=StripTrim(portal);
                    log.LogInfo("AB-4 full-width weapons strip ready.");
                }else{
                    ui=Panel.Create(background,portal.Font,"Stores",Vector2.zero,new Vector2(w,h),w,h);
                    iconParent=ui.transform;
                }
                if (app)
                {
                    // CI-22: the white frame is on WeaponCMStatus itself.
                    // Its SystemIcons sibling must stay live and visible.
                    if(model==0){
                        var frame=app.GetComponent<Graphic>();
                        if(frame)nativeGraphics.Add(frame);
                    }
                    foreach (string field in NativeFields)
                    {
                        var f=app.GetType().GetField(field,Fields);
                        var graphic=f==null?null:f.GetValue(app) as Graphic;
                        if (graphic && graphic.transform.IsChildOf(parent) && !nativeGraphics.Contains(graphic))
                            nativeGraphics.Add(graphic);
                    }
                }
                icon=G.Box("WeaponIcon",iconParent,new Vector2(.5f,.5f),new Vector2(11,-54),
                           new Vector2(28,81),Panel.Green);
                icon.rectTransform.localEulerAngles=new Vector3(0,0,90);
                if(model==9){
                    var original=Fleet.Field(app,"parachuteImage") as Image;
                    if(original){
                        chute=G.Box("Drop",ui.transform,new Vector2(.5f,.5f),new Vector2(59,-86),new Vector2(36,36),Panel.Green);
                        chute.sprite=original.sprite;chute.preserveAspect=true;chute.enabled=false;
                    }
                }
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
            byName.Clear();
            var lookup=new Dictionary<Hardpoint,Station>();
            foreach(var set in manager.hardpointSets)
            {
                if (set==null || set.hardpoints==null) continue;
                foreach(var hp in set.hardpoints)
                {
                    if (hp==null || !hp.transform || lookup.ContainsKey(hp)) continue;
                    var slot=new Station { Mount=hp, Lateral=ac.transform.InverseTransformPoint(hp.transform.position).x };
                    lookup.Add(hp,slot);
                    byName[hp.transform.name]=slot;
                    points.Add(slot);
                }
            }
            foreach (var station in ac.weaponStations)
            {
                if (station==null || (station.Cargo && model!=9)) continue;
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
            stations=new StationLayout(points.Count,portrait,model==4,diagramScale);
            if(model==8)bomber=new BomberLayout(Mounted(Darkreach[1]),Mounted(Darkreach[2]),
                Mounted(Darkreach[4]) || Mounted(Darkreach[6]),Mounted(Darkreach[5]) || Mounted(Darkreach[7]));
            log.LogInfo(Fleet.Names[model]+" loadout: "+points.Count+" physical mounts, "+guns.Count+" fixed guns.");
            if(model==8||model==9)log.LogInfo("Station mapping: "+string.Join(", ",new List<string>(byName.Keys).ToArray()));
            dirty=false;
        }

        static readonly Predicate<Weapon> IsGun = item => item && item.info && item.info.gun;

        public void Refresh()
        {
            var current=manager.currentWeaponStation;
            bool cargo=model==9 && current!=null && current.Cargo;
            bool weapon=current!=null && !current.Cargo && current.WeaponInfo;
            bool idle=!cargo && !weapon;
            if (glass==null && ((model!=9 && !weapon) || manager.hardpointSets==null))
            {
                RestoreNative();
                if (background.gameObject.activeSelf) background.gameObject.SetActive(false);
                dirty=true;
                return;
            }
            if (glass==null && (dirty || (points.Count==0 && Time.unscaledTime>=retry)))
            {
                ReadMounts();
                retry=Time.unscaledTime+5;
            }
            if (!background.gameObject.activeSelf) background.gameObject.SetActive(true);
            ui.Begin();
            WeaponInfo info=cargo||idle?null:current.WeaponInfo;
            var payload=cargo?current.GetNextCargo():null;
            var definition=payload?payload.shownDefinition:null;
            string name=idle?"STORES":cargo?(definition?definition.unitName:payload?"CARGO":"CARGO EMPTY"):
                string.IsNullOrEmpty(info.shortName)?info.name:info.shortName;
            string ammo=idle?"--":cargo && !payload?"0":current.GetAmmoReadout();
            if(info && info.energy){
                var supply=ac.GetPowerSupply();
                if(supply!=null)ammo=Mathf.RoundToInt(100*Mathf.Clamp01(supply.GetCharge()))+"%";
            }
            Color ink=idle?Panel.Dim:(cargo?payload!=null:current.Ammo>0||info.energy)?Panel.Green:G.Amber;
            if(strip)Strip(weapon?current:null,name,ammo,ink);
            else {
                if(model==6)KrFrame();
                else Frame(2,2,281,ui.H-4,Panel.Edge,1.3f);
                float inset=model==6?6:2;
                ui.Line(inset,split,285-inset,split,Panel.Curve,1.5f);
                if(portrait){
                    ui.Center(142.5f,204,266,Mathf.Min(25,390f/Mathf.Max(1,name.Length)),name,ink);
                    ui.Center(142.5f,282,260,32,ammo,ink);
                }else if(model==6){
                    ui.Line(97,112,97,138,Panel.Edge);
                    ui.Line(188,112,188,138,Panel.Edge);
                    ui.Center(52,116,82,10,"WPN",Panel.Dim);
                    ui.Center(52,131,82,Mathf.Min(14,122f/Mathf.Max(1,name.Length)),name,ink);
                    ui.Center(233,120,82,Mathf.Min(19,115f/Mathf.Max(1,ammo.Length)),ammo,ink);
                    ui.Center(233,135,82,9,info.energy?"CHARGE":info.gun?"ROUNDS":"STORES",Panel.Dim);
                }else{
                    ui.Line(108,113,108,142,Panel.Edge);
                    ui.Line(200,113,200,142,Panel.Edge);
                    ui.Center(55,118,100,10,"WPN",Panel.Dim);
                    ui.Center(55,135,100,Mathf.Min(14,150f/Mathf.Max(1,name.Length)),name,ink);
                    ui.Center(242,122,78,Mathf.Min(23,115f/Mathf.Max(1,ammo.Length)),ammo,ink);
                    ui.Center(242,139,78,9,info.energy?"CHARGE":info.gun?"ROUNDS":"STORES",Panel.Dim);
                }
                if(model==8)BomberBays(current);
                else if(model==9)TransportBays(current);
                else AircraftDiagram(current);
            }
            if(idle && glass!=null){
                icon.enabled=false;
            }else if(cargo || idle){
                icon.sprite=definition?definition.friendlyIcon:null;
                icon.enabled=icon.sprite!=null;
                icon.preserveAspect=true;
                if(!icon.enabled)ui.Center(142.5f,240,240,18,idle?"NO SELECTION":payload?"LOADED":"NO PAYLOAD",Panel.Dim);
            }else weapons.Refresh(icon,current);
            if(chute)chute.enabled=definition && definition.IsAirdroppable;
            icon.color=ink;
            bool rotate=!cargo && icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width;
            var rotation=rotate?Quaternion.Euler(0,0,90):Quaternion.identity;
            if(icon.rectTransform.localRotation!=rotation)icon.rectTransform.localRotation=rotation;
            var position=glass!=null?Vector2.zero:strip?new Vector2(0,-57):portrait?new Vector2(0,-85):model==6?new Vector2(0,-51):new Vector2(11,-54);
            if(icon.rectTransform.anchoredPosition!=position)icon.rectTransform.anchoredPosition=position;
            var size=glass!=null?new Vector2(210,55):strip?new Vector2(120,39):portrait?new Vector2(150,37):model==6?new Vector2(81,26):new Vector2(81,28);
            size=cargo?new Vector2(43,43):rotate?new Vector2(size.y,size.x):size;
            if(icon.rectTransform.sizeDelta!=size)icon.rectTransform.sizeDelta=size;
            ui.End();
            if (ui.isActiveAndEnabled) HideNative();
            else RestoreNative();
        }

        bool Mounted(string key){
            Station station;
            return byName.TryGetValue(key,out station) && station.Weapons.Count>0;
        }

        void Bay(WeaponStation current,string key,string title,float x,float y,float width,float height){
            Station station;
            bool found=byName.TryGetValue(key,out station);
            bool selected=false;
            int amount=0;
            if(found)foreach(var weapon in station.Weapons){
                if(!weapon || !weapon.IsAttached())continue;
                amount+=Mathf.Max(0,weapon is UnitCargo?weapon.GetAmmoLoaded():weapon.GetAmmoTotal());
                if(current!=null && current.Weapons.Contains(weapon))selected=true;
            }
            if(key=="cargoMount1" && current!=null && current.Cargo)selected=true;
            Color ink=selected?Panel.Dark:amount>0?Panel.Green:Panel.Dim;
            string value=!found?"?":amount==0?"-":FlightSample.Quantity(amount);
            if(selected)ui.Fill(x,y,width,height,Panel.Green);
            else Frame(x,y,width,height,amount>0?Panel.Curve:Panel.Edge,1.3f);
            if(height<30){
                ui.Text(x+3,y+height/2,width*.57f,10,title,ink);
                ui.Text(x+width*.5f,y+height/2,width*.5f-3,Mathf.Min(13,36f/value.Length),value,ink,TMPro.TextAlignmentOptions.Right);
            }else{
                ui.Center(x+width/2,y+height*.27f,width,model==9?14:10,title,ink);
                ui.Center(x+width/2,y+height*.72f,width,model==9?19:14,value,ink);
            }
        }

        void BomberBays(WeaponStation current){
            Bay(current,Darkreach[0],"OUT L",10,53,56,48);
            Bay(current,Darkreach[3],"OUT R",219,53,56,48);
            for(int i=0;i<2;i++){
                float x=72+i*73;
                bool combined=i==0?bomber.Left:bomber.Right;
                if(combined)Bay(current,Darkreach[1+i],i==0?"INNER L":"INNER R",x,53,67,48);
                else{
                    Bay(current,Darkreach[4+i],"FWD",x,53,67,22);
                    Bay(current,Darkreach[6+i],"AFT",x,79,67,22);
                }
            }
        }

        void TransportBays(WeaponStation current){
            for(int i=0;i<4;i++)
                Bay(current,Mercator[i],i==0?"FWD L":i==1?"FWD R":i==2?"AFT L":"AFT R",9+i*68,80,63,44);
            for(int i=0;i<3;i++)
                Bay(current,Mercator[4+i],i==0?"NOSE":i==1?"CARGO":"DORSAL",9+i*91,130,85,44);
        }

        void Strip(WeaponStation current,string name,string ammo,Color ink)
        {
            if(glass!=null)StripLabels(name,ammo,ink);
            else{
                ui.Fill(0,0,138,170,Panel.Dark);
                Frame(2,59,134,51,Panel.Edge,1.3f);
                Frame(2,116,134,51,Panel.Edge,1.3f);
                ui.Center(69,75,126,Mathf.Min(19,181f/Mathf.Max(1,name.Length)),name,ink);
                ui.Center(69,97,126,Mathf.Min(18,180f/(4+ammo.Length)),"QTY "+ammo,Panel.Green);
            }
            var groups=manager.HardpointsIndexes;
            for(int i=0;i<4;i++){
                List<Weapon> group=null;
                bool selected=false;
                int n=0;
                bool found=groups!=null && groups.TryGetValue(i,out group) && group!=null;
                if(found)foreach(var weapon in group){
                    if(!weapon || !weapon.IsAttached())continue;
                    int count=Mathf.Max(0,weapon.GetAmmoTotal());
                    selected|=current!=null && count>0 && current.Weapons.Contains(weapon);
                    n+=count;
                }
                if(glass!=null){StripRack(i,selected,found?n:-1);continue;}
                float x=4+i*33;
                if(selected)ui.Fill(x,5,30,44,Panel.Green);else Frame(x,5,30,44,Panel.Edge,1);
                ui.Center(x+15,17,28,12,Groups[i],selected?Panel.Dark:Panel.Dim);
                ui.Center(x+15,36,28,15,found?FlightSample.Quantity(n):"-",selected?Panel.Dark:Panel.Green);
            }
        }

        void KrFrame()
        {
            const float r=14,t=1.3f;
            ui.Line(20,6,265,6,Panel.Edge,t);
            ui.Line(20,142,265,142,Panel.Edge,t);
            ui.Line(6,20,6,128,Panel.Edge,t);
            ui.Line(279,20,279,128,Panel.Edge,t);
            ui.Arc(20,20,r,180,270,Panel.Edge,t);
            ui.Arc(265,20,r,270,360,Panel.Edge,t);
            ui.Arc(265,128,r,0,90,Panel.Edge,t);
            ui.Arc(20,128,r,90,180,Panel.Edge,t);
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
            float k=stations.Size;
            bool stagger=stations.Stagger;
            float y=model==6?55:split*.47f-12+(portrait?17:12);
            if (guns.Count>0)
            {
                bool selected=false;
                foreach (Weapon gun in guns) if (gun && current.Weapons.Contains(gun)) selected=true;
                float offset=model==0?76:model==4||model==2?29:0;
                Badge(cx-offset*diagramScale,portrait?20:16,portrait?1:.78f,"G",selected,false);
            }
            for(int i=0;i<n;i++)
            {
                float localX=stations.Offset(model,n,i),x=cx+localX*diagramScale;
                float py=y+(portrait?32:21)-Mathf.Abs(localX)*.055f;
                float ly=stagger?split-36+(i%2)*18:py+(portrait?30:18);
                int remaining=0;
                bool active=false;
                var slot=points[i];
                var part=slot.Mount.part;
                if(part==null || !part.IsDetached()){
                    foreach(Weapon item in slot.Weapons){
                        if(!item)continue;
                        int count=Mathf.Max(0,item.GetAmmoTotal());
                        remaining+=count;
                        if(count>0 && !active && current.Weapons.Contains(item))active=true;
                    }
                }
                Color col=active?Panel.Green:remaining>0?Panel.Dim:Panel.Edge;
                float start=StationLayout.Root(model,localX,y);
                ui.Line(x,start,x,py-3,col,1.4f);
                if (remaining>0)
                {
                    ui.Line(x-4*k,py-3*k,x+4*k,py+3*k,col,1.4f);
                    ui.Line(x-4*k,py+3*k,x+4*k,py-3*k,col,1.4f);
                    ui.Arc(x,py,3.3f*k,0,360,col,1);
                }
                if (stagger && i%2==1) ui.Line(x,py+4,x,ly-8,col,.7f);
                string mark=remaining<=0?"-":slot.Weapons.TrueForAll(IsGun)?"G":FlightSample.Quantity(remaining);
                Badge(x,ly,k,mark,active,remaining==0);
            }
        }

        public void Dispose()
        {
            if(glass!=null)glass.Dispose();
            weapons.Dispose();
            RestoreNative();
            if (manager) manager.OnWeaponsLoaded-=Reload;
            if (background) { background.gameObject.SetActive(false); UnityEngine.Object.Destroy(background.gameObject); }
        }
    }
}
