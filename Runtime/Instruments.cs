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
    // One instance per fixed label. Retain only its most recent formatted value.
    struct Readout
    {
        int last;
        string text,suffix;
        public string WithUnit(int value,string unit){
            if(text==null || value!=last || suffix!=unit){
                suffix=unit;
                last=value;
                text=value.ToString(CultureInfo.InvariantCulture)+unit;
            }
            return text;
        }
        public string Show(string prefix,int value,bool percent=false){
            if(text==null || value!=last){
                last=value;
                text=prefix+(value<0?"--":value.ToString(CultureInfo.InvariantCulture)+(percent?"%":""));
            }
            return text;
        }
    }

    sealed class FlightSample
    {
        public float Fuel, Load, Peak;
        float lastLoad,lastPeak;
        string loadText,peakText;
        public string LoadText {
            get{
                if(loadText==null || lastLoad!=Load){
                    loadText="G "+Load.ToString("+0.0;-0.0;0.0",CultureInfo.InvariantCulture);
                    lastLoad=Load;
                }
                return loadText;
            }
        }
        public string PeakText {
            get{
                if(peakText==null || lastPeak!=Peak){
                    peakText="MAX "+Peak.ToString("0.0",CultureInfo.InvariantCulture);
                    lastPeak=Peak;
                }
                return peakText;
            }
        }
        public string Endurance = "--:--";
        public string BaseDistance = "--", Ete = "--:--";
        float sampleTime, previousFuel, burn, nextNav;
        public FuelPlan Plan;
        bool navMetric;
        public bool MissileAlert, Flash;
        public RwrThreatEntry Primary;
        public string Kind;
        public int Air,Sam,Other,Missiles,Searches,Locks,Guidance;
        public int Tracks { get {return Locks+Guidance;} }
        public bool HasReceiver;
        static readonly string[] numbers=new string[256],bearings=new string[360],percentages=new string[101];
        public string Reading(int value){
            if(!HasReceiver || value<0)return "--";
            return Quantity(value);
        }
        public static string Quantity(int value){
            if(value<0 || value>=numbers.Length)return value.ToString(CultureInfo.InvariantCulture);
            return numbers[value]??(numbers[value]=value.ToString(CultureInfo.InvariantCulture));
        }
        public static string Bearing(float angle){
            if(float.IsNaN(angle)||float.IsInfinity(angle))return "--";
            int n=Mathf.RoundToInt(Mathf.Repeat(angle,360f))%360;
            return bearings[n]??(bearings[n]=n.ToString("000",CultureInfo.InvariantCulture)+"°");
        }
        public float Signal {
            get{
                if(Primary==null)return -1;
                float strength=Primary.SignalStrength01;
                return float.IsNaN(strength)||float.IsInfinity(strength)?-1:Mathf.Clamp01(strength);
            }
        }
        public string SignalText {
            get{
                float strength=Signal;
                if(strength<0)return "--";
                int n=(int)Math.Round(strength*100,MidpointRounding.AwayFromZero);
                return percentages[n]??(percentages[n]=n.ToString(CultureInfo.InvariantCulture)+"%");
            }
        }
        Readout search,locked,guide,track,source,air,sam,other,missile,warningCount;
        public string SearchText {get{return search.Show("SRCH ",HasReceiver?Searches:-1);}}
        public string LockText {get{return locked.Show("LOCK ",HasReceiver?Locks:-1);}}
        public string GuideText {get{return guide.Show("GUIDE ",HasReceiver?Guidance:-1);}}
        public string TrackText {get{return track.Show("TRK  ",HasReceiver?Tracks:-1);}}
        public string SourceText {get{return source.Show("SRC  ",HasReceiver?Air+Sam+Other+Missiles:-1);}}
        public string AirText {get{return air.Show("AIR ",HasReceiver?Air:-1);}}
        public string SamText {get{return sam.Show("SAM ",HasReceiver?Sam:-1);}}
        public string OtherText {get{return other.Show("OTH ",HasReceiver?Other:-1);}}
        public string MissileText {get{return missile.Show("MSL ",HasReceiver?Missiles:-1);}}
        public string MissileWarningText {get{return Missiles>0?warningCount.Show("MISSILE ",Missiles):"MISSILE";}}

        readonly int[] quantities=new int[4];
        readonly Readout[] values=new Readout[4],named=new Readout[4];
        Aircraft cmOwner;
        public int SelectedCM {get;private set;}
        public int[] Countermeasures(Aircraft ac){
            if(!ReferenceEquals(cmOwner,ac)){
                SelectedCM=Instruments.ReadCM(ac,quantities);
                cmOwner=ac;
            }
            return quantities;
        }
        static readonly string[] prefixes={"FLARE ","ECM ","CHAFF ","DECOY "};
        public string CMText(int i,bool includeName=false){
            return includeName?named[i].Show(prefixes[i],quantities[i],i==1):values[i].Show("",quantities[i],i==1);
        }
        public readonly ContactBuffer Contacts=new ContactBuffer();
        public readonly OpenScope Picture=new OpenScope();
        public bool Enhanced,HmdMissiles;
        float flashStart;
        // A heard warning may be backed by the illuminator alone. Count its
        // missile now; use a separate seeker bearing only if one is present.
        readonly Dictionary<Missile,bool> warningContacts=new Dictionary<Missile,bool>();

        public void Reset()
        {
            sampleTime = -1;
            Plan=null;
            MissileAlert=Flash=false;
            Picture.Forget();
            ClearReceiver();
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

        void ClearReceiver(){
            cmOwner=null;
            HasReceiver=false;
            Primary=null;Kind="--";
            Air=Sam=Other=Missiles=Searches=Locks=Guidance=0;
            Picture.Clear();Contacts.Clear();
            warningContacts.Clear();
        }

        // A valid warning can have no horizontal direction (directly above
        // or below, or the aircraft is vertical). Keep its alert without
        // inventing a nose-on bearing.
        static bool WarningBearing(Aircraft ac,Vector3 position,out float bearing,out float distance){
            bearing=distance=0;
            Vector3 v=position-ac.transform.position,nose=ac.transform.forward;
            if(!(v.x*v.x+v.z*v.z>.0001f) || !(nose.x*nose.x+nose.z*nose.z>.000001f))return false;
            float range=v.magnitude;
            if(float.IsNaN(range)||float.IsInfinity(range))return false;
            bearing=(Mathf.Atan2(v.x,v.z)-Mathf.Atan2(nose.x,nose.z))*Mathf.Rad2Deg;
            distance=Mathf.Clamp01(range/20000f);
            return true;
        }

        // Share one receiver pass. A retained strobe can outlive guidance.
        public void SampleWarning(Aircraft ac,bool collect,DroneRwr drone=null)
        {
            if(drone!=null)drone.Begin();
            bool enhanced=Enhanced && drone==null;
            bool directions=enhanced || (HmdMissiles && drone==null);
            ClearReceiver();
            var receiver=PhysRWRReceiver.Get(ac);
            bool incoming=false;
            HasReceiver=receiver && receiver.isActiveAndEnabled && receiver.AttachedAircraft==ac;
            if(HasReceiver){
                float now=Time.time;
                Contacts.Classify=receiver.Capabilities.CanClassifyThreats;
                // HearsMissile can expire before ActiveThreats drops the old
                // seeker. Prefer the permitted warning position in that gap.
                var warnings=MissileWarningModel.GetWarnings(ac);
                if(warnings!=null)foreach(var warning in warnings.Values){
                    if(warning==null || !warning.Warned || !warning.Missile || warning.Missile.disabled)continue;
                    incoming=true;
                    Missiles++;
                    // A held alert remains valid after its position expires.
                    // Prefer a receiver bearing then, never a stale range or trend.
                    bool useReceiver=!(directions || drone!=null) || !warning.HasPosition ||
                        !warning.HasKinematics || !MissileWarningModel.KnowsRange(ac,warning.Missile) ||
                        receiver.HearsMissile(warning.Missile);
                    warningContacts[warning.Missile]=useReceiver;
                    if(useReceiver)continue;
                    Vector3 local=warning.Position.ToLocalPosition();
                    float bearing,distance;
                    if(WarningBearing(ac,local,out bearing,out distance)){
                        if(drone!=null)drone.Warning(bearing,distance);
                        else {
                            int trend=0;
                            if(Picture.Beams && ac.rb && warning.Velocity.magnitude>0){
                                var dr=local-ac.transform.position;
                                var dv=warning.Velocity-ac.rb.linearVelocity;
                                float rate=dr.x*dv.x+dr.y*dv.y+dr.z*dv.z;
                                if(!float.IsInfinity(rate))trend=rate<0?-1:rate>0?1:0;
                            }
                            Picture.Missile(bearing,distance,trend);
                        }
                    }
                }
                foreach(var t in receiver.ActiveThreats){
                    if(t==null || !t.EmitterUnit || t.EmitterUnit.disabled)continue;
                    if(t.IsActiveSeeker || t.EmitterUnit is Missile){
                        var missile=t.EmitterUnit as Missile;
                        bool useReceiver;
                        if(missile && warningContacts.TryGetValue(missile,out useReceiver)){
                            if(!useReceiver)continue; // Kinematic symbol already placed.
                        }else Missiles++;
                        incoming=true;
                        if(drone!=null)drone.Ping(t,"M");
                        if(directions && !float.IsInfinity(t.SignalStrength01))
                            Picture.Missile(t.RelativeBearing,1-Mathf.Sqrt(Mathf.Clamp01(t.SignalStrength01)));
                        continue;
                    }
                    string label="UNK";
                    if(Contacts.Classify){
                        if(t.EmitterUnit is Aircraft)label="AIR";
                        else if(t.EmitterUnit is Ship)label="NAV";
                        else label=TargetIdentification.GetLabel(t.EmitterUnit,IdentTier.Mid);
                    }
                    if(label=="AIR")Air++;
                    else if(label=="SAM")Sam++;
                    else Other++;
                    switch(t.State){
                        case RwrThreatState.Search: Searches++;break;
                        case RwrThreatState.Track: Locks++;break;
                        case RwrThreatState.MissileGuidance: Guidance++;break;
                    }
                    if(Primary==null || t.SignalStrength01>Primary.SignalStrength01){Primary=t;Kind=label;}
                    if((collect||enhanced) && t.State!=RwrThreatState.None)Contacts.Add(t,label,enhanced);
                    if(drone!=null && t.State!=RwrThreatState.None)drone.Ping(t,label);
                    if(t.State==RwrThreatState.MissileGuidance &&
                       now-t.LastGuidanceTime<RwrStateLogic.GuidanceHoldSeconds)incoming=true;
                }
            }
            if(enhanced && HasReceiver){
                string code=Picture.Resolve(ac,Contacts);
                if(Picture.PrimaryIndex>=0){
                    var primary=Contacts.Items[Picture.PrimaryIndex];
                    Primary=primary.Threat;
                    Kind=code??primary.Label;
                }
            }else{
                Picture.Forget();
                if(directions && HasReceiver && Missiles>0)Picture.ResolveMissiles();
            }
            if(incoming && !MissileAlert)flashStart=Time.unscaledTime;
            MissileAlert=incoming;
            Flash=incoming && Mathf.Repeat(Time.unscaledTime-flashStart,.5f)<.25f;
        }

        public void Sample(Aircraft ac,bool collect)
        {
            if(Motion!=null)Motion.Ready=false;
            if(Cargo!=null)Cargo.Ready=false;
            SampleWarning(ac,collect);
            Load = Vector3.Dot(ac.accel + Vector3.up, ac.transform.up);
            Peak = Mathf.Max(Peak, Load);
            Fuel = Mathf.Clamp01(ac.GetFuelLevel());
            float now = Time.time;
            float quantity = ac.GetFuelQuantity();
            if (sampleTime < 0 || quantity > previousFuel || now<sampleTime)
            {
                sampleTime = now;
                previousFuel = quantity;
                burn = 0;
                nextNav=0;
                Endurance = "--:--";
            }
            if (now - sampleTime >= 5)
            {
                float rate = (previousFuel - quantity)/(now - sampleTime);
                burn = burn > 0 ? Mathf.Lerp(burn, rate, .35f) : rate;
                Endurance = burn > .0001f && rate > 0 ? Duration(quantity/burn) : "--:--";
                if(Plan!=null)nextNav=0;
                previousFuel = quantity;
                sampleTime = now;
            }
            if (now < nextNav && navMetric==DisplayUnits.Metric) return;
            navMetric=DisplayUnits.Metric;
            nextNav = now + 1;
            BaseDistance = "--";
            Ete = "--:--";
            float baseMetres=-1;
            Vector3 velocity=ac.rb?ac.rb.linearVelocity:Vector3.zero;
            velocity.y=0;
            Airbase ab;
            if (ac.NetworkHQ != null && ac.NetworkHQ.TryGetNearestAirbase(ac.transform.position, out ab)
                && ab && ab.center)
            {
                Vector3 delta = ab.center.position - ac.transform.position;
                delta.y = 0;
                baseMetres=delta.magnitude;
                BaseDistance = DisplayUnits.Distance(baseMetres/1000);
                float closing = Vector3.Dot(velocity, delta.normalized);
                if (closing > 5) Ete = Duration(baseMetres / closing);
            }
            if(Plan!=null)Plan.Update(Fuel,quantity,Endurance=="--:--"?0:burn,baseMetres,velocity.magnitude,navMetric);
        }
        public RotorMotion Motion;
        public RotorCargo Cargo;
        public readonly MapPosition Position=new MapPosition();
    }

    sealed partial class Instruments : IDisposable
    {
        public readonly PortalPage Page;
        readonly Panel ui;
        readonly List<GameObject> hiddenTicks = new List<GameObject>();
        readonly List<PortalContact> contacts;
        readonly float w, h, cx, cy, radius, outer, column, xL, xR;
        static readonly string[] Names = { "FLARE", "ECM", "CHAFF", "DECOY" };
        static readonly float[] Rows = { .09f,.29f,.497f,.703f };
        static readonly float[] ReceiverRows = { .29f,.497f,.703f };
        static readonly float[] CompactRows = { .245f,.399f,.553f,.707f };
        readonly Transform targetCard;
        readonly bool compact;
        readonly FleetLayout fit;
        readonly List<Action> restore = new List<Action>();
        void Fit(string name,float x,float y,float scale,float widthScale=0)
        {
            var rt=Page.Root.Find(name) as RectTransform;
            if(!rt)return;
            Vector2 original=rt.anchoredPosition;
            Vector3 size=rt.localScale;
            restore.Add(delegate { if(rt){rt.anchoredPosition=original;rt.localScale=size;} });
            rt.anchoredPosition=new Vector2(x-w/2,h/2-y)*units+mapOffset;
            rt.localScale=new Vector3(size.x*(widthScale>0?widthScale:scale),size.y*scale,1);
        }
        static readonly FieldInfo ContactField = typeof(PortalPagePlan).GetField("Contacts", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly Color AlertRed=new Color32(255,65,58,255);

        // Clip the coverage wedge only. Its true radius can be four times the
        // displayed range. Leave the scale, contacts and EW effects untouched.
        void ClipCoverage(float nativeRadius,RectTransform coverage)
        {
            if(!coverage)return;
            var parent=coverage.parent;
            int index=coverage.GetSiblingIndex();
            var mask=G.At("CNOX_RadarClip",parent,new Vector2(.5f,.5f),Vector2.zero,
                          Vector2.one*(2*nativeRadius));
            G.AddImage(mask,Color.white,PortalShape.DiscFilled);
            mask.gameObject.AddComponent<UnityEngine.UI.Mask>().showMaskGraphic=false;
            mask.SetSiblingIndex(index);
            coverage.SetParent(mask,false);
            restore.Add(delegate{
                if(coverage && parent && coverage.parent==mask){
                    coverage.SetParent(parent,false);coverage.SetSiblingIndex(index);
                }
                if(mask){mask.gameObject.SetActive(false);UnityEngine.Object.Destroy(mask.gameObject);}
            });
        }
        public bool Valid { get { return ui && Page.Root; } }

        public Instruments(TacScreenPortalMFD host, PortalPage page,int index=-1,bool wideMap=false,bool highResolution=false)
        {
            Page = page;
            model=index;
            rotor=index>=Fleet.Ibis;
            units=rotor?page.Width/340:1;
            w = page.Width/units;
            h = page.Height/units;
            cx = w/2 + G.ScopeCenter.x;
            float native = Mathf.Min(page.Width,page.Height)/2 - G.ScopeInset;
            fit=new FleetLayout(model,page is PortalPageRwr,w,h,cx,native,G.ScopeCenter.y,units);
            compact=fit.Compact;
            cy=fit.Center;radius=fit.Radius;outer=fit.Outer;
            if(rotor){
                bool r=page is PortalPageRwr;
                bool vl=index==Fleet.Tarantula;
                bool uh=index==Fleet.Ibis;
                dividers=r?(vl?new[]{-.465f,0,.465f}:new[]{-.63f,.63f}):new[]{-.33f,.33f};
                for(int i=0;i<dividers.Length;i++)dividers[i]=(cy+outer*dividers[i])/h;
                if(uh)shafts=host.Aircraft.GetComponentsInChildren<RotorShaft>(true);
                if(vl)wing=host.Aircraft.GetComponent<IWingAngleGauge>();
            }
            column = Mathf.Min(64, cx - outer - 12);
            xL = 9;
            xR = w-column-xL;
            if (page is PortalPageTsd && ContactField != null)
                contacts = ContactField.GetValue(page) as List<PortalContact>;
            MapRequested=wideMap && page is PortalPageTsd;
            DetailRequested=highResolution;
            if(MapRequested && CanFitMap()){
                wideTerrain=true;
                if(!rotor){
                    mapLayout=new MapLayout(w,h);
                    cy=mapLayout.Center;
                    radius=mapLayout.Radius;
                }
            }
            if(model==10 && wideTerrain && w>=490 && h>=290){
                w=page.Width*.6f;
                mapOffset=new Vector2((w-page.Width)*.5f,0);
                cx=w/2+G.ScopeCenter.x;
                mapLayout=new MapLayout(w,h);
                radius=mapLayout.Radius;
            }
            if(SplitScope){cy=138;radius=87;}
            var size = new Vector2(w*units,page.Height);
            ui = Panel.Create(page.Root, host.Font, page.Id.ToString(), mapOffset, size, w, h);
            Fit("Scope",cx,cy,radius*units/native);
            Fit("ScopeClip",cx,cy,radius*units/native);
            Fit("View",cx,cy,radius*units/native);
            Fit("RangeChip",w-29,rotor?cy-outer*.66f:compact?39:41,units);
            Fit("CompassRing",rotor?w-69:w-29,rotor?cy-outer*.66f:compact?64:66,rotor?.83f*units:1);
            Fit("Compass",rotor?w-69:w-29,rotor?cy-outer*.66f:compact?64:66,rotor?.83f*units:1);
            if(rotor)Fit("TgtInfo",w-54,index==Fleet.Tarantula?h-17:298,index==Fleet.Tarantula?.62f*units:units);
            else if(compact)Fit("TgtInfo",w-55,h*.905f,1);
            else Fit("TgtInfo",w-51,h-25,.94f);
            if(page is PortalPageTsd){
                targetCard=page.Root.Find("TgtInfo");
                if(rotor || !wideTerrain)BindRangeLabels();
                var coverage=page.Root.Find("View/Effects/Coverage") as RectTransform;
                try{
                    if(wideTerrain){
                        FitMap(native);
                        BindTracks(host.Font,native);
                        if(mapOffset.x!=0)AttachSplit(host);
                    }
                    ClipCoverage(native,coverage);
                }catch{Dispose();throw;}
                // Mirror the native title badge: 46 by 15, inset 5, center y=12.
                Fit("Btn_-",w-40.5f,12/units,15f/16f,21f/20f);
                Fit("Btn_+",w-15.5f,12/units,15f/16f,21f/20f);
            }
            if (page is PortalPageRwr)
            {
                var scope = page.Root.Find("Scope") as RectTransform;
                if (scope)
                {
                    nativeScope=scope;
                    fittedScope=scope.localScale;
                    var chip=page.Root.Find("StatusChip");
                    if(chip){
                        statusChip=chip;
                        chipScale=chip.localScale;
                        restore.Add(delegate{if(chip)chip.localScale=chipScale;});
                    }
                    foreach (Transform child in scope)
                    {
                        if(rotor && child.name=="Threat"){
                            Transform symbol=child;
                            Vector3 original=symbol.localScale;
                            restore.Add(delegate{if(symbol)symbol.localScale=original;});
                            symbol.localScale=original*1.16f;
                        }
                        RectTransform tick = child as RectTransform;
                        if (!tick || tick.name != "Tick" || !tick.gameObject.activeSelf ||
                            Mathf.Abs(tick.anchoredPosition.y)>1 || Mathf.Abs(tick.anchoredPosition.x)<native-12) continue;
                        hiddenTicks.Add(tick.gameObject);
                        tick.gameObject.SetActive(false);
                    }
                }
            }
        }

        public void Dispose()
        {
            ReleaseRunways();
            ReleaseSplit();
            foreach(var undo in restore)undo();
            foreach (var tick in hiddenTicks) if (tick) tick.SetActive(true);
            if (grid) { grid.gameObject.SetActive(false); UnityEngine.Object.Destroy(grid.gameObject); }
            if (ui) { ui.gameObject.SetActive(false); UnityEngine.Object.Destroy(ui.gameObject); }
        }

        float RailX(int side, float y)
        {
            return cx + side*Mathf.Sqrt(Mathf.Max(0,outer*outer-(y-cy)*(y-cy)));
        }

        // Follow the outer separator, leaving the scope and its symbols clear.
        void SelectedSide(float top,float bottom,float right)
        {
            int steps=Mathf.CeilToInt(bottom-top);
            float y=top,left=RailX(1,top);
            for(int i=1;i<=steps;i++){
                float next=Mathf.Lerp(top,bottom,(float)i/steps);
                float edge=RailX(1,next);
                ui.Band(left,right,y,edge,right,next,Panel.Green);
                y=next;left=edge;
            }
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
            float sweep=rotor?(Page is PortalPageRwr && model!=Fleet.Tarantula?79:74):compact?75:76;
            float mid=side<0?180:0;
            ui.Arc(cx,cy,outer,mid-sweep,mid+sweep,Panel.Curve,1);
        }

        const float TopRow=.16f, MiddleRow=.34f, BottomRow=.744f;
        float InnerEdge(float y)
        {
            // End on a concentric circle for equal clearance along the curve.
            float r=outer+5f, dy=y-cy;
            return Mathf.Sqrt(Mathf.Max(0,r*r-dy*dy));
        }
        void Underline(bool right,float y)
        {
            float reach=InnerEdge(y);
            if(right)ui.Line(cx+reach,y,w-xL,y,Panel.Edge,.9f);
            else ui.Line(xL,y,cx-reach,y,Panel.Edge,.9f);
        }
        void Block(float x, float row, string label, string value, Color color)
        {
            float y = h*row;
            bool right = x>cx;
            var align = right ? TMPro.TextAlignmentOptions.Right : TMPro.TextAlignmentOptions.Left;
            ui.Text(x,y,column,9.5f,label,Panel.Dim,align);
            Underline(right,y+6);
            ui.Text(x,y+16,column,13,value,color,align);
        }

        void Gauge(float x, float y, float amount, Color color, float width=0)
        {
            // Ten segments and nine gaps span the available width.
            float step=width>0?width/9.68f:(column-4)/10;
            for (int i=0;i<10;i++)
                ui.Fill(x+i*step,y,step*.68f,5,i<Mathf.RoundToInt(amount*10)?color:Panel.Edge);
        }

        void Side(bool right,int row,string title,string value,Color ink)
        {
            float y=h*(CompactRows[row]+CompactRows[row+1])*.5f-8;
            var align=right?TMPro.TextAlignmentOptions.Right:TMPro.TextAlignmentOptions.Left;
            float x=right?xR:xL;
            ui.Text(x,y,column,Mathf.Min(10,column*1.35f/title.Length),title,Panel.Dim,align);
            Underline(right,y+6);
            ui.Text(x,y+17,column,Mathf.Min(13,column*1.36f/Mathf.Max(1,value.Length)),value,ink,align);
        }

        static float IndicatedSpeed(Aircraft ac)
        {
            Vector3 air=ac.rb?ac.rb.linearVelocity-ac.GetWindVelocity():Vector3.zero;
            return DisplayUnits.Air(air.magnitude*Mathf.Sqrt(Mathf.Max(0,ac.GetAirDensity()/Mathf.Max(.001f,LevelInfo.GetAirDensity(0)))));
        }

        void FlightRow(string heading,string speed,float alt)
        {
            ui.Center(w*.14f,42,82,12,"HDG "+heading,Panel.Green);
            ui.Center(w*.4f,42,82,12,speed+DisplayUnits.Speed,Panel.Green);
            ui.Center(w*.67f,42,86,12,F(DisplayUnits.Alt(alt),"0")+DisplayUnits.Height,Panel.Green);
        }

        public void Refresh(Aircraft ac, FlightSample flight, bool frames)
        {
            bool rwr = Page is PortalPageRwr;
            if(terrainDetail!=null)terrainDetail.Refresh(Page.RangeState);
            ui.Begin();
            if(wideTerrain && !rotor){
                if(splitPage!=null){
                    splitPage.Tick(Time.time);splitPage.FrameTick();
                    splitView.Refresh(ac,flight,frames);
                }
                int key=MapGeometryKey(frames,flight.MissileAlert,flight.Flash);
                bool reuse=mapGeometry==key;
                mapGeometry=-1;
                if(reuse)ui.KeepGeometry();
                DrawMap(ac,flight,frames && !reuse);
                DrawRunways(ac,flight.Position);
                if(!reuse && (flight.MissileAlert || frames))Banner(flight.MissileAlert,flight.Flash,frames);
                else if(flight.MissileAlert)WarningText(MapLayout.HeaderBottom,BannerHalf,flight.Flash);
                ui.End();
                mapGeometry=key;
                return;
            }
            if(!rwr)RefreshRangeLabels();
            if(SplitScope){
                Receiver(ac,flight);
                Banner(flight.MissileAlert,flight.Flash,frames);
                ui.End();return;
            }
            if(rotor){
                RotorLayout(ac,flight,frames,rwr);
                if(wideTerrain)DrawRunways(ac,flight.Position);
            }
            else if (frames)
            {
                if(compact)
                {
                    for(int row=rwr?1:0;row<2;row++)
                    {
                        float y=row==0?27f:h*.81f;
                        ui.Fill(4,y-2,w-8,4,Panel.Edge);
                        ui.Line(4,y-2,w-4,y-2,Panel.Curve);
                        for(int i=0;i<3;i++)ui.Line(8+i*6,y+2,11+i*6,y-2,Panel.Green,1.4f);
                    }
                    Rail(-1,CompactRows);Rail(1,CompactRows);
                }
                else {
                    var rows=rwr?ReceiverRows:Rows;
                    Rail(-1,rows);Rail(1,rows);
                }
            }
            if (rwr) Receiver(ac,flight); else if(!rotor)Tactical(ac,flight);
            if(flight.MissileAlert || (rwr && frames && flight.Enhanced))
                Banner(flight.MissileAlert,flight.Flash,(rwr || rotor) && frames);
            else if((rwr || rotor) && frames)
                ui.Line(1,fit.HeaderBottom,w-1,fit.HeaderBottom,Panel.Curve,.8f);
            ui.End();
        }

        bool WideHeader(FlightSample flight){
            return flight.Enhanced && !compact && !rotor && w>=350;
        }

        // Both pages reserve the same warning footprint on a given display.
        float BannerHalf {
            get {return SplitScope || mapOffset.x!=0?35:!compact && !rotor && w>=350 ? new ScopeHeader(w).Half : Mathf.Clamp(w*.22f-32,26,51);}
        }
        void Banner(bool alert,bool flash,bool divider)
        {
            // The single divider also closes the bracket, avoiding a double stroke.
            float top=fit.HeaderTop;
            float bottom=rotor || wideTerrain || Page is PortalPageRwr?fit.HeaderBottom:17;
            float inset=(bottom-top)*.15f;
            float half=BannerHalf;
            float slope=half*.21f,cap=half-slope;
            if(alert)ui.Band(cx-cap,cx+cap,top,cx-half,cx+half,bottom,
                             flash?new Color32(204,10,16,255):new Color32(64,4,9,255));
            ui.Line(cx-cap,top,cx+cap,top,Panel.Curve,1.3f);
            if(divider)ui.Line(1,bottom,w-1,bottom,Panel.Curve,.8f);
            else ui.Line(cx-half,bottom,cx+half,bottom,Panel.Curve,1.3f);
            Color stripe=alert?(flash?(Color)new Color32(255,100,100,255):AlertRed):Panel.Green;
            for(int side=-1;side<=1;side+=2){
                ui.Line(cx+side*cap,top,cx+side*half,bottom,Panel.Curve,1.3f);
                for(int i=0;i<2;i++){
                    float x=cx+side*(half*(.92f-i*.09f)-slope*.15f);
                    ui.Line(x,bottom-inset,x-side*slope*.7f,top+inset,stripe,1.45f);
                }
            }
            if(alert)WarningText(bottom,half,flash);
        }
        void WarningText(float bottom,float half,bool flash){
            ui.Center(cx,(bottom+fit.HeaderTop)*.5f,half*1.22f,Mathf.Min(15/units,half*.31f),"MISSILE",flash?Color.white:AlertRed);
        }

        internal static string F(float n, string fmt) { return n.ToString(fmt,CultureInfo.InvariantCulture); }
        static string Bearing(float n) { return FlightSample.Bearing(n); }

        void HeaderPair(string left,string right,Color leftInk,Color rightInk){
            float offset=!compact && !rotor && w>=350?new ScopeHeader(w).SideOffset:w*.22f;
            ui.Center(cx-offset,fit.HeaderY,60,10,left,leftInk);
            ui.Center(cx+offset,fit.HeaderY,60,10,right,rightInk);
        }

        void Tactical(Aircraft ac, FlightSample f)
        {
            Vector3 forward=ac.transform.forward;
            float alt = f.Position.Altitude(ac);
            string speed=ac.rb?F(IndicatedSpeed(ac),"0"):"--";
            HeaderPair(f.LoadText,f.PeakText,Panel.Green,Panel.Dim);
            string hdg=Bearing(Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg);
            string mach="M "+F(ac.speed/LevelInfo.GetSpeedOfSound(alt),"0.00");
            Color fuel = f.Fuel < .15f ? G.Amber : Panel.Green;
            var radar=ac.radar;
            string sensor=radar?"RDR":"OPT",state=!radar?"--":radar.activated?"SCAN":"STBY";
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
                        targetAlt=F(DisplayUnits.Alt(alt+d.y),"0");
                        d.y=0;
                        if (c.HasVelocity && ac.rb)
                            vc=F(DisplayUnits.Air(Vector3.Dot(ac.rb.linearVelocity-c.Velocity,d.normalized)),"+0;-0;0");
                        break;
                    }
            }
            if(compact)
            {
                FlightRow(hdg,speed,alt);
                Side(false,0,"BASE"+DisplayUnits.Range,f.BaseDistance.Replace(DisplayUnits.Range,""),Panel.Green);
                Side(false,1,"ETE",f.Ete,Panel.Green);
                Side(false,2,"END",f.Endurance,fuel);
                Vector3 v=ac.rb?ac.rb.linearVelocity:Vector3.zero;
                Side(true,0,"GS"+DisplayUnits.Speed,ac.rb?F(DisplayUnits.Air(new Vector2(v.x,v.z).magnitude),"0"):"--",Panel.Green);
                Side(true,1,"VS"+DisplayUnits.Rate,ac.rb?DisplayUnits.Vertical(v.y):"--",Panel.Green);
                Side(true,2,"THR",F(ac.GetInputs().throttle*100,"0")+"%",Panel.Green);
                // Reserve the card's footprint only while CNO displays a target.
                bool card=targetCard && targetCard.gameObject.activeSelf;
                float span=w-(card?114:12);
                ui.Center(6+span*.25f,h*.862f,span*.48f,11,"TGT "+targetAlt+DisplayUnits.Height,Panel.Green);
                ui.Center(6+span*.75f,h*.862f,span*.48f,11,"VC "+vc+DisplayUnits.Speed,Panel.Green);
                ui.Line(6,h*.90f,6+span,h*.90f,Panel.Edge);
                float y=h*.935f;
                ui.Center(6+span/6,y,span/3,12,mach,Panel.Dim);
                ui.Center(6+span/2,y,span/3,12,"FUEL "+F(100*f.Fuel,"0")+"%",fuel);
                ui.Center(6+span*5/6,y,span/3,11,sensor+" "+state,Panel.Green);
                Gauge(6,h-10,f.Fuel,fuel,span);
                return;
            }
            Block(xL,TopRow,"HDG",hdg,Panel.Green);
            Block(xL,MiddleRow,"IAS"+DisplayUnits.Speed,speed,Panel.Green);
            ui.Text(xL,h*MiddleRow+32,column,10,mach,Panel.Dim);
            Block(xL,.57f,"ALT"+DisplayUnits.Height,F(DisplayUnits.Alt(alt),"0"),Panel.Green);
            Block(xL,BottomRow,"FUEL",F(100*f.Fuel,"0")+"%",fuel);
            float barY=BottomRow*h+26;
            Gauge(xL,barY,f.Fuel,fuel,cx-InnerEdge(barY)-xL);
            ui.Text(xL,h*.902f,108,10,"BASE "+f.BaseDistance,Panel.Green);
            ui.Text(xL,h*.949f,95,10,"ETE  "+f.Ete,Panel.Dim);
            ui.Center(cx,h-7,75,9,"END "+f.Endurance,Panel.Dim);
            Block(xR,MiddleRow,sensor,state,Panel.Green);
            if (radar) ui.Text(xR,h*MiddleRow+31,column,10,F(RadarPhysics.ScanHalfAngleDeg(radar)*2,"0")+"°",Panel.Dim,TMPro.TextAlignmentOptions.Right);
            Block(xR,.57f,"VC"+DisplayUnits.Speed,vc,Panel.Green);
            Block(xR,BottomRow,"TGT"+DisplayUnits.Height,targetAlt,Panel.Green);
            // The native target card keeps its tier, bearing and range at the bottom right.
        }

        Transform nativeScope,statusChip;
        Vector3 fittedScope,chipScale;
        Panel grid;
        void SetGrid(bool visible){
            if(!grid){
                if(!visible)return;
                grid=Panel.Create(Page.Root,null,"RWR Grid",Vector2.zero,new Vector2(Page.Width,Page.Height),w,h);
                grid.transform.SetSiblingIndex(ui.transform.GetSiblingIndex());
                grid.Begin();
                OpenScope.DrawGrid(grid,cx,cy,radius);
                grid.End();
            }
            if(grid.gameObject.activeSelf!=visible)grid.gameObject.SetActive(visible);
        }
        void Receiver(Aircraft ac,FlightSample flight)
        {
            bool custom=nativeScope && (flight.Enhanced || !flight.HasReceiver);
            SetGrid(custom);
            if(nativeScope){
                // Fit() restores the original scale on disposal. Keep Tick and
                // its dynamically pooled child icons alive while covered.
                Vector3 scale=custom?Vector3.zero:fittedScope;
                if(nativeScope.localScale!=scale)nativeScope.localScale=scale;
                if(custom)flight.Picture.Draw(ui,cx,cy,radius,flight.Flash,flight.MissileAlert);
            }
            if(statusChip){
                Vector3 scale=flight.HasReceiver?chipScale:Vector3.zero;
                if(statusChip.localScale!=scale)statusChip.localScale=scale;
            }
            if(!flight.HasReceiver)ui.Center(cx,cy-radius*.24f,radius*.85f,Mathf.Min(16,radius*.12f),"RWR OFF",G.Amber);
            for (int s=-1;s<=1;s+=2)
                for (int j=-1;j<=1;j+=2)
                {
                    float a=j*.05236f;
                    ui.Line(cx+s*radius*Mathf.Cos(a),cy+radius*Mathf.Sin(a),
                            cx+s*(radius-12)*Mathf.Cos(a),cy+(radius-12)*Mathf.Sin(a),G.MidGreen,1.3f);
                }
            var main=flight.Primary;
            string kind=flight.Kind;
            int air=flight.Air,sam=flight.Sam,other=flight.Other,missile=flight.Missiles,tracks=flight.Tracks;
            bool guide=main!=null && main.State==RwrThreatState.MissileGuidance;
            bool locked=main!=null && main.State==RwrThreatState.Track;
            Color ink=guide?G.Missile:locked?G.Amber:Panel.Green;
            if(SplitScope){SplitReadings(ac,flight,ink);return;}
            if(WideHeader(flight)){
                var header=new ScopeHeader(w);
                float size=header.Size;
                if(flight.Searches>99 || flight.Locks>99)size=Mathf.Min(size,(header.Cell-3)/5.2f);
                ui.Center(header.Search,12,header.Cell-3,size,flight.SearchText,Panel.Green);
                ui.Center(header.Lock,12,header.Cell-3,size,flight.LockText,
                          flight.Locks>0?G.Amber:Panel.Green);
                ui.Center(header.Guide,12,header.Cell*2-6,size,flight.GuideText,
                          flight.Guidance>0?G.Missile:Panel.Green);
            }else{
                // The VL-49 has no lower contacts row. Keep the warning bracket
                // clear and use the source counter for the full missile total.
                bool showMissiles=model==Fleet.Tarantula && missile>0;
                HeaderPair(flight.TrackText,showMissiles?flight.MissileText:flight.SourceText,
                    tracks>0?G.Amber:Panel.Dim,showMissiles?G.Missile:Panel.Green);
            }
            if(rotor){
                RotorReceiver(ac,main,kind,ink,flight);
                return;
            }
            if(compact)
            {
                // Match the TSD column centers, leaving the decoy badge clear.
                float size=Mathf.Min(12,w*.035f);
                ui.Center(w*.14f,42,w*.25f,size,flight.SearchText,Panel.Green);
                ui.Center(w*.4f,42,w*.25f,size,flight.LockText,
                          flight.Locks>0?G.Amber:Panel.Green);
                ui.Center(w*.67f,42,w*.26f,size,flight.GuideText,
                          flight.Guidance>0?G.Missile:Panel.Green);
                Side(false,0,"PRIMARY",kind,ink);
                Side(false,1,"STATE",main==null?"--":guide?"GUIDE":locked?"LOCK":"SEARCH",ink);
                float strength=Mathf.Max(0,flight.Signal);
                Side(false,2,"SIGNAL",flight.SignalText,ink);
                Gauge(xL,h*.63f+15,strength,ink);
                Side(true,0,"REL BRG",main==null?"--":Bearing(main.RelativeBearing),ink);
                float cell=(w-12)/4;
                ui.Center(6+cell*.5f,h*.862f,cell,12,flight.AirText,Panel.Green);
                ui.Center(6+cell*1.5f,h*.862f,cell,12,flight.SamText,sam>0?G.Amber:Panel.Green);
                ui.Center(6+cell*2.5f,h*.862f,cell,12,flight.OtherText,Panel.Green);
                ui.Center(6+cell*3.5f,h*.862f,cell,12,flight.MissileText,missile>0?G.Missile:Panel.Green);
                ui.Line(5,h*.90f,w-5,h*.90f,Panel.Edge);
                Countermeasures(ac,flight);
                return;
            }
            float primaryRow=ReceiverRow(0,main==null?16:28);
            Block(xL,primaryRow,"PRIMARY",kind,ink);
            ui.Text(xL,h*primaryRow+28,column,10,main==null?"":guide?"GUIDE":locked?"LOCK":"SEARCH",ink);
            float power=Mathf.Max(0,flight.Signal);
            float signalRow=ReceiverRow(1,30);
            Block(xL,signalRow,"SIGNAL",flight.SignalText,ink);
            Gauge(xL,h*signalRow+29,power,ink);
            Block(xL,ReceiverRow(2,16),"REL BRG",main==null?"--":Bearing(main.RelativeBearing),ink);
            ui.Text(xL,h*BottomRow,column,9.5f,"CONTACTS",Panel.Dim);
            Underline(false,h*BottomRow+6);
            Contact(0,"AIR",flight.Reading(air),air>0?Panel.Green:Panel.Dim);
            Contact(1,"SAM",flight.Reading(sam),sam>0?G.Amber:Panel.Dim);
            Contact(2,"OTH",flight.Reading(other),other>0?Panel.Green:Panel.Dim);
            Contact(3,"MSL",flight.Reading(missile),missile>0?G.Missile:Panel.Dim);
            Countermeasures(ac,flight);
        }

        // Center the visible group between separators, allowing for the
        // optional primary state line and the signal strength gauge.
        float ReceiverRow(int index,float span){
            float top=index==0?MapLayout.HeaderBottom:h*ReceiverRows[index-1];
            return (top+h*ReceiverRows[index]-span)/(2*h);
        }

        void Contact(int row,string name,string reading,Color ink)
        {
            float y=h*BottomRow+16+row*h*.05f;
            ui.Text(xL,y,column,11,name,ink);
            ui.Text(xL+column*.65f,y,25,11,reading,ink);
        }

        internal static int ReadCM(Aircraft ac,int[] cm)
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
            return active;
        }

        void Countermeasures(Aircraft ac,FlightSample flight)
        {
            int[] cm=flight.Countermeasures(ac);
            int active=flight.SelectedCM;
            if(compact){
                ui.Center(w-30,42,50,10,cm[3]<0?"DEC --":cm[3]==0?"DEC OUT":"DEC RDY",cm[3]==0?G.Amber:Panel.Green);
                Side(true,1,"MODE",CountermeasureProgram.Runs(ac)?"PRG":"MAN",Panel.Green);
                Side(true,2,"CM SEL",active<0?"--":Names[active],Panel.Green);
            }else{
                Block(xR,ReceiverRow(0,16),"DECOY",cm[3]<0?"--":cm[3]==0?"OUT":"RDY",cm[3]==0?G.Amber:Panel.Green);
                Block(xR,ReceiverRow(1,16),"MODE",CountermeasureProgram.Runs(ac)?"PRG":"MAN",Panel.Green);
                Block(xR,ReceiverRow(2,16),"CM SEL",active<0?"--":Names[active],Panel.Green);
            }
            float width=compact?(w-12)/4:Mathf.Max(60,column+6);
            // Keep the last selection on the arc even on the narrow EW-25 glass.
            float start=h*.719f;
            float pitch=Mathf.Min(h*.066f,(cy+outer*Mathf.Sin(76*Mathf.Deg2Rad)-start)/4);
            for(int i=0;i<4;i++)
            {
                float x=compact?6+i*width:w-7-width;
                float y=compact?h*.948f:start+(i+.5f)*pitch;
                if(i==active){
                    if(compact)ui.Fill(x,y-8.5f,width,17,Panel.Green);
                    else{
                        float half=Mathf.Min(8.5f,pitch*.45f);
                        SelectedSide(y-half,y+half,w-7);
                    }
                }
                Color ink=i==active?Panel.Dark:cm[i]<0?Panel.Edge:cm[i]==0?G.Amber:Panel.Dim;
                float size=Mathf.Min(11,width/6.4f);
                if(!compact)size=Mathf.Min(size,pitch*.73f);
                ui.Text(x+2,y,width,size,Names[i],ink);
                ui.Text(x,y,width-2,size,flight.CMText(i),ink,TMPro.TextAlignmentOptions.Right);
            }
        }
    }
}
