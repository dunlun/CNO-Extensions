using System;
using System.Reflection;
using Clock = System.Diagnostics.Stopwatch;
using BepInEx;
using BepInEx.Configuration;
using CnoEvil.Components;
using CnoEvil.Config;
using UnityEngine;
using HarmonyLib;
using NuclearOption.PhysicalHUD;
using NuclearOption.UIStyleSystem;
using TMPro;

[assembly: AssemblyVersion("0.15.0.0")]

namespace CnoExtensions
{
    [BepInPlugin("local.nuclearoption.cnoextensions", "CNO Extensions", "0.15.0.0")]
    [BepInDependency("com.cnoevil.nuclearoption.overhaul","1.2.0")]
    [DefaultExecutionOrder(26000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> enabledSetting, storesSetting, framesSetting, gaugesSetting, crewSetting, crewLimit, fontSetting;
        readonly CockpitType lettering=new CockpitType();
        readonly HmdIcons icons=new HmdIcons();
        readonly HmdContacts contacts=new HmdContacts();
        readonly HmdWarning warning=new HmdWarning();
        readonly CameraRwr cameraRwr=new CameraRwr();
        readonly DroneRwr drone=new DroneRwr();
        ConfigEntry<bool> droneSetting;
        Aircraft droneOwner;
        ConfigEntry<bool> cameraRwrSetting;
        ConfigEntry<bool> enhancedSetting;
        ConfigEntry<bool> mapSetting,detailSetting,trackSetting,runwaySetting;
        readonly RunwaySurvey runways=new RunwaySurvey();
        ConfigEntry<float> brightnessSetting;
        ConfigEntry<int> selectedTextPercent,otherTextPercent;
        ConfigEntry<bool> perfSetting;
        FrameWindow perf;
        DisplayLoad displayLoad;
        string baseline;
        Aircraft baselineAircraft;
        TacScreenPortalMFD baselineHost;
        int layout;
        float perfRange;
        bool cameraRwrFailed;
        ConfigEntry<bool> contactsSetting,beamSetting,flightSetting,weaponNameSetting;
        readonly HmdWeaponName weaponName=new HmdWeaponName();
        bool weaponNameFailed;
        bool contactFailure;
        float nextFontScan;
        ConfigEntry<bool> iconSetting;
        ConfigEntry<bool> fuelSetting;
        ConfigEntry<KeyboardShortcut> toggle;
        Aircraft aircraft;
        TacScreenPortalMFD portal;
        Stores stores;
        RotorStores rotorStores;
        CenterPage center;
        ConfigEntry<KeyboardShortcut> storesKey;
        bool showWeapons;
        Gauges gauges;
        readonly SeatSession<Copilot> seat=new SeatSession<Copilot>();
        Copilot crew {get{return seat.Current;}}
        int model;
        readonly FlightSample flight = new FlightSample();
        float nextUpdate, retryStores, nextError;
        bool paused, skipped;
        static readonly CnoEvilConfig.HMDPortalSlot[] Slots = {
            CnoEvilConfig.HMDPortalSlot.Left, CnoEvilConfig.HMDPortalSlot.Right,
            CnoEvilConfig.HMDPortalSlot.Center, CnoEvilConfig.HMDPortalSlot.Lower
        };
        readonly Instruments[] views=new Instruments[Slots.Length];
        readonly PortalPage[] pages=new PortalPage[Slots.Length];

        void Awake()
        {
            enabledSetting = Config.Bind("Display", "Enabled", true, "Show cockpit overlays on supported vanilla PortalMFD profiles.");
            gaugesSetting = Config.Bind("Display", "Gauges", true, "Restyle engine, status, propeller and nozzle instruments.");
            fuelSetting=Config.Bind("Display","EngineFuel",true,"KR-67: fuel, recent burn, endurance and direct return margin with five minutes reserved.");
            crewSetting = Config.Bind("Display", "CopilotRWR", true, "Separate right-seat RWR on SFB-81 and TSD on C-75. Disable to mirror.");
            crewLimit = Config.Bind("Display", "LimitCopilotRendering", true, "Render the independent copilot display on display updates. Disable for continuous camera rendering.");
            storesSetting = Config.Bind("Display", "Stores", true, "Replace the cockpit stores readout.");
            framesSetting = Config.Bind("Display", "Separators", true, "Draw side panel separators.");
            fontSetting = Config.Bind("Display", "CockpitFont", true, "Use Chakra Petch SemiBold on cockpit displays.");
            iconSetting = Config.Bind("Display","HmdIcons",true,"Show a distinct physical HMD icon for the selected countermeasure.");
            contactsSetting=Config.Bind("Display","HmdContacts",false,"Optional head-tracked emitter markers. Missile cues and cockpit RWR are independent.");
            beamSetting=Config.Bind("Display","RWRBeams",true,"Green perpendicular references for missile bearings or a primary radar lock before launch.");
            flightSetting=Config.Bind("Display","HmdFlight",true,"Low flare warning, CNO-EVIL missile cues below the reticle and directional missile chevrons.");
            weaponNameSetting=Config.Bind("Display","HmdWeaponName",true,"Use the full weapon designation alongside the native HMD weapon sprite and ammo.");
            cameraRwrSetting=Config.Bind("Display","CameraRWR",true,"Temporarily cover the EOTS camera page with RWR during a missile warning.");
            enhancedSetting=Config.Bind("Display","EnhancedRWR",true,"Open scope cockpit contacts and missile bearing lines.");
            mapSetting=Config.Bind("Display","WideTSD",true,"09B heading-up tactical map. Rotorcraft retain hover instruments. Uses CNO-EVIL's TSD terrain setting.");
            runwaySetting=Config.Bind("Display","TSDRunways",true,"Fixed airfield runways on wide TSD terrain, with one friendly approach guide at 20 km or closer.");
            trackSetting=Config.Bind("Display","TSDContactData",true,"B3 live hostile aircraft readings and selected 30-second motion vector on fixed-wing 09B maps.");
            selectedTextPercent=Config.Bind("Display","TSDSelectedTextPercent",100,new ConfigDescription(
                "Speed and altitude text size for the selected hostile aircraft (%).",new AcceptableValueRange<int>(90,130)));
            otherTextPercent=Config.Bind("Display","TSDOtherTextPercent",100,new ConfigDescription(
                "Speed and altitude text size for other hostile aircraft (%).",new AcceptableValueRange<int>(90,130)));
            detailSetting=Config.Bind("Display","HighResolutionTSD",true,"Use the active map's original terrain image on the wide TSD. Disable to use CNO-EVIL's processed relief.");
            brightnessSetting=Config.Bind("Display","MapBrightness",1.5f,new ConfigDescription(
                "Terrain midtone multiplier on high-resolution TSDs. 1 = original, 1.5 = 50% lift.",
                new AcceptableValueRange<float>(1f,2f)));
            droneSetting=Config.Bind("Display","Q4DRWR",true,"Lower-right Clear Glass receiver for the vanilla Q-4D only.");
            toggle = Config.Bind("Display", "Toggle", new KeyboardShortcut(KeyCode.F10, KeyCode.LeftControl),
                                "Toggle overlays for this session.");
            storesKey=Config.Bind("Display","OuterStores",new KeyboardShortcut(KeyCode.Backslash,KeyCode.LeftControl),"VL-49: switch outer TSDs to weapons.");
            perfSetting=Config.Bind("Diagnostics","FrameSummary",true,"Log focused flight frame timing summaries locally every 15 seconds.");
            Logger.LogInfo("Development build 0.15.0.0 ready ("+Fleet.Names.Length+" cockpit profiles + Q-4D RWR). Left Ctrl+Home toggles the extension for comparison.");
        }

        static Plugin instance;
        Harmony colors;
        void OnEnable(){
            try{
                colors=new Harmony("local.nuclearoption.cnoextensions.hmd");
                var hook=new HarmonyMethod(typeof(Plugin),"MatchHmdColor"){
                    after=new[]{"com.cnoevil.nuclearoption.overhaul"},priority=Priority.Last
                };
                colors.Patch(AccessTools.Method(typeof(PhysicalCounterMeasureIndicator),"Refresh"),postfix:hook);
                instance=this;
            }catch(Exception e){Logger.LogWarning("Keeping original HMD colors: "+e.Message);}
        }

        Aircraft hmdAircraft;
        MeshRenderer hmdImage;
        TextMeshPro hmdName,hmdAmmo;
        string appliedIcon;

        static void MatchHmdColor(Aircraft ___aircraft,MeshRenderer ___counterImage,
                                  TextMeshPro ___counterName,TextMeshPro ___counterAmmo){
            var plugin=instance;
            if(!plugin || !___aircraft || !___counterName || !___counterAmmo)return;
            // The first HUD refresh may precede the portal by several frames.
            // Keep the live fields across portal resets, never a cached selection.
            plugin.hmdAircraft=___aircraft;
            plugin.hmdImage=___counterImage;
            plugin.hmdName=___counterName;
            plugin.hmdAmmo=___counterAmmo;
            plugin.SyncHmd(false);
        }

        void SyncHmd(bool verify){
            if(skipped || paused || !enabledSetting.Value || !aircraft || hmdAircraft!=aircraft ||
               PlayerSettings.hudWeapons!=0 || !hmdName || !hmdAmmo)return;
            string label=hmdName.text;
            if(iconSetting.Value && !icons.Failed && (verify || label!=appliedIcon)){
                try{icons.Apply(hmdImage,hmdName,hmdAmmo);appliedIcon=label;}
                catch(Exception e){
                    icons.Failed=true;
                    icons.Reset();
                    Logger.LogWarning("Keeping original HMD icons: "+e.Message);
                }
            }
            // Only replace CNO's ready green. Empty and transmitting stations
            // keep their grey and yellow indications, including the XMIT timer.
            if(hmdName.color!=Color.green)return;
            if(label!="CHAFF" && label!="DECOY")return;
            var manager=ThemeManager.Active;
            if(manager==null)return;
            var theme=manager.ColorTheme;
            if(theme==null)return;
            Color ink=theme.AllClear;
            hmdName.color=ink;
            hmdAmmo.color=ink;
            if(hmdImage)HUDMeshRendererHelper.SetColor(hmdImage,PhysicalHUDApp.BaseColorId,ink);
        }

        void OnDisable() {
            instance=null;
            baselineAircraft=null;baselineHost=null;baseline=null;perf=null;
            hmdAircraft=null;hmdImage=null;hmdName=hmdAmmo=null;
            if(colors!=null)colors.UnpatchSelf();
            colors=null;
            ResetViews(); icons.Release(); lettering.Release(); Fleet.Release();
        }

        void ResetViews()
        {
            drone.Release();droneOwner=null;
            cameraRwr.Dispose();cameraRwrFailed=false;
            contacts.Release();contactFailure=false;nextFontScan=0;
            warning.Reset();
            weaponName.Reset();weaponNameFailed=false;
            flight.Reset();
            flight.Motion=null;
            flight.Cargo=null;
            appliedIcon=null;
            icons.Reset();
            lettering.Restore();
            if(rotorStores!=null)rotorStores.Dispose();
            rotorStores=null;showWeapons=false;
            seat.Reset();
            if(gauges!=null)gauges.Dispose();
            gauges=null;
            for(int i=0;i<views.Length;i++){
                if(views[i]!=null)views[i].Dispose();
                views[i]=null;
                pages[i]=null;
            }
            TerrainFilter.Release();
            runways.Reset();
            if (stores != null) stores.Dispose();
            stores = null;
            if(center!=null)center.Dispose();
            center=null;
            aircraft = null;
            portal = null;
            retryStores = 0;
            skipped = false;
        }

        void Mark(string stage){
            if(perf!=null)perf.Timer.Mark(stage,Clock.GetTimestamp());
        }

        void LateUpdate()
        {
            long begin=perf!=null?Clock.GetTimestamp():0;
            if(perf!=null)perf.Timer.Begin(begin);
            float previous=nextUpdate;
            flight.Position.BeginFrame();
            UpdateDisplays();
            Mark("control");
            if(crew!=null){crew.Frame();Mark("crew_frame");}
            try{
                for(int i=0;i<views.Length;i++)
                    if(views[i]!=null)views[i].MoveTerrain(aircraft,flight.Position);
            }catch(Exception e){Report("Terrain motion",e);}
            Mark("terrain_motion");
            if(!contactFailure){
                try{warning.Frame(aircraft);contacts.Frame(aircraft);}
                catch(Exception e){ContactError(e);}
            }
            if(perf!=null && begin!=0){
                long end=Clock.GetTimestamp();
                perf.Timer.Mark("hmd_frame",end);
                string profile=layout<0?baseline:droneOwner?"Q-4D":aircraft && !skipped?Fleet.Names[model]:null;
                if(!Application.isFocused || Time.timeScale!=1)profile=null;
                var line=perf.Record(begin,end-begin,previous!=nextUpdate,profile,layout,perfRange,displayLoad);
                if(line!=null)Logger.LogInfo(line);
            }
        }

        void ContactError(Exception e){
            contactFailure=true;
            warning.Reset();
            contacts.Release();
            Logger.LogWarning("HMD contacts disabled for this flight: "+e.Message);
        }

        void CaptureLoad(){
            displayLoad.Receiver=flight.HasReceiver;
            displayLoad.Emitters=flight.Air+flight.Sam+flight.Other;
            displayLoad.Tracks=flight.Tracks;
            displayLoad.Missiles=flight.Missiles;
            displayLoad.Warning=flight.MissileAlert;
            displayLoad.Copilot=crew!=null && crew.DisplayRoot;
            displayLoad.Popup=cameraRwr.Visible;
            displayLoad.TerrainKiB=TerrainFilter.RetainedKiB;
        }

        void TrackBaseline(Aircraft ac,TacScreenPortalMFD host)
        {
            if(ac!=baselineAircraft){
                baselineAircraft=ac;
                baselineHost=null;
                baseline=null;
            }
            if(!host){
                // Only retain an identification from this same aircraft.
                layout=-2;
                baselineHost=null;
                return;
            }
            if(host!=baselineHost){
                baselineHost=host;
                int id=Fleet.Identify(host.gameObject.name.Replace("(Clone)","").Trim());
                baseline=id>=0?Fleet.Names[id]:null;
            }
            layout=-1;
        }

        void UpdateDisplays()
        {
            try
            {
                // F10 can toggle CNO-EVIL itself. Keep the configured binding,
                // and provide a comparison key independent of its F-keys.
                if (toggle.Value.IsDown() || (perf!=null && Input.GetKeyDown(KeyCode.Home) && Input.GetKey(KeyCode.LeftControl)))
                {
                    paused = !paused;
                    Logger.LogInfo(paused ? "Original displays restored." : "Overlays enabled.");
                    nextUpdate = 0;
                }
                if(portal && model==Fleet.Tarantula && storesSetting.Value && storesKey.Value.IsDown()){
                    showWeapons=!showWeapons;nextUpdate=0;
                }
                float now = Time.unscaledTime;
                if (now < nextUpdate) return;
                nextUpdate = now + .1f;
                if(perfSetting.Value){
                    if(perf==null)perf=new FrameWindow(Clock.Frequency);
                    layout=0;perfRange=0;
                    displayLoad=default(DisplayLoad);
                }else {perf=null;baselineHost=null;baselineAircraft=null;baseline=null;}
                TerrainFilter.Trim(now);
                TerrainFilter.Brightness=brightnessSetting.Value;
                if(!iconSetting.Value || PlayerSettings.hudWeapons!=0){icons.Reset();appliedIcon=null;}
                Aircraft ac;
                if ((paused && perf==null) || !enabledSetting.Value || !CnoEvilConfig.IsModActive || !GameManager.GetLocalAircraft(out ac) ||
                    !ac || ac.disabled)
                {
                    baselineHost=null;baselineAircraft=null;baseline=null;
                    if (!ReferenceEquals(portal,null) || !ReferenceEquals(droneOwner,null)) ResetViews();
                    return;
                }
                if(paused){
                    TrackBaseline(ac,TacScreenPortalMFD.ForAircraft(ac));
                    if(!ReferenceEquals(portal,null) || !ReferenceEquals(droneOwner,null))ResetViews();
                    return;
                }
                bool isDrone=droneSetting.Value && DroneRwr.Matches(ac);
                if(!ReferenceEquals(droneOwner,null) && (ac!=droneOwner || !isDrone))ResetViews();
                if(isDrone){
                    if(!ReferenceEquals(portal,null))ResetViews();
                    if(!droneOwner){droneOwner=ac;flight.Reset();}
                    if(!DroneRwr.Visible(ac)){drone.Hide();return;}
                    Mark("setup");
                    flight.SampleWarning(ac,false,drone);
                    Mark("receiver");
                    if(perf!=null)CaptureLoad();
                    drone.Draw(ac,flight,lettering,fontSetting.Value,Info.Location,Logger);
                    Mark("drone");
                    return;
                }
                var active = TacScreenPortalMFD.ForAircraft(ac);
                if(perf!=null && !active)TrackBaseline(ac,active);
                if (!active || active != portal || ac != aircraft)
                {
                    if (!ReferenceEquals(portal,null)) ResetViews();
                    if (!active) return;
                    portal = active;
                    aircraft = ac;
                    string key = active.gameObject.name.Replace("(Clone)", "").Trim();
                    model=Fleet.Identify(key);
                    skipped=model<0;
                    if(perf!=null){
                        baselineAircraft=ac;baselineHost=active;
                        baseline=skipped?null:Fleet.Names[model];
                    }
                    Logger.LogInfo("Portal " + key + (skipped ? " has no calibrated profile." : " / "+Fleet.Names[model]));
                    flight.Reset();
                }
                SyncHmd(true);
                if (skipped || !portal.Font){warning.Reset();contacts.Hide();return;}
                if(model==Fleet.Tarantula && center==null)center=new CenterPage(portal,Logger);
                bool separate=crewSetting.Value && (model==8 || model==9);
                if(!separate){
                    seat.Reset();
                    if(model==9 && center!=null){center.Dispose();center=null;}
                }
                else if(seat.CanAttach){
                    try{
                        seat.Begin().Attach(portal,model,mapSetting.Value,detailSetting.Value);
                        nextFontScan=0;
                    }catch(Exception e){SeatFailure(e);}
                }
                Mark("copilot_setup");
                PortalPage eots=null;
                // Release moved pages before reattaching so swapping slots does
                // not capture an already transformed scope as the original.
                for(int i=0;i<Slots.Length;i++)
                {
                    PortalPage page;
                    if(!portal.TryGetSlotPage(Slots[i],out page))page=null;
                    if(page is PortalPageEots)eots=page;
                    if(!(page is PortalPageTsd || page is PortalPageRwr) || !page.Root ||
                       !page.Root.gameObject.activeInHierarchy || Array.IndexOf(pages,page,0,i)>=0)
                        page=null;
                    pages[i]=page;
                    if(perf!=null){
                        if(page is PortalPageTsd){
                            float km=page.RangeState;
                            perfRange=(layout&15)!=0 && perfRange!=km?-1:km;
                            layout|=1<<i;
                        }
                        else if(page is PortalPageRwr)layout|=16<<i;
                    }
                    if(views[i]!=null && (views[i].Page!=page || !views[i].Valid ||
                       (page is PortalPageTsd && (views[i].MapRequested!=mapSetting.Value ||
                        views[i].DetailRequested!=detailSetting.Value)))){
                        views[i].Dispose();
                        views[i]=null;
                    }
                }
                bool showHmd=false;
                if(!contactFailure && (contactsSetting.Value || flightSetting.Value)){
                    try{showHmd=HmdContacts.Visible(ac);}
                    catch(Exception e){ContactError(e);}
                }
                bool needsScope=(eots!=null && cameraRwrSetting.Value && !cameraRwrFailed) ||
                    (model==8 && crew!=null) || (model==10 && pages[0] is PortalPageTsd);
                for(int i=0;!needsScope && i<pages.Length;i++)needsScope=pages[i] is PortalPageRwr;
                flight.Enhanced=enhancedSetting.Value && needsScope;
                flight.Picture.Beams=beamSetting.Value && flight.Enhanced;
                bool collectEmitters=showHmd && contactsSetting.Value;
                flight.HmdMissiles=showHmd && flightSetting.Value;
                if(flight.HmdMissiles)warning.Bind(ac);
                else warning.Reset();
                Mark("setup");
                if(model==6 && gaugesSetting.Value && fuelSetting.Value){
                    if(flight.Plan==null)flight.Plan=new FuelPlan();
                }else flight.Plan=null;
                flight.Sample(ac,collectEmitters);
                Mark("flight_sample");
                if(!cameraRwrFailed){
                    try{
                        if(cameraRwr.Refresh(portal,cameraRwrSetting.Value?eots:null,model,flight,framesSetting.Value))
                            nextFontScan=0;
                    }catch(Exception e){
                        cameraRwrFailed=true;
                        cameraRwr.Dispose();
                        Logger.LogWarning("Camera RWR disabled for this flight: "+e.Message);
                    }
                }
                if(!showHmd)contacts.Hide();
                Mark("camera_popup");
                for(int i=0;i<pages.Length;i++)
                    if(pages[i]!=null){
                        UpdatePage(ref views[i],pages[i]);
                        Mark(pages[i] is PortalPageTsd?"tsd":"rwr");
                    }
                if(gaugesSetting.Value && (model==0||model>=6)){
                    if(gauges==null)gauges=new Gauges(portal,model,Logger);
                    gauges.Refresh(flight.Plan);
                }else if(gauges!=null){gauges.Dispose();gauges=null;}
                Mark("gauges");
                if(crew!=null){
                    try{
                        ConfigureTracks(crew.Overlay);
                        if(crew.Refresh(ac,flight,framesSetting.Value,crewLimit.Value)){
                            Logger.LogInfo(Fleet.Names[model]+" independent right "+crew.Overlay.Page.Id+" ready.");
                            if(model==9 && center==null)center=new CenterPage(portal,Logger,true);
                        }
                    }catch(Exception ex){SeatFailure(ex);}
                }
                if(perf!=null)CaptureLoad();
                Mark("copilot_load");
                RefreshStores(now);
                Mark("stores");
                if(fontSetting.Value){
                    if(now>=nextFontScan){
                        lettering.Apply(Fleet.CanvasOf(portal),crew==null?null:crew.DisplayRoot,
                            portal.Font,Info.Location,Logger);
                        nextFontScan=now+.5f;
                    }
                }else if(lettering.Applied){lettering.Restore();nextFontScan=0;}
                Mark("font");
                if(!weaponNameFailed){
                    try{
                        if(weaponNameSetting.Value && PlayerSettings.hudWeapons==0 && HmdContacts.Visible(ac))weaponName.Refresh(ac);
                        else weaponName.Reset();
                    }catch(Exception e){
                        weaponName.Reset();weaponNameFailed=true;
                        Logger.LogWarning("Keeping native weapon names: "+e.Message);
                    }
                }
                Mark("weapon_name");
                if(showHmd){
                    bool hadContacts=contacts.HasContacts;
                    try{
                        var font=fontSetting.Value && lettering.Face?lettering.Face:portal.Font;
                        var source=collectEmitters?flight.Contacts:null;
                        if(flight.HmdMissiles){
                            int[] cm=flight.Countermeasures(ac);
                            contacts.Sample(ac,source,font,flight,
                                PlayerSettings.hudWeapons==0 && flight.SelectedCM==0?cm[0]:-1,hadContacts?null:perf);
                        }else contacts.Sample(ac,source,font,null,-1,hadContacts?null:perf);
                    }
                    catch(Exception e){ContactError(e);}
                    if(perf!=null && contacts.HasContacts)perf.Timer.Contacts(Clock.GetTimestamp(),!hadContacts);
                    else Mark("hmd_sample");
                }
            }
            catch (Exception ex)
            {
                ResetViews();
                nextUpdate = Time.unscaledTime + 3f;
                Report("Portal", ex);
            }
        }

        void RefreshStores(float now)
        {
            if(model>=Fleet.Ibis){
                bool vl=model==Fleet.Tarantula;
                if(!storesSetting.Value || (vl && (!showWeapons || !(pages[0] is PortalPageTsd)))){
                    showWeapons=false;
                    if(rotorStores!=null)rotorStores.Dispose();
                    rotorStores=null;
                    return;
                }
                var outer=vl?pages[0]:null;
                if(rotorStores!=null && !rotorStores.Matches(aircraft,outer)){
                    rotorStores.Dispose();
                    rotorStores=null;
                    // Unity removes the old CanvasGroups at end of frame.
                    return;
                }
                if(now<retryStores || !aircraft.weaponManager)return;
                try{
                    if(rotorStores==null){
                        rotorStores=new RotorStores(portal,model,outer);
                        Logger.LogInfo(Fleet.Names[model]+" stores attached.");
                    }
                    rotorStores.Refresh(flight);
                }catch(Exception ex){
                    if(rotorStores!=null)rotorStores.Dispose();
                    rotorStores=null;showWeapons=false;retryStores=now+5;
                    Report("Rotor stores",ex);
                }
                return;
            }
            if (!storesSetting.Value)
            {
                if (stores != null) stores.Dispose();
                stores = null;
                return;
            }
            if (now < retryStores) return;
            try
            {
                if (stores == null || !stores.Valid)
                {
                    if (stores != null) stores.Dispose();
                    stores = Stores.Attach(portal, aircraft, Logger,model);
                    if (stores == null) { retryStores = now + 15f; return; }
                }
                stores.Refresh();
            }
            catch (Exception ex)
            {
                if (stores != null) stores.Dispose();
                stores = null;
                retryStores = now + 5f;
                Report("Stores", ex);
            }
        }

        void SeatFailure(Exception e){
            seat.Fail();
            if(model==9 && center!=null){center.Dispose();center=null;}
            Logger.LogWarning("Keeping mirrored screens: "+e);
        }

        void ConfigureTracks(Instruments view){
            view.Runways=view.MapRequested && runwaySetting.Value?runways:null;
            view.TrackData=view.Page is PortalPageTsd && trackSetting.Value;
            if(view.TrackData){
                view.SelectedTextSize=HybridLabels.TextSize(true,selectedTextPercent.Value);
                view.OtherTextSize=HybridLabels.TextSize(false,otherTextPercent.Value);
            }
        }

        void UpdatePage(ref Instruments view, PortalPage page)
        {
            try
            {
                if (view == null)
                {
                    view = new Instruments(portal, page,model,mapSetting.Value,detailSetting.Value);
                    nextFontScan=0;
                    Logger.LogInfo("Attached " + page.Id + " " + page.Width + "x" + page.Height + view.MapStatus);
                }
                ConfigureTracks(view);
                view.Refresh(aircraft, flight, framesSetting.Value);
            }
            catch (Exception ex)
            {
                if (view != null) view.Dispose();
                view = null;
                Report("Page " + (page == null ? "-" : page.Id.ToString()), ex);
            }
        }

        void Report(string area, Exception ex)
        {
            if (Time.unscaledTime < nextError) return;
            nextError = Time.unscaledTime + 10f;
            Logger.LogError(area + ": " + ex);
        }
    }
}
