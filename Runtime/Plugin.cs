using System;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using CnoEvil.Components;
using CnoEvil.Config;
using UnityEngine;

[assembly: AssemblyVersion("0.1.0.0")]

namespace CnoExtensions
{
    [BepInPlugin("local.nuclearoption.cnoextensions", "CNO Extensions", "0.1.0")]
    [BepInDependency("com.cnoevil.nuclearoption.overhaul")]
    [DefaultExecutionOrder(26000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        ConfigEntry<bool> enabledSetting, storesSetting, framesSetting;
        ConfigEntry<KeyboardShortcut> toggle;
        Aircraft aircraft;
        TacScreenPortalMFD portal;
        Instruments tsd, rwr;
        Stores stores;
        readonly FlightSample flight = new FlightSample();
        float nextUpdate, retryStores, nextError;
        bool paused, skipped;
        static readonly CnoEvilConfig.HMDPortalSlot[] Slots = {
            CnoEvilConfig.HMDPortalSlot.Left, CnoEvilConfig.HMDPortalSlot.Right,
            CnoEvilConfig.HMDPortalSlot.Center, CnoEvilConfig.HMDPortalSlot.Lower
        };

        void Awake()
        {
            enabledSetting = Config.Bind("Display", "Enabled", true, "Show FS-12 overlays when PortalMFD is active.");
            storesSetting = Config.Bind("Display", "Stores", true, "Replace the cockpit stores readout.");
            framesSetting = Config.Bind("Display", "Separators", true, "Draw side panel separators.");
            toggle = Config.Bind("Display", "Toggle", new KeyboardShortcut(KeyCode.F10, KeyCode.LeftControl),
                                "Toggle overlays for this session.");
            Logger.LogInfo("FS-12 overlays ready. Ctrl+F10 toggles original displays.");
        }

        void OnDisable() { ResetViews(); }

        void ResetViews()
        {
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
                    if (portal != null || tsd != null || rwr != null || stores != null) ResetViews();
                    return;
                }
                var active = TacScreenPortalMFD.ForAircraft(ac);
                if (!active || active != portal || ac != aircraft)
                {
                    if (portal != null || tsd != null || rwr != null || stores != null) ResetViews();
                    if (!active) return;
                    portal = active;
                    aircraft = ac;
                    string key = active.gameObject.name.Replace("(Clone)", "").Trim();
                    skipped = !string.Equals(key, "tacScreen_fighter1", StringComparison.OrdinalIgnoreCase);
                    Logger.LogInfo("Portal " + key + (skipped ? " has no calibrated profile." : " / FS-12"));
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
                        stores = Stores.Attach(portal, aircraft, Logger);
                        if (stores == null) { retryStores = now + 3f; return; }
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
            catch (Exception ex)
            {
                ResetViews();
                nextUpdate = Time.unscaledTime + 3f;
                Report("Portal", ex);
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
