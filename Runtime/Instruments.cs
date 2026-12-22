using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using CnoEvil.Components;
using CnoEvil.Core;
using G = CnoEvil.Core.PortalMFDGraphics;

namespace CnoExtensions
{
    sealed class FlightSample
    {
        public float Fuel, Load, Peak;
        public string Endurance = "--:--";
        public string BaseDistance = "--", Ete = "--:--";
        float sampleTime, previousFuel, burn, nextNav;

        public void Reset()
        {
            sampleTime = -1;
            burn = Peak = nextNav = 0;
            Endurance = Ete = "--:--";
            BaseDistance = "--";
        }

        static string Duration(float seconds)
        {
            if (seconds < 0 || seconds >= 60000) return "--:--";
            int s = (int)seconds;
            return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
        }

        public void Sample(Aircraft ac)
        {
            Load = Vector3.Dot(ac.accel + Vector3.up, ac.transform.up);
            Peak = Mathf.Max(Peak, Load);
            Fuel = Mathf.Clamp01(ac.GetFuelLevel());
            float now = Time.time;
            float quantity = ac.GetFuelQuantity();
            if (sampleTime < 0 || quantity > previousFuel)
            {
                sampleTime = now;
                previousFuel = quantity;
                burn = 0;
                Endurance = "--:--";
            }
            if (now - sampleTime >= 5)
            {
                float rate = (previousFuel - quantity)/(now - sampleTime);
                burn = burn > 0 ? Mathf.Lerp(burn, rate, .35f) : rate;
                Endurance = burn > .0001f && rate > 0 ? Duration(quantity/burn) : "--:--";
                previousFuel = quantity;
                sampleTime = now;
            }
            if (now < nextNav) return;
            nextNav = now + 1;
            BaseDistance = "--";
            Ete = "--:--";
            Airbase ab;
            if (ac.NetworkHQ != null && ac.NetworkHQ.TryGetNearestAirbase(ac.transform.position, out ab)
                && ab && ab.center)
            {
                Vector3 delta = ab.center.position - ac.transform.position;
                delta.y = 0;
                BaseDistance = (delta.magnitude / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " KM";
                float closing = ac.rb ? Vector3.Dot(ac.rb.linearVelocity, delta.normalized) : 0;
                if (closing > 5) Ete = Duration(delta.magnitude / closing);
            }
        }
    }

    sealed class Instruments : IDisposable
    {
        public readonly PortalPage Page;
        readonly Panel ui;
        readonly List<GameObject> hiddenTicks = new List<GameObject>();
        readonly List<PortalContact> contacts;
        readonly float w, h, cx, cy, radius, outer, column, xL, xR;
        readonly int[] cm = new int[4];
        static readonly string[] Names = { "FLARE", "ECM", "CHAFF", "DECOY" };
        static readonly float[] TsdLeft = { .09f,.27f,.423f,.56f,.705f,.865f };
        static readonly float[] TsdRight = { .085f,.28f,.51f,.82f };
        static readonly float[] RwrLeft = { .09f,.29f,.49f,.67f };
        static readonly float[] RwrRight = { .09f,.29f,.56f };
        static readonly FieldInfo ContactField = typeof(PortalPagePlan).GetField("Contacts", BindingFlags.Instance | BindingFlags.NonPublic);
        public bool Valid { get { return ui && Page.Root; } }

        public Instruments(TacScreenPortalMFD host, PortalPage page)
        {
            Page = page;
            w = page.Width;
            h = page.Height;
            cx = w/2 + G.ScopeCenter.x;
            cy = h/2 - G.ScopeCenter.y;
            radius = Mathf.Min(w,h)/2 - G.ScopeInset;
            outer = radius + Mathf.Min(9, radius * .07f);
            column = Mathf.Min(64, cx - outer - 10);
            xL = 9;
            xR = w-column-xL;
            if (page is PortalPageTsd && ContactField != null)
                contacts = ContactField.GetValue(page) as List<PortalContact>;
            var size = new Vector2(w,h);
            ui = Panel.Create(page.Root, host.Font, page.Id.ToString(), Vector2.zero, size, w, h);
            if (page is PortalPageRwr)
            {
                var scope = page.Root.Find("Scope");
                if (scope)
                {
                    foreach (Transform child in scope)
                    {
                        RectTransform tick = child as RectTransform;
                        if (!tick || tick.name != "Tick" || !tick.gameObject.activeSelf ||
                            Mathf.Abs(tick.anchoredPosition.y)>1 || Mathf.Abs(tick.anchoredPosition.x)<radius-2) continue;
                        hiddenTicks.Add(tick.gameObject);
                        tick.gameObject.SetActive(false);
                    }
                }
            }
        }

        public void Dispose()
        {
            foreach (var tick in hiddenTicks) if (tick) tick.SetActive(true);
            if (ui) { ui.gameObject.SetActive(false); UnityEngine.Object.Destroy(ui.gameObject); }
        }

        float RailX(int side, float y)
        {
            return cx + side*Mathf.Sqrt(Mathf.Max(0,outer*outer-(y-cy)*(y-cy)));
        }

        void Rail(int side, float[] separators)
        {
            float edge = side<0 ? 4 : w-4;
            float half = Mathf.Min(2.2f,h*.0075f);
            foreach (float row in separators)
            {
                float y = row*h;
                float a = RailX(side,y-half), b = RailX(side,y+half);
                ui.Band(Mathf.Min(a,edge),Mathf.Max(a,edge),y-half,
                        Mathf.Min(b,edge),Mathf.Max(b,edge),y+half,new Color32(12,66,45,255));
                ui.Line(a,y-half,edge,y-half,Panel.Curve,1);
                ui.Line(b,y+half,edge,y+half,Panel.Edge,1);
                for (int i=0;i<3;i++)
                {
                    float x=edge-side*(4+i*6);
                    ui.Line(x,y+half,x-side*3,y-half,Panel.Green,1.45f);
                }
            }
            ui.Arc(cx,cy,outer,side<0 ? 104 : -76,side<0 ? 256 : 76,Panel.Curve,1);
        }

        void Block(float x, float row, string label, string value, Color color)
        {
            float y = h*row;
            bool right = x>cx;
            var align = right ? TMPro.TextAlignmentOptions.Right : TMPro.TextAlignmentOptions.Left;
            ui.Text(x,y,column,9.5f,label,Panel.Dim,align);
            float start = right ? x+3 : x;
            ui.Line(start,y+6,start+column-3,y+6,Panel.Edge,.9f);
            ui.Text(x,y+16,column,13,value,color,align);
        }

        void Gauge(float x, float y, float amount, Color color)
        {
            float step=(column-4)/10;
            for (int i=0;i<10;i++)
                ui.Fill(x+i*step,y,step*.68f,5,i<Mathf.RoundToInt(amount*10)?color:Panel.Edge);
        }

        public void Refresh(Aircraft ac, FlightSample flight, bool frames)
        {
            bool rwr = Page is PortalPageRwr;
            ui.Begin();
            if (frames)
            {
                Rail(-1,rwr?RwrLeft:TsdLeft);
                Rail(1,rwr?RwrRight:TsdRight);
            }
            if (rwr) Receiver(ac); else Tactical(ac,flight);
            ui.End();
        }

        static string F(float n, string fmt) { return n.ToString(fmt,CultureInfo.InvariantCulture); }
        static string Bearing(float n) { return (Mathf.RoundToInt(Mathf.Repeat(n,360f))%360).ToString("000")+"°"; }

        void Tactical(Aircraft ac, FlightSample f)
        {
            Vector3 forward=ac.transform.forward;
            float alt = ac.GlobalPosition().y;
            // Equivalent airspeed from the local air density, in knots.
            Vector3 air = ac.rb ? ac.rb.linearVelocity-ac.GetWindVelocity() : Vector3.zero;
            float density = ac.GetAirDensity()/Mathf.Max(.001f, LevelInfo.GetAirDensity(0));
            float indicated=air.magnitude*Mathf.Sqrt(Mathf.Max(0,density))*1.94384f;
            ui.Text(63,12,74,10,"G "+F(f.Load,"+0.0;-0.0;0.0"),Panel.Green);
            ui.Text(w-132,12,74,10,"MAX "+F(f.Peak,"0.0"),Panel.Dim);
            Block(xL,.14f,"HDG",Bearing(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg),Panel.Green);
            Block(xL,.31f,"IAS KT",F(indicated,"0"),Panel.Green);
            Block(xL,.453f,"ALT FT",F(alt*3.28084f,"0"),Panel.Green);
            Block(xL,.593f,"MACH",F(ac.speed / LevelInfo.GetSpeedOfSound(alt),"0.00"),Panel.Green);
            Color fuel = f.Fuel < .15f ? G.Amber : Panel.Green;
            Block(xL,.735f,"FUEL",F(100*f.Fuel,"0")+"%",fuel);
            Gauge(xL,.735f*h+26,f.Fuel,fuel);
            ui.Text(xL,h*.902f,108,10,"BASE "+f.BaseDistance,Panel.Green);
            ui.Text(xL,h*.949f,95,10,"ETE  "+f.Ete,Panel.Dim);
            ui.Center(cx,h-7,75,9,"END "+f.Endurance,Panel.Dim);
            var radar=ac.radar;
            Block(xR,.337f,"RDR",!radar?"--":radar.activated?"SCAN":"STBY",Panel.Green);
            if (radar) ui.Text(xR,h*.337f+31,column,10,F(RadarPhysics.ScanHalfAngleDeg(radar)*2,"0")+"°",Panel.Dim,TMPro.TextAlignmentOptions.Right);
            string vc="--", targetAlt="--";
            // Only reuse the already filtered positions and velocities visible to the TSD.
            if (contacts!=null && CombatHUD.i!=null && CombatHUD.i.HasTargets)
            {
                var targets=CombatHUD.i.GetTargetList();
                if (targets!=null && targets.Count>0)
                    foreach (PortalContact c in contacts)
                    {
                        if (c.Unit!=targets[0] || !c.Live || c.PassiveFix || c.Unlocated) continue;
                        Vector3 d=c.WorldPos-ac.transform.position;
                        targetAlt=F((alt+d.y)*3.28084f,"0");
                        d.y=0;
                        if (c.HasVelocity && ac.rb)
                            vc=F(Vector3.Dot(ac.rb.linearVelocity-c.Velocity,d.normalized)*1.94384f,"+0;-0;0");
                        break;
                    }
            }
            Block(xR,.567f,"VC KT",vc,Panel.Green);
            Block(xR,.706f,"TGT FT",targetAlt,Panel.Green);
            // The native target card keeps its tier, bearing and range at the bottom right.
        }

        void Receiver(Aircraft ac)
        {
            for (int s=-1;s<=1;s+=2)
                for (int j=-1;j<=1;j+=2)
                {
                    float a=j*.05236f;
                    ui.Line(cx+s*radius*Mathf.Cos(a),cy+radius*Mathf.Sin(a),
                            cx+s*(radius-12)*Mathf.Cos(a),cy+(radius-12)*Mathf.Sin(a),G.MidGreen,1.3f);
                }
            var rwr=PhysRWRReceiver.Get(ac);
            RwrThreatEntry main=null;
            string kind="--";
            int air=0,sam=0,other=0,missile=0,tracks=0;
            if (rwr!=null)
            {
                foreach (var t in rwr.ActiveThreats)
                {
                    if (t==null || !t.EmitterUnit) continue;
                    if (t.IsActiveSeeker || t.EmitterUnit is Missile) { missile++; continue; }
                    string label="UNK";
                    if (rwr.Capabilities.CanClassifyThreats)
                    {
                        if (t.EmitterUnit is Aircraft) label="AIR";
                        else if (t.EmitterUnit is Ship) label="NAV";
                        else label=TargetIdentification.GetLabel(t.EmitterUnit, IdentTier.Mid);
                    }
                    if (label=="AIR") air++;
                    else if (label=="SAM") sam++;
                    else other++;
                    if (t.State==RwrThreatState.Track || t.State==RwrThreatState.MissileGuidance) tracks++;
                    if (main==null || t.SignalStrength01>main.SignalStrength01) { main=t; kind=label; }
                }
                var warnings=MissileWarningModel.GetWarnings(ac);
                if (warnings!=null)
                    foreach (var warning in warnings.Values)
                        if (warning.Warned && warning.HasKinematics && warning.Missile && !rwr.HearsMissile(warning.Missile)) missile++;
            }
            bool guide=main!=null && main.State==RwrThreatState.MissileGuidance;
            bool locked=main!=null && main.State==RwrThreatState.Track;
            Color ink=guide?G.Missile:locked?G.Amber:Panel.Green;
            ui.Text(76,12,60,10,"TRK  "+tracks,tracks>0?G.Amber:Panel.Dim);
            ui.Text(w-126,12,60,10,"SRC  "+(air+sam+other+missile),Panel.Green);
            Block(xL,.135f,"PRIMARY",kind,ink);
            ui.Text(xL,h*.135f+30,column,10,main==null?"":guide?"GUIDE":locked?"LOCK":"SEARCH",ink);
            float power=main==null?0:Mathf.Clamp01(main.SignalStrength01);
            Block(xL,.331f,"SIGNAL",main==null?"--":F(power*100,"0")+"%",ink);
            Gauge(xL,h*.331f+26,power,ink);
            Block(xL,.545f,"REL BRG",main==null?"--":Bearing(main.RelativeBearing),ink);
            ui.Text(xL,h*.725f,column,9.5f,"CONTACTS",Panel.Dim);
            ui.Line(xL,h*.725f+6,xL+column-3,h*.725f+6,Panel.Edge);
            Contact(.79f,"AIR",air,Panel.Green);
            Contact(.84f,"SAM",sam,G.Amber);
            Contact(.89f,"OTH",other,Panel.Green);
            Contact(.94f,"MSL",missile,G.Missile);
            Countermeasures(ac);
        }

        void Contact(float row,string name,int n,Color ink)
        {
            ui.Text(xL,h*row,column,11,name,n>0?ink:Panel.Dim);
            ui.Text(xL+column*.65f,h*row,25,11,n.ToString(),n>0?ink:Panel.Dim);
        }

        void Countermeasures(Aircraft ac)
        {
            var manager=ac.countermeasureManager;
            var stations=manager==null?null:ChaffDispenserSetup.Stations(manager);
            int active=-1;
            for(int i=0;i<4;i++) cm[i]=-1;
            if (stations!=null)
                for(int i=0;i<stations.Count;i++)
                {
                    object station=stations[i];
                    var first=ChaffDispenserSetup.FirstCountermeasure(station);
                    int type=DecoyDispenserSetup.IsDecoyStation(station)?3:
                        ChaffDispenserSetup.IsChaffStation(station)?2:
                        first is RadarJammer?1:first is FlareEjector?0:-1;
                    if(type<0)continue;
                    if(manager.activeIndex==i)active=type;
                    if(type==1)
                    {
                        var supply=ac.GetPowerSupply();
                        if(supply!=null)cm[1]=Mathf.RoundToInt(100*Mathf.Clamp01(supply.GetCharge()));
                    }
                    else cm[type]=Mathf.Max(0,cm[type])+ChaffDispenserSetup.StationAmmo(station);
                }
            Block(xR,.135f,"DECOY",cm[3]<0?"--":cm[3]==0?"OUT":"RDY",cm[3]==0?G.Amber:Panel.Green);
            Block(xR,.38f,"MODE",CountermeasureProgram.Runs(ac)?"PRG":"MAN",Panel.Green);
            float x=xR-5, width=column+6;
            ui.Text(x,h*.645f,width,10,"CM SEL",Panel.Dim);
            ui.Line(x,h*.645f+6,x+width,h*.645f+6,Panel.Edge);
            for(int i=0;i<4;i++)
            {
                float y=h*(.713f+i*.071f);
                if(i==active)ui.Fill(x,y-8.5f,width,17,Panel.Green);
                Color ink=i==active?Panel.Dark:cm[i]<0?Panel.Edge:cm[i]==0?G.Amber:Panel.Dim;
                float size=Mathf.Min(11,width/6.4f);
                ui.Text(x+2,y,width,size,Names[i],ink);
                ui.Text(x,y,width-2,size,cm[i]<0?"--":cm[i].ToString()+(i==1?"%":""),ink,TMPro.TextAlignmentOptions.Right);
            }
        }
    }
}
