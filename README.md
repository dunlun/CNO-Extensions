# CNO-Extensions

**CNO-Extensions is an add-on for [CNO-EVIL](https://github.com/croezus/CNO-EVIL) and requires it to run.** Thanks to [croezus](https://github.com/croezus) for creating CNO-EVIL and the sensor tracks, warnings and cockpit pages this add-on uses.

In *Nuclear Option*, you can read speed and altitude beside tracked aircraft, line up with a friendly runway, and check missile bearings and countermeasures on the existing cockpit screens. The helmet display keeps emitter labels off by default. Readings follow your Metric or Imperial setting.

## In-game previews

[![FS-12 with a missile warning on both screens, a red missile bearing on the RWR and AAM-29s selected](assets/screenshots/fs-12-missile-warning.jpg)](assets/screenshots/fs-12-missile-warning.jpg?raw=true)

<p align="center">
  <a href="assets/screenshots/fs-12-ground.jpg?raw=true"><img width="32%" src="assets/screenshots/fs-12-ground.jpg" alt="Parked FS-12 showing the 40 km tactical map, countermeasures and 20 mm cannon ammunition"></a>
  <a href="assets/screenshots/sah-46-cockpit.jpg?raw=true"><img width="32%" src="assets/screenshots/sah-46-cockpit.jpg" alt="SAH-46 cockpit with hover instruments, turbine gauges and weapons display"></a>
  <a href="assets/screenshots/fs-12-contacts.jpg?raw=true"><img width="32%" src="assets/screenshots/fs-12-contacts.jpg" alt="FS-12 in flight with speed and altitude beside tracked aircraft and radar contacts on the RWR"></a>
</p>

The FS-12 shows a missile warning on both screens. Below, from left to right: the FS-12 on the ground, the SAH-46 cockpit and the FS-12 tracking aircraft in flight. Select any screenshot to view it at full resolution.

**[Download 0.15.0 for Windows x64](https://github.com/dunlun/CNO-Extensions/releases/download/v0.15.0/CNO-Extensions-0.15.0-test.zip)** · [Release notes and test status](https://github.com/dunlun/CNO-Extensions/releases/tag/v0.15.0)

## Install

1. Install [BepInEx 5.4.23.6 (Windows x64)](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) and [CNO-EVIL 1.2.0](https://github.com/croezus/CNO-EVIL/releases/tag/v1.2.0). Run the game once, then quit to generate the configuration files.
2. Extract the download and merge its `BepInEx` folder into the folder containing `NuclearOption.exe`. Keep one copy of `BepInEx\plugins\CNO-Extensions\CnoExtensions.dll` with the included font and license. When updating, back up your previous version outside the game folder and keep your configs.
3. In `BepInEx\config\com.cnoevil.nuclearoption.overhaul.cfg`, set the following values for a map on the left and a radar warning receiver on the right, where available:

   ```ini
   TacScreenDisplayPreset = PortalMFD
   PortalMFDLeftPage = TSD
   PortalMFDRightPage = RWR
   PortalMFDTsdTerrain = true
   ```

## First flight

Start a single-player flight in the FS-12. Use `;` and `'` to cycle the left and right pages, or `/` for the center page where fitted. Hold `Left Shift` with a page key to change range.

- **Tactical map (TSD):** Set the range to **20 km (10.8 NM) or less** near a friendly airfield. A dashed 5 km (2.7 NM) line extends from the nearest visible friendly runway to help you line up. Cyan marks friendly control, red marks enemy control, and gray means unconfirmed. Check clearance separately.
- **Radar warning receiver (RWR):** A circled **M** marks a missile bearing. Green diamonds mark headings perpendicular to the threat. During a missile warning, the RWR temporarily covers the EOTS camera.
- **Helmet display (HMD):** Missile cues, countermeasures and full weapon names remain visible when available. Set `HmdContacts = true` in `BepInEx\config\local.nuclearoption.cnoextensions.cfg` to add emitter markers. Existing profiles keep their settings.

**Multiplayer:** The host and clients need matching CNO-EVIL versions (1.2.0 uses protocol 13). The add-on follows CNO-EVIL's active state and adds no network messages. Check the server's mod rules before joining.

**Aircraft:** CI-22, T/A-30, VT-7, A-19, FS-12, FS-20, KR-67, EW-25, SFB-81, C-75, AB-4, UH-90, SAH-46 and VL-49. The vanilla Q-4D Hammerhead gets a standalone RWR only.

[Setup, controls and removal](TESTING.txt) · [Display settings and build instructions](REFERENCE.md) · [Flight checklist](FLIGHT-CHECKS.txt) · [Performance notes](PERFORMANCE.md)
