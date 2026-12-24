using System;
using System.Collections.Generic;
using System.Reflection;
using CnoEvil.Components;
using UnityEngine;
using UnityEngine.UI;
using G=CnoEvil.Core.PortalMFDGraphics;
using Object=UnityEngine.Object;

namespace CnoExtensions
{
    sealed class RotorStores:IDisposable
    {
        static readonly FieldInfo Mount=typeof(Weapon).GetField("hardpoint",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
        readonly Aircraft ac;
        readonly int model;
        readonly WeaponIcon sprites=new WeaponIcon();
        readonly List<Action> undo=new List<Action>();
        readonly Panel diagram,readout;
        readonly Image icon;
        readonly int[] cm=new int[4];
        readonly string[] tags;
        readonly float[] offsets;
        readonly bool[] selected,loaded;
        readonly Dictionary<Hardpoint,int> groups=new Dictionary<Hardpoint,int>();
        readonly GameObject[] pods=new GameObject[2];
        readonly bool[] jammer=new bool[2];
        readonly PortalPage page;
        readonly float width;
        static readonly Vector2 Mid=new Vector2(.5f,.5f);

        void Hide(Transform t){
            if(!t)return;
            var group=t.GetComponent<CanvasGroup>();
            bool added=!group;
            if(added)group=t.gameObject.AddComponent<CanvasGroup>();
            float alpha=group.alpha;
            undo.Add(delegate{if(group){group.alpha=alpha;if(added)Object.Destroy(group);}});
            group.alpha=0;
        }
        RectTransform Surface(RectTransform parent,Vector2 pos,Vector2 size,float w,float h){
            var root=G.At("CNOX_RotorStores",parent,Mid,pos,new Vector2(w,h));
            undo.Add(delegate{if(root){root.gameObject.SetActive(false);Object.Destroy(root.gameObject);}});
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            root.localScale=new Vector3(size.x/w,size.y/h,1);
            G.Box("Backing",root,Mid,Vector2.zero,new Vector2(w,h),Panel.Dark);
            return root;
        }
        RectTransform Replace(RectTransform t,float height){
            if(!t||t.rect.width<1||t.rect.height<1)throw new InvalidOperationException("Missing stores area");
            var parent=(RectTransform)t.parent;
            Vector2 pos=(Vector2)parent.InverseTransformPoint(t.TransformPoint(t.rect.center))-parent.rect.center;
            var result=Surface(parent,pos,Vector2.Scale(t.rect.size,t.localScale),300,height);
            result.localRotation=t.localRotation;
            Hide(t);
            return result;
        }
        public RotorStores(TacScreenPortalMFD host,int index,PortalPage outer){
            model=index;ac=host.Aircraft;page=outer;
            bool uh=model==Fleet.Ibis,vl=model==Fleet.Tarantula;
            width=vl?540:300;
            tags=uh?new[]{"L PYL","DOOR","FWD","AFT","R PYL"}:vl?
                new[]{"L PYL","FLOOR","BAY","R PYL"}:new[]{"L TIP","STUB","BAY","CHIN","R TIP"};
            offsets=uh?new float[]{-41,-25,0,18,41}:vl?new float[]{-67,0,26,67}:new float[]{-78,-49,-8,0,78};
            selected=new bool[tags.Length];loaded=new bool[tags.Length];
            try{
                RectTransform top,bottom;
                var canvas=Fleet.CanvasOf(host);
                if(vl){
                    var area=(RectTransform)outer.Root.parent;
                    top=bottom=Surface(area,Vector2.zero,new Vector2(outer.Width,outer.Height),width,360);
                    Hide(outer.Root);Hide(area.Find("Title"));
                }else{
                    var app=canvas.GetComponentInChildren<WeaponCMStatus>(true);
                    if(!app)throw new InvalidOperationException("No WeaponCMStatus");
                    bottom=Replace((RectTransform)app.transform,uh?160:360);
                    top=uh?Replace(app.transform.parent.Find("WeaponPanel") as RectTransform,200):bottom;
                }
                float height=uh?200:360;
                var image=G.At("Rear",top,Mid,new Vector2(0,height/2-89),new Vector2(vl?400:250,100))
                    .gameObject.AddComponent<RawImage>();
                image.raycastTarget=false;image.texture=Fleet.Atlas(true);
                image.uvRect=new Rect(vl?0:.1875f,(Fleet.Tarantula-index)/3f+.001f,vl?1:.625f,1f/3-.002f);
                diagram=Panel.Create(top,host.Font,"Stations",Vector2.zero,top.rect.size,width,height);
                readout=uh?Panel.Create(bottom,host.Font,"Readout",Vector2.zero,bottom.rect.size,width,160):diagram;
                icon=G.Box("Icon",bottom,Mid,new Vector2(0,uh?-4:-104),new Vector2(156,38),Panel.Green);
                icon.raycastTarget=false;
            }catch{Dispose();throw;}
        }
        public void Dispose(){
            for(int i=undo.Count-1;i>=0;i--)undo[i]();
            undo.Clear();sprites.Dispose();
        }
        public static string Name(WeaponStation station){
            if(station==null)return "--";
            if(station.Cargo){
                var item=station.GetNextCargo();
                return item && item.shownDefinition?item.shownDefinition.unitName:item?"CARGO":"EMPTY";
            }
            var info=station.WeaponInfo;
            return !info?"--":string.IsNullOrEmpty(info.shortName)?info.name:info.shortName;
        }
        public static string Cargo(Aircraft ac){
            int n=0;
            foreach(var s in ac.weaponStations)if(s!=null && s.Cargo)
                foreach(var item in s.Weapons)if(item && item.IsAttached())n+=Mathf.Max(0,item.GetAmmoLoaded());
            return n.ToString();
        }
        public static string Bay(Aircraft ac,string key){
            var wm=ac.weaponManager;
            if(!wm||wm.hardpointSets==null)return "--";
            foreach(var set in wm.hardpointSets){
                if(set==null||set.hardpoints==null)continue;
                foreach(var hp in set.hardpoints)if(hp!=null && hp.transform && hp.transform.name==key){
                    foreach(var s in ac.weaponStations)if(s!=null)
                        foreach(var item in s.Weapons)
                            if(item && item.IsAttached() && Mount.GetValue(item)==hp && item.GetAmmoTotal()>0)return Name(s);
                    return "EMPTY";
                }
            }
            return "--";
        }
        // Names from the aircraft WeaponManager hardpoint transforms, including
        // the game's spelling of the Chicane's two internal mounts.
        int Group(Hardpoint hp){
            int index;
            if(!groups.TryGetValue(hp,out index))groups[hp]=index=Group(hp.transform.name);
            return index;
        }
        int Group(string key){
            if(model==Fleet.Ibis){
                switch(key){
                    case "hardpoint_pylon_L":return 0;
                    case "hardpoint_window_L":case "hardpoint_window_R":return 1;
                    case "cargoBayMount":case "cargoBayMount_F":return 2;
                    case "cargoBayMount_R":return 3;
                    case "hardpoint_pylon_R":return 4;
                }
            }else if(model==Fleet.Chicane){
                switch(key){
                    case "pylon_wingtip_L":return 0;
                    case "pylon_L":case "pylon_R":return 1;
                    case "pyon_bay_L":case "pyon_bay_R":return 2;
                    case "turretMount":return 3;
                    case "pylon_wingtip_R":return 4;
                }
            }else{
                switch(key){
                    case "pylonMount_L":return 0;
                    case "floorHatchMount":return 1;
                    case "cargoBayMount":case "cargoBayFrontMount":case "cargoBayRearMount":return 2;
                    case "pylonMount_R":return 3;
                }
            }
            return -1;
        }
        void Stations(WeaponStation current){
            Array.Clear(loaded,0,tags.Length);Array.Clear(selected,0,tags.Length);
            // ECM pods are mounted equipment and have no WeaponStation.
            if(model!=Fleet.Chicane){
                tags[0]="L PYL";tags[tags.Length-1]="R PYL";
                var sets=ac.weaponManager.hardpointSets;
                if(sets!=null)foreach(var set in sets){
                    if(set==null||set.hardpoints==null)continue;
                    foreach(var hp in set.hardpoints){
                        if(hp==null||!hp.transform)continue;
                        int group=Group(hp);
                        if(group!=0&&group!=tags.Length-1)continue;
                        var mount=hp.GetSpawnedPrefab();
                        if(!mount)continue;
                        int side=group==0?0:1;
                        if(pods[side]!=mount){
                            pods[side]=mount;
                            jammer[side]=mount.GetComponentInChildren<RadarJammer>(true)!=null;
                        }
                        if(!jammer[side])continue;
                        loaded[group]=true;
                        tags[group]=group==0?"L ECM":"R ECM";
                    }
                }
            }
            var cargo=current!=null && current.Cargo?current.GetNextCargo():null;
            foreach(var s in ac.weaponStations)if(s!=null)foreach(var item in s.Weapons){
                if(!item||!item.IsAttached())continue;
                var hp=Mount.GetValue(item) as Hardpoint;
                if(hp==null||!hp.transform)continue;
                int i=Group(hp);
                if(i<0)continue;
                loaded[i]|=item.GetAmmoTotal()>0;
                selected[i]|=s==current && (!s.Cargo||cargo==item);
            }
            float cell=(width-16)/tags.Length;
            for(int i=0;i<tags.Length;i++){
                float x=8+(i+.5f)*cell,u=width/2+offsets[i],y=model==Fleet.Tarantula?114:109;
                Color ink=selected[i]?Panel.Green:loaded[i]?Panel.Dim:Panel.Edge;
                diagram.Line(u,y,u,y+10,ink,1.5f);diagram.Line(u,y+10,x,149,ink,1.5f);
                diagram.Line(x,149,x,156,ink);diagram.Fill(u-3,y-3,6,6,ink);
                diagram.Fill(x-cell/2+2,155,cell-4,28,ink);
                if(!selected[i])diagram.Fill(x-cell/2+3,156,cell-6,26,Panel.Dark);
                diagram.Center(x,169,cell-6,13,tags[i],selected[i]?Panel.Dark:loaded[i]?Panel.Green:Panel.Dim);
            }
        }
        public void Refresh(FlightSample f){
            if(!diagram||!readout||!icon)throw new InvalidOperationException("Stores surface removed");
            var current=ac.weaponManager.currentWeaponStation;
            diagram.Begin();
            diagram.Text(11,15,105,15,Fleet.Names[model],Panel.Green);
            diagram.Text(width-103,15,92,14,"STORES",Panel.Dim,TMPro.TextAlignmentOptions.Right);
            diagram.Line(5,30,width-5,30,Panel.Curve,2);
            if(page!=null && f.MissileAlert){
                diagram.Fill(width/2-64,5,128,20,f.Flash?G.Missile:Panel.Dark);
                diagram.Center(width/2,15,124,18,"MISSILE",f.Flash?Color.white:G.Missile);
            }
            Stations(current);diagram.Line(5,198,width-5,198,Panel.Curve,2);
            float y=200;
            if(diagram!=readout){diagram.End();readout.Begin();y=0;}
            string name=Name(current),ammo=current==null?"--":current.GetAmmoReadout();
            var right=TMPro.TextAlignmentOptions.Right;
            readout.Text(14,y+20,100,14,"WEAPON",Panel.Dim);
            readout.Text(width-114,y+20,100,14,"QTY",Panel.Dim,right);
            readout.Text(14,y+48,width-122,Mathf.Min(25,(width-122)*1.38f/Mathf.Max(1,name.Length)),name,Panel.Green);
            readout.Text(width-105,y+48,91,Mathf.Min(27,128f/Mathf.Max(1,ammo.Length)),ammo,Panel.Green,right);
            if(current!=null && current.Cargo){
                var item=current.GetNextCargo();
                icon.sprite=item && item.shownDefinition?item.shownDefinition.friendlyIcon:null;
                icon.enabled=icon.sprite!=null;
            }else sprites.Refresh(icon,current);
            bool rotate=current!=null && !current.Cargo && icon.sprite && icon.sprite.rect.height>icon.sprite.rect.width;
            var rotation=rotate?Quaternion.Euler(0,0,90):Quaternion.identity;
            if(icon.rectTransform.localRotation!=rotation)icon.rectTransform.localRotation=rotation;
            var size=rotate?new Vector2(38,156):new Vector2(156,38);
            if(icon.rectTransform.sizeDelta!=size)icon.rectTransform.sizeDelta=size;
            readout.Line(8,y+109,width-8,y+109,Panel.Edge);
            Instruments.ReadCM(ac,cm);
            readout.Text(13,y+133,130,17,"FLARE "+(cm[0]<0?"--":cm[0].ToString()),Panel.Green);
            readout.Text(width-143,y+133,130,17,"ECM "+(cm[1]<0?"--":cm[1]+"%"),Panel.Green,right);
            readout.End();
        }
    }
}
