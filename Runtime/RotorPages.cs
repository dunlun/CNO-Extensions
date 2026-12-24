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
    // Change the initial VL-49 page once. Leave the user's global preset and
    // CNO's range, page cycling and automatic sensor switching untouched.
    sealed class CenterPage:IDisposable
    {
        readonly TacScreenPortalMFD host;
        readonly ManualLogSource log;
        readonly object slot;
        readonly MethodInfo set;
        readonly PageId before;
        bool changed;
        public CenterPage(TacScreenPortalMFD portal,ManualLogSource logger){
            host=portal;log=logger;
            try{
                PortalPage page,left;
                if(!host.TryGetSlotPage(Slot.Center,out page)||page==null||page.Id!=PageId.RADAR ||
                   !host.TryGetSlotPage(Slot.Left,out left)||left is PortalPageRwr)return;
                before=page.Id;
                foreach(object s in (Array)Fleet.Field(host,"_slots"))
                    if(ReferenceEquals(Fleet.Field(s,"Page"),page)){slot=s;break;}
                set=host.GetType().GetMethod("SetPage",BindingFlags.NonPublic|BindingFlags.Instance);
                if(slot==null||set==null)throw new MissingMemberException("Center slot");
                set.Invoke(host,new object[]{slot,PageId.RWR});
                changed=true;
                log.LogInfo("VL-49 center RWR selected.");
            }catch(Exception e){log.LogWarning("Center page: "+e.GetBaseException().Message);}
        }
        public void Dispose(){
            if(!changed||!host)return;
            changed=false;
            try{
                PortalPage left;
                if(Fleet.Field(slot,"Page") is PortalPageRwr &&
                   host.TryGetSlotPage(Slot.Left,out left) && left!=null && left.Id!=before)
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
        bool cruising;
        string heading,agl,vertical;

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
                Crossbar(27);
                Rail(-1,dividers);Rail(1,dividers);
                if(!vl||!rwr)Crossbar(rwr?(uh?339:295):vl?h-32:264);
                if(uh)Crossbar(rwr?392:343);
            }
            Vector3 nose=ac.transform.forward;
            Vector2 forward=new Vector2(nose.x,nose.z).normalized;
            Vector3 v=ac.rb?ac.rb.linearVelocity:Vector3.zero;
            Vector2 ground=new Vector2(v.x,v.z)*1.94384f;
            float speed=ground.magnitude;
            if(speed>12)cruising=true;
            if(speed<9)cruising=false;
            heading=Bearing(Mathf.Atan2(nose.x,nose.z)*Mathf.Rad2Deg);
            agl=F(ac.radarAlt*3.28084f,"0");
            vertical=ac.rb?F(v.y*196.8504f,"+0;-0;0"):"--";
            if(!f.MissileAlert)ui.Center(cx,12,76,11,rwr?f.SearchText:!ac.rb?"--":cruising?"CRUISE":"HOVER",Panel.Dim);
            if(rwr)return;
            ui.Center(90,12,71,11,"HDG "+heading,Panel.Green);
            ui.Center(249,12,65,11,"GS "+(ac.rb?F(speed,"0"):"--"),Panel.Green);
            string ias=ac.rb?F(IndicatedKnots(ac),"0"):"--";
            string rpm="--";
            if(uh)foreach(var shaft in shafts)if(shaft){
                rpm=F(100*shaft.GetRPMRatio(),"0")+"%";break;
            }
            FieldAt(false,-.66f,uh?"IAS KT":"AGL FT",uh?ias:agl,Panel.Green);
            FieldAt(false,0,uh?"ROTOR":"VS FPM",uh?rpm:vertical,Panel.Green);
            FieldAt(false,.66f,vl?"THR":"COLL",F(ac.GetInputs().throttle*100,"0")+"%",Panel.Green);
            Color fuel=f.Fuel<.15f?G.Amber:Panel.Green;
            FieldAt(true,0,"FUEL",F(100*f.Fuel,"0")+"%",fuel);
            Vector2 drift=new Vector2(ground.x*forward.y-ground.y*forward.x,Vector2.Dot(ground,forward));
            if(uh)FieldAt(true,.66f,"ALT FT",F(ac.GlobalPosition().y*3.28084f,"0"),Panel.Green);
            else if(cruising||!ac.rb)FieldAt(true,.66f,"IAS KT",ias,Panel.Green);
            else Drift(w-29,cy+outer*.66f,vl?17:21,drift);
            bool card=targetCard && targetCard.gameObject.activeSelf;
            float span=w-(card?(vl?98:114):12);
            string mass="MASS "+F(ac.GetMass()*.001f,"0.0")+" T";
            var current=ac.weaponManager?ac.weaponManager.currentWeaponStation:null;
            if(vl){
                Cell(span,0,3,h-16,mass,Panel.Green);
                Cell(span,1,3,h-16,"TILT "+(wing==null?"--":F(wing.GetWingAngle(),"0")+"°"),Panel.Green);
                Cell(span,2,3,h-16,"CARGO "+RotorStores.Cargo(ac),Panel.Green);
                return;
            }
            if(uh){
                Cell(span,0,3,282,mass,Panel.Green);
                string combined=RotorStores.Bay(ac,"cargoBayMount");
                if(combined!="EMPTY" && combined!="--"){
                    Cell(span,1,3,282,"BAY "+combined,Panel.Green);
                    Cell(span,2,3,282,"CARGO "+RotorStores.Cargo(ac),Panel.Green);
                }else{
                    Cell(span,1,3,282,"FWD "+RotorStores.Bay(ac,"cargoBayMount_F"),Panel.Green);
                    Cell(span,2,3,282,"AFT "+RotorStores.Bay(ac,"cargoBayMount_R"),Panel.Green);
                }
            }else{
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
            ui.Center(cx,360,150,12,cruising?"GROUND TRACK":"DRIFT / 5 KT",Panel.Dim);
            if(ac.rb && !cruising)Drift(cx,mid,44,drift);
            else ui.Center(cx,mid,90,23,ac.rb?Bearing(Mathf.Atan2(v.x,v.z)*Mathf.Rad2Deg):"--",Cyan);
            for(int i=0;i<2;i++){
                float x=i==0?55:w-55;
                ui.Center(x,mid-22,92,12,i==0?"AGL FT":"VS FPM",Panel.Dim);
                ui.Line(x-42,mid-10,x+42,mid-10,Panel.Edge);
                ui.Center(x,mid+11,96,23,i==0?agl:vertical,Panel.Green);
            }
            ui.Center(cx,h-14,315,12,!ac.rb?"--":cruising?"GS "+F(speed,"0")+" KT":
                (drift.y<0?"AFT ":"FWD ")+F(Mathf.Abs(drift.y),"0.0")+" KT   /   "+
                (drift.x<0?"L ":"R ")+F(Mathf.Abs(drift.x),"0.0")+" KT",Cyan);
        }
        void RotorReceiver(Aircraft ac,RwrThreatEntry main,string kind,Color ink,FlightSample flight){
            bool vl=model==Fleet.Tarantula,uh=model==Fleet.Ibis;
            string signal=main==null?"--":F(Mathf.Clamp01(main.SignalStrength01)*100,"0")+"%";
            string bearing=main==null?"--":Bearing(main.RelativeBearing);
            string mode=CountermeasureProgram.Runs(ac)?"PRG":"MAN";
            FieldAt(false,vl?-.6975f:-.81f,"PRIMARY",kind,ink);
            FieldAt(!vl,vl?-.2325f:-.81f,"REL BRG",bearing,Panel.Green);
            FieldAt(false,vl?.2325f:.81f,"SIGNAL",signal,ink);
            FieldAt(!vl,vl?.6975f:.81f,"MODE",mode,Panel.Green);
            if(!vl){
                float y=uh?353:306;
                Cell(w-12,0,4,y,"AIR "+flight.Reading(flight.Air),Panel.Green);
                Cell(w-12,1,4,y,"SAM "+flight.Reading(flight.Sam),flight.Sam>0?G.Amber:Panel.Green);
                Cell(w-12,2,4,y,"OTH "+flight.Reading(flight.Other),Panel.Green);
                Cell(w-12,3,4,y,"MSL "+flight.Reading(flight.Missiles),flight.Missiles>0?G.Missile:Panel.Green);
                ui.Line(6,y+(uh?13:9),w-6,y+(uh?13:9),Panel.Edge);
                if(uh){
                    Cell(w-12,0,3,379,"HDG "+heading,Panel.Green);
                    Cell(w-12,1,3,379,"AGL "+agl,Panel.Green);
                    Cell(w-12,2,3,379,"VS "+vertical,Panel.Green);
                }
            }
            int active=ReadCM(ac,cm);
            for(int i=0;i<4;i++){
                string value=cm[i]<0?"--":cm[i].ToString()+(i==1?"%":"");
                Color col=cm[i]<0?Panel.Dim:cm[i]==0?G.Amber:Panel.Green;
                if(vl){FieldAt(true,(i-1.5f)*.465f,Names[i],value,col,i==active);continue;}
                float x=6+82*i;
                if(!uh){
                    if(i==active)ui.Fill(x,318,82,18,Panel.Green);
                    Cell(w-12,i,4,327,Names[i]+" "+value,i==active?Panel.Dark:col);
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
