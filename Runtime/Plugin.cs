using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using CnoEvil.Components;
using CnoEvil.Config;
using UnityEngine;

[assembly: AssemblyVersion("0.2.12.0")]

namespace CnoExtensions
{
    [BepInPlugin("local.nuclearoption.cnoextensions", "CNO Extensions", "0.2.12")]
    [BepInDependency("com.cnoevil.nuclearoption.overhaul")]
    [DefaultExecutionOrder(26000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> enabledSetting, storesSetting, framesSetting, gaugesSetting, crewSetting, fontSetting;
        readonly CockpitType lettering=new CockpitType();
        ConfigEntry<KeyboardShortcut> toggle;
        Aircraft aircraft;
        TacScreenPortalMFD portal;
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
        readonly Instruments[] views=new Instruments[Slots.Length];
        readonly PortalPage[] pages=new PortalPage[Slots.Length];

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
            Logger.LogInfo("Fleet test build 0.2.12 ready ("+Fleet.Names.Length+" profiles). Left Ctrl+F10 toggles original displays.");
        }

        void OnDisable() { ResetViews(); lettering.Release(); Fleet.Release(); }

        void ResetViews()
        {
            lettering.Restore();
            if(crew!=null)crew.Dispose();
            crew=null;crewTried=false;
            if(gauges!=null)gauges.Dispose();
            gauges=null;
            for(int i=0;i<views.Length;i++){
                if(views[i]!=null)views[i].Dispose();
                views[i]=null;
                pages[i]=null;
            }
            if (stores != null) stores.Dispose();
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
                // Release moved pages before reattaching so swapping slots does
                // not capture an already transformed scope as the original.
                for(int i=0;i<Slots.Length;i++)
                {
                    PortalPage page;
                    if(!portal.TryGetSlotPage(Slots[i],out page) ||
                       !(page is PortalPageTsd || page is PortalPageRwr) || !page.Root ||
                       !page.Root.gameObject.activeInHierarchy || Array.IndexOf(pages,page,0,i)>=0)
                        page=null;
                    pages[i]=page;
                    if(views[i]!=null && (views[i].Page!=page || !views[i].Valid)){
                        views[i].Dispose();
                        views[i]=null;
                    }
                }
                flight.Sample(ac);
                for(int i=0;i<pages.Length;i++)
                    if(pages[i]!=null)UpdatePage(ref views[i],pages[i]);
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
