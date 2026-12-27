using System;
using System.Reflection;
using BepInEx.Logging;
using CnoEvil.Components;
using CnoEvil.Core;
using CnoEvil.Config;
using UnityEngine;
using G=CnoEvil.Core.PortalMFDGraphics;
using Slot=CnoEvil.Config.CnoEvilConfig.HMDPortalSlot;
using PageId=CnoEvil.Config.CnoEvilConfig.PortalMFDPage;

namespace CnoExtensions
{
    // Change the initial VL-49 or C-75 page once. Leave the user's global preset and
    // CNO's range, page cycling and automatic sensor switching untouched.
    sealed class CenterPage:IDisposable
    {
        readonly TacScreenPortalMFD host;
        readonly ManualLogSource log;
        readonly object slot;
        readonly MethodInfo set;
        readonly PageId before;
        readonly bool mercator;
        bool changed;
        public CenterPage(TacScreenPortalMFD portal,ManualLogSource logger,bool cargo=false){
            mercator=cargo;
            host=portal;log=logger;
            try{
                PortalPage page,left;
                if(!host.TryGetSlotPage(cargo?Slot.Left:Slot.Center,out page)||page==null||
                   page.Id!=(cargo?PageId.TSD:PageId.RADAR))return;
                if(!cargo && (!host.TryGetSlotPage(Slot.Left,out left)||left is PortalPageRwr))return;
                before=page.Id;
                foreach(object s in (Array)Fleet.Field(host,"_slots"))
                    if(ReferenceEquals(Fleet.Field(s,"Page"),page)){slot=s;break;}
                set=host.GetType().GetMethod("SetPage",BindingFlags.NonPublic|BindingFlags.Instance);
                if(slot==null||set==null)throw new MissingMemberException("Center slot");
                set.Invoke(host,new object[]{slot,PageId.RWR});
                changed=true;
                log.LogInfo(cargo?"C-75 left RWR selected.":"VL-49 center RWR selected.");
            }catch(Exception e){log.LogWarning("Center page: "+e.GetBaseException().Message);}
        }
        public void Dispose(){
            if(!changed||!host)return;
            changed=false;
            try{
                PortalPage left;
                if(Fleet.Field(slot,"Page") is PortalPageRwr &&
                   (mercator || (host.TryGetSlotPage(Slot.Left,out left) && left!=null && left.Id!=before)))
                    set.Invoke(host,new object[]{slot,before});
            }catch(Exception e){log.LogWarning("Center restore: "+e.GetBaseException().Message);}
        }
    }

    sealed partial class Instruments
    {
        readonly int model;
        readonly float units;
        readonly bool rotor;
        readonly float[] dividers;
        readonly RotorShaft[] shafts;
        readonly IWingAngleGauge wing;
        static readonly Color Cyan=new Color32(121,239,255,255);

        void Crossbar(float y){
            ui.Fill(4,y-2,w-8,4,Panel.Edge);
            ui.Line(4,y-2,w-4,y-2,Panel.Curve);
            for(int i=0;i<3;i++)ui.Line(8+i*6,y+2,11+i*6,y-2,Panel.Green,1.4f);
        }
        void FieldAt(bool right,float fraction,string title,string value,Color color,bool selected=false){
            float y=cy+outer*fraction;
            float width=Mathf.Min(90,cx-xL-InnerEdge(y-Mathf.Sign(fraction)*17));
            float x=right?w-xL-width:xL;
            var align=right?TMPro.TextAlignmentOptions.Right:TMPro.TextAlignmentOptions.Left;
            if(selected)SelectedSide(y-17,y+18,w-xL+3);
            else Underline(right,y-3);
            ui.Text(x,y-10,width,Mathf.Min(10,width*1.35f/title.Length),title,selected?Panel.Dark:Panel.Dim,align);
            ui.Text(x,y+9,width,Mathf.Min(16,width*1.36f/Mathf.Max(1,value.Length)),value,selected?Panel.Dark:color,align);
        }
        void Cell(float span,int i,int count,float y,string value,Color ink){
            float size=span/count;
            ui.Center(6+size*(i+.5f),y,size-4,Mathf.Min(12,(size-4)*1.38f/Mathf.Max(1,value.Length)),value,ink);
        }
        void Drift(float x,float y,float r,Vector2 velocity){
            ui.Arc(x,y,r,0,360,Panel.Edge,1);ui.Arc(x,y,r/2,0,360,Panel.Edge,1);
            ui.Line(x-r,y,x+r,y,Panel.Dim,.75f);ui.Line(x,y-r,x,y+r,Panel.Dim,.75f);
            Vector2 d=Vector2.ClampMagnitude(velocity/5,1)*(r-3);
            Color ink=velocity.magnitude>5?G.Amber:Cyan;
            ui.Line(x,y,x+d.x,y-d.y,ink,2);
            ui.Arc(x+d.x,y-d.y,2.6f,0,360,ink,1.6f);
        }
        static string BayState(Aircraft ac){
            bool found=false;
            var wm=ac.weaponManager;
            if(wm && wm.hardpointSets!=null)foreach(var set in wm.hardpointSets){
                if(set==null||set.hardpoints==null)continue;
                foreach(var hp in set.hardpoints){
                    if(hp==null||hp.bayDoors==null)continue;
                    foreach(var door in hp.bayDoors)if(door){
                        found=true;if(door.IsOpen())return "OPEN";
                    }
                }
            }
            return found?"CLOSED":"--";
        }
        void RotorLayout(Aircraft ac,FlightSample f,bool frames,bool rwr){
            bool vl=model==Fleet.Tarantula,uh=model==Fleet.Ibis;
            if(frames){
                Rail(-1,dividers);Rail(1,dividers);
                if(!vl||!rwr)Crossbar(rwr?(uh?339:295):vl?h-32:264);
                if(uh)Crossbar(rwr?392:343);
            }
            if(rwr){
                if(!f.MissileAlert)ui.Center(cx,fit.HeaderY,76,11,f.SearchText,Panel.Dim);
                if(!uh)return;
            }
            var motion=f.Motion??(f.Motion=new RotorMotion());
            motion.Read(ac);
            if(rwr)return;
            bool cruising=motion.Cruising;
            string agl=motion.Altitude,vertical=motion.Vertical;
            Vector3 v=motion.Velocity;
            if(!f.MissileAlert)ui.Center(cx,fit.HeaderY,76,11,!motion.Available?"--":cruising?"CRUISE":"HOVER",Panel.Dim);
            ui.Center(90,fit.HeaderY,71,11,motion.Heading,Panel.Green);
            ui.Center(249,fit.HeaderY,65,11,motion.GroundSpeed,Panel.Green);
            string ias=motion.Available && (uh || cruising)?F(IndicatedSpeed(ac),"0"):"--";
            string rpm="--";
            if(uh)foreach(var shaft in shafts)if(shaft){
                rpm=F(100*shaft.GetRPMRatio(),"0")+"%";break;
            }
            FieldAt(false,-.66f,uh?"IAS"+DisplayUnits.Speed:"AGL"+DisplayUnits.Height,uh?ias:agl,Panel.Green);
            FieldAt(false,0,uh?"ROTOR":"VS"+DisplayUnits.Rate,uh?rpm:vertical,Panel.Green);
            FieldAt(false,.66f,vl?"THR":"COLL",F(ac.GetInputs().throttle*100,"0")+"%",Panel.Green);
            Color fuel=f.Fuel<.15f?G.Amber:Panel.Green;
            FieldAt(true,0,"FUEL",F(100*f.Fuel,"0")+"%",fuel);
            Vector2 drift=motion.Drift;
            if(uh)FieldAt(true,.66f,"ALT"+DisplayUnits.Height,F(DisplayUnits.Alt(f.Position.Altitude(ac)),"0"),Panel.Green);
            else if(cruising||!motion.Available)FieldAt(true,.66f,"IAS"+DisplayUnits.Speed,ias,Panel.Green);
            else Drift(w-29,cy+outer*.66f,vl?17:21,drift);
            bool card=targetCard && targetCard.gameObject.activeSelf;
            float span=w-(card?(vl?98:114):12);
            string mass=vl||uh?"MASS "+UnitConverter.WeightReading(ac.GetMass()):null;
            if(vl || uh){
                if(f.Cargo==null)f.Cargo=new RotorCargo();
                f.Cargo.Read(ac,uh);
            }
            if(vl){
                Cell(span,0,3,h-16,mass,Panel.Green);
                Cell(span,1,3,h-16,"TILT "+(wing==null?"--":F(wing.GetWingAngle(),"0")+"°"),Panel.Green);
                Cell(span,2,3,h-16,"CARGO "+f.Cargo.Total,Panel.Green);
                return;
            }
            if(uh){
                Cell(span,0,3,282,mass,Panel.Green);
                string combined=f.Cargo.Combined;
                if(combined!="EMPTY" && combined!="--"){
                    Cell(span,1,3,282,"BAY "+combined,Panel.Green);
                    Cell(span,2,3,282,"CARGO "+f.Cargo.Total,Panel.Green);
                }else{
                    Cell(span,1,3,282,"FWD "+f.Cargo.Forward,Panel.Green);
                    Cell(span,2,3,282,"AFT "+f.Cargo.Aft,Panel.Green);
                }
            }else{
                var current=ac.weaponManager?ac.weaponManager.currentWeaponStation:null;
                Cell(span,0,3,282,RotorStores.Name(current),Panel.Green);
                Cell(span,1,3,282,current==null?"--":current.GetAmmoReadout(),Panel.Green);
                Cell(span,2,3,282,"BAY "+BayState(ac),Panel.Green);
            }
            ui.Line(6,299,6+span,299,Panel.Edge);
            Cell(span,0,3,316,"BASE "+f.BaseDistance,Panel.Green);
            Cell(span,1,3,316,"ETE "+f.Ete,Panel.Green);
            Cell(span,2,3,316,"END "+f.Endurance,fuel);
            Gauge(6,330,f.Fuel,fuel,span);
            if(!uh)return;
            float mid=(343+h)/2;
            ui.Center(cx,360,150,12,cruising?"GROUND TRACK":DisplayUnits.Metric?"DRIFT / 9.3 KM/H":"DRIFT / 5 KT",Panel.Dim);
            if(motion.Available && !cruising)Drift(cx,mid,44,drift);
            else ui.Center(cx,mid,90,23,motion.Available?Bearing(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg):"--",Cyan);
            for(int i=0;i<2;i++){
                float x=i==0?55:w-55;
                ui.Center(x,mid-22,92,12,i==0?"AGL"+DisplayUnits.Height:"VS"+DisplayUnits.Rate,Panel.Dim);
                ui.Line(x-42,mid-10,x+42,mid-10,Panel.Edge);
                ui.Center(x,mid+11,96,23,i==0?agl:vertical,Panel.Green);
            }
            ui.Center(cx,h-14,315,12,!motion.Available?"--":cruising?motion.GroundSpeed+DisplayUnits.Speed:
                (drift.y<0?"AFT ":"FWD ")+F(DisplayUnits.FromKnots(Mathf.Abs(drift.y)),"0.0")+DisplayUnits.Speed+"   /   "+
                (drift.x<0?"L ":"R ")+F(DisplayUnits.FromKnots(Mathf.Abs(drift.x)),"0.0")+DisplayUnits.Speed,Cyan);
        }
        void RotorReceiver(Aircraft ac,RwrThreatEntry main,string kind,Color ink,FlightSample flight){
            bool vl=model==Fleet.Tarantula,uh=model==Fleet.Ibis;
            string signal=flight.SignalText;
            string bearing=main==null?"--":Bearing(main.RelativeBearing);
            string mode=CountermeasureProgram.Runs(ac)?"PRG":"MAN";
            FieldAt(false,vl?-.6975f:-.81f,"PRIMARY",kind,ink);
            FieldAt(!vl,vl?-.2325f:-.81f,"REL BRG",bearing,Panel.Green);
            FieldAt(false,vl?.2325f:.81f,"SIGNAL",signal,ink);
            FieldAt(!vl,vl?.6975f:.81f,"MODE",mode,Panel.Green);
            if(!vl){
                float y=uh?353:306;
                Cell(w-12,0,4,y,flight.AirText,Panel.Green);
                Cell(w-12,1,4,y,flight.SamText,flight.Sam>0?G.Amber:Panel.Green);
                Cell(w-12,2,4,y,flight.OtherText,Panel.Green);
                Cell(w-12,3,4,y,flight.MissileText,flight.Missiles>0?G.Missile:Panel.Green);
                ui.Line(6,y+(uh?13:9),w-6,y+(uh?13:9),Panel.Edge);
                if(uh){
                    Cell(w-12,0,3,379,flight.Motion.Heading,Panel.Green);
                    Cell(w-12,1,3,379,"AGL "+flight.Motion.Altitude,Panel.Green);
                    Cell(w-12,2,3,379,"VS "+flight.Motion.Vertical,Panel.Green);
                }
            }
            int[] cm=flight.Countermeasures(ac);
            int active=flight.SelectedCM;
            for(int i=0;i<4;i++){
                string value=flight.CMText(i);
                Color col=cm[i]<0?Panel.Dim:cm[i]==0?G.Amber:Panel.Green;
                if(vl){FieldAt(true,(i-1.5f)*.465f,Names[i],value,col,i==active);continue;}
                float x=6+82*i;
                if(!uh){
                    if(i==active)ui.Fill(x,318,82,18,Panel.Green);
                    Cell(w-12,i,4,327,flight.CMText(i,true),i==active?Panel.Dark:col);
                }else{
                    if(i==active)ui.Fill(x+2,400,78,22,Panel.Green);
                    ui.Center(x+41,411,78,13,Names[i],i==active?Panel.Dark:Panel.Dim);
                    ui.Center(x+41,441,78,21,value,col);
                    if(i==1 && cm[i]>=0)Gauge(x+9,464,cm[i]*.01f,col,64);
                    else ui.Center(x+41,467,78,10,i==active?"SELECTED":cm[i]<0?"N/A":cm[i]==0?"OUT":"RDY",col);
                }
            }
        }
    }
}
