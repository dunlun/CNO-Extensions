using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using CnoEvil.Components;
using CnoEvil.Config;
using UnityEngine;

[assembly: AssemblyVersion("0.2.10.0")]

namespace CnoExtensions
{
    [BepInPlugin("local.nuclearoption.cnoextensions", "CNO Extensions", "0.2.10")]
    [BepInDependency("com.cnoevil.nuclearoption.overhaul")]
    [DefaultExecutionOrder(26000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> enabledSetting, storesSetting, framesSetting, gaugesSetting, crewSetting, fontSetting;
        readonly CockpitType lettering=new CockpitType();
        ConfigEntry<KeyboardShortcut> toggle;
        Aircraft aircraft;
        TacScreenPortalMFD portal;
        Instruments tsd, rwr;
        Stores stores;
        Gauges gauges;
        Copilot crew;
        bool crewTried;
        int model;
        readonly FlightSample flight = new FlightSample();
        float nextUpdate, retryStores, nextError;
        bool paused, skipped;
        static readonly CnoEvilConfig.HMDPortalSlot[] Slots = {
            CnoEvilConfig.HMDPortalSlot.Left, CnoEvilConfig.HMDPortalSlot.Right,
            CnoEvilConfig.HMDPortalSlot.Center, CnoEvilConfig.HMDPortalSlot.Lower
        };

        void Awake()
        {
            enabledSetting = Config.Bind("Display", "Enabled", true, "Show cockpit overlays on supported vanilla PortalMFD profiles.");
            gaugesSetting = Config.Bind("Display", "Gauges", true, "Restyle engine, status, propeller and nozzle instruments.");
            crewSetting = Config.Bind("Display", "CopilotRWR", true, "Experimental separate right-seat RWR on AB-4, SFB-81 and C-75. Disable to mirror.");
            storesSetting = Config.Bind("Display", "Stores", true, "Replace the cockpit stores readout.");
            framesSetting = Config.Bind("Display", "Separators", true, "Draw side panel separators.");
            fontSetting = Config.Bind("Display", "CockpitFont", true, "Use Chakra Petch SemiBold on cockpit displays.");
            toggle = Config.Bind("Display", "Toggle", new KeyboardShortcut(KeyCode.F10, KeyCode.LeftControl),
                                "Toggle overlays for this session.");
            Logger.LogInfo("Fleet test build 0.2.10 ready (11 profiles). Left Ctrl+F10 toggles original displays.");
        }

        void OnDisable() { ResetViews(); lettering.Release(); Fleet.Release(); }

        void ResetViews()
        {
            lettering.Restore();
            if(crew!=null)crew.Dispose();
            crew=null;crewTried=false;
            if(gauges!=null)gauges.Dispose();
            gauges=null;
            if (tsd != null) tsd.Dispose();
            if (rwr != null) rwr.Dispose();
            if (stores != null) stores.Dispose();
            tsd = rwr = null;
            stores = null;
            aircraft = null;
            portal = null;
            retryStores = 0;
            skipped = false;
        }

        void LateUpdate()
        {
            try
            {
                if (toggle.Value.IsDown())
                {
                    paused = !paused;
                    Logger.LogInfo(paused ? "Original displays restored." : "Overlays enabled.");
                    nextUpdate = 0;
                }
                float now = Time.unscaledTime;
                if (now < nextUpdate) return;
                nextUpdate = now + .1f;
                Aircraft ac;
                if (paused || !enabledSetting.Value || !GameManager.GetLocalAircraft(out ac) ||
                    !ac || ac.disabled)
                {
                    if (!ReferenceEquals(portal,null)) ResetViews();
                    return;
                }
                var active = TacScreenPortalMFD.ForAircraft(ac);
                if (!active || active != portal || ac != aircraft)
                {
                    if (!ReferenceEquals(portal,null)) ResetViews();
                    if (!active) return;
                    portal = active;
                    aircraft = ac;
                    string key = active.gameObject.name.Replace("(Clone)", "").Trim();
                    model=Fleet.Identify(key);
                    skipped=model<0;
                    Logger.LogInfo("Portal " + key + (skipped ? " has no calibrated profile." : " / "+Fleet.Names[model]));
                    flight.Reset();
                }
                if (skipped || !portal.Font) return;
                PortalPage t = null, r = null;
                foreach (var slot in Slots)
                {
                    PortalPage page;
                    if (!portal.TryGetSlotPage(slot, out page) || page == null || !page.Root ||
                        !page.Root.gameObject.activeInHierarchy) continue;
                    if (page is PortalPageTsd) t = page;
                    if (page is PortalPageRwr) r = page;
                }
                flight.Sample(ac);
                UpdatePage(ref tsd, t);
                UpdatePage(ref rwr, r);
                if(gaugesSetting.Value && (model==0||model>=6)){
                    if(gauges==null)gauges=new Gauges(portal,model,Logger);
                    gauges.Refresh();
                }else if(gauges!=null){gauges.Dispose();gauges=null;}
                if(model>=8 && crewSetting.Value){
                    try{
                        if(!crewTried){
                            crewTried=true;
                            crew=new Copilot();
                            crew.Attach(portal,model);
                            Logger.LogInfo("Separate copilot RWR attached.");
                        }
                        if(crew!=null)crew.Refresh(ac,flight,framesSetting.Value);
                    }catch(Exception ex){
                        if(crew!=null)crew.Dispose();
                        crew=null;
                        Logger.LogWarning("Keeping mirrored screens: "+ex.Message);
                    }
                }else if(crewTried){
                    if(crew!=null)crew.Dispose();
                    crew=null;crewTried=false;
                }
                RefreshStores(now);
                if(fontSetting.Value)lettering.Apply(Fleet.CanvasOf(portal),crew==null?null:crew.DisplayRoot,
                    portal.Font,Info.Location,Logger);
                else lettering.Restore();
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

        void UpdatePage(ref Instruments view, PortalPage page)
        {
            try
            {
                if (view != null && (!view.Valid || view.Page != page))
                {
                    view.Dispose();
                    view = null;
                }
                if (page == null) return;
                if (view == null)
                {
                    view = new Instruments(portal, page);
                    Logger.LogInfo("Attached " + page.Id + " " + page.Width + "x" + page.Height);
                }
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
