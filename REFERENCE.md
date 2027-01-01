# CNO-Extensions display reference

**0.15.0** (plugin `0.15.0.0`) · [Installation and controls](README.md) · [Flight checklist](FLIGHT-CHECKS.txt)

This add-on requires [CNO-EVIL 1.2.0](https://github.com/croezus/CNO-EVIL/releases/tag/v1.2.0) by [croezus](https://github.com/croezus). Use matching versions on the host and clients (protocol 13). The extension follows CNO-EVIL's active state. A held missile warning can still contribute to the count after its sensor position expires. Direction then requires a receiver contact. Fresh positions are converted from global coordinates before computing bearing, distance and closure.

## Helmet, weapons and defensive cues

**Minimal HMD** is the default. `HmdContacts = false` leaves emitter identification and bearings on the cockpit RWR. Missile warnings, spearheads, low flare alerts, countermeasures, weapon names and native instruments remain available. Existing profiles with `HmdContacts = true` retain the optional overlay until switched off.

The weapons display shows stations, selection and ammunition. Use the game's lower-right indicator for aircraft damage. The old `StoresDamage` setting is ignored.

On the KR-67, `[Display] EngineFuel` defaults to true:
- `EngineFuel` adds fuel percentage and measured mass loss per minute to the left engine gauge, and endurance (hours:minutes) and RTB margin (minutes) to the right. After five seconds, the estimate uses recent fuel loss including leaks. RTB margin subtracts a direct flight to the nearest friendly base at current ground speed and a five-minute reserve. Negative values mean the reserve is at risk. Missing estimates show `--`.

Defensive cues and weapon names are configurable under `[Display]`:

- `RWRBeams = true`: Green diamonds mark perpendicular headings for displayed missile bearings. Before a warning, the primary hard lock supplies the reference. No bearing means no steering cue. The diamonds do not confirm a radar notch. Motion chevrons require warning kinematics; seeker signal strength alone cannot establish closure.
- `HmdFlight = true`: Low selected flares (eight or fewer) and inward spearheads with upright M labels. CNO-EVIL's physical `MISSILE` and `PITBULL` messages move below the reticle. Other EW cues retain their compass position. Text depends on CNO-EVIL's `EnableHUDEWCues` and its threat priority. Spearheads can appear without text. Missile counts remain on the cockpit RWR.
- `HmdWeaponName = true`: Expand short weapon designations using the station's full name. The game retains its own icons, ammunition, safety colors, ID, RCS and engagement cues. Aryx weapons use the same station interface as vanilla weapons.

## Units, runways and contacts

Cockpit readings follow Nuclear Option's Metric or Imperial setting automatically. Aircraft speed and closure use km/h or knots, altitude uses metres or feet, vertical speed uses m/s or ft/min, and map scales use km or nautical miles. The zoom distances and hover thresholds stay fixed. Engine dials use kW and kN or hp and lbf. Diagnostic logs keep kilometres for comparison across flights.

`[Display] TSDRunways = true` shows runways on wide TSDs with terrain enabled. Each fixed field shows one runway, preferring the longest landing strip. Its length and orientation follow the actual endpoints. Width stays fixed, and the threshold bars drop out when the symbol is too short. Cyan outlines indicate friendly fields, red pointed ends indicate the opposing side and gray rails indicate unconfirmed control. The layer yields to cockpit readings and contacts. Disabled fields and moving decks are omitted.

At a TSD range setting of 20 km (10.8 NM) or less, a dashed 5 km (2.7 NM) line extends from the nearest visible friendly landing runway. Reversible runways use the nearer end. This is a geometric reference only; check landing clearance and runway condition separately. The plugin reads live airfields locally and shares one survey per second across displays.

`TSDContactData = true` in `[Display]` enables track readings on wide fixed-wing maps. Ground speed is normally centered above each eligible hostile aircraft and altitude MSL below. The selected readings and 30-second ground track use the thin selection ring's green. Crossbars mark 10 and 20 seconds where space permits. The arrow assumes constant horizontal velocity. Other readings match each aircraft symbol. Only visible, live, located tracks with recent precise observations qualify. Readings expire within four seconds of their sample; missing velocity also hides the vector.

`TSDSelectedTextPercent` and `TSDOtherTextPercent` in `[Display]` independently scale the speed and altitude text. Both default to `100` (original size) and accept integers from `90` to `130`. Symbols, rings, vectors and corner text keep their original sizes.

The selected track gets first choice of space. The display checks speed and altitude separately, tries small shifts and then uses a thin leader to a nearby pair. Each display remembers usable offsets as contacts move. Symbols stay at their native positions. Up to 16 aircraft can have labels; a fully occupied display can still run out of space.

## Cockpit layouts and terrain

Use `Left Ctrl + Home` with `FrameSummary` enabled to compare displays without toggling CNO-EVIL. The configured `Left Ctrl + F10` shortcut can also trigger CNO-EVIL.

The AB-4 wide TSD includes a 60/40 map and receiver split on both monitors. Cycling away restores full-width pages. The C-75 starts with left RWR and right TSD when the pilot preset is TSD and the independent display initializes. The SFB-81 retains its right-seat RWR. These independent screens reuse their last image between display updates. Set `[Display]` → `LimitCopilotRendering = false` for continuous camera rendering, or `CopilotRWR = false` to mirror the pilot screen.

The AB-4 upper strip shows the selected weapon, icon, quantity and four rack counts across the full width. This uses the space of the separate missile light. TSD, RWR and HMD warnings remain available. Disabling `Stores` restores the original glass and light. If the mesh layout changes or GPU readback fails, the compact strip and native light remain in use.

Terrain textures expire individually after 15 seconds without a display using them. On Inverno the cache settles at 42.7 MiB at 40 km or 32 MiB at 5 km. Helicopter pages share motion readings. `[Diagnostics] FrameSummary = true` logs local frame timing, receiver activity and estimated terrain memory by default. See [performance history and measurement notes](PERFORMANCE.md).

`HighResolutionTSD = true` uses the active map's terrain with a green tint, per-frame movement, full detail at 5 km and trilinear filtering at longer ranges. The coverage fill is 20% lighter in opacity. Disable this option to restore CNO's relief and update cadence.

`MapBrightness = 1.5` in `[Display]` targets a 50% lift at mid-gray while preserving black and white. Range: 1 (previous terrain) to 2. Linear rendering with stock sRGB DXT1 maps uses an extra blended layer. Other formats use a smaller tint adjustment. The shared terrain cache uses up to 74.7 MiB on Inverno plus a temporary buffer of up to 64 MiB. Starting at 1 skips the extra layer and limits retained textures to 21.3 MiB.

The fixed-wing 09B and RWR headers share a thin green divider that also forms the bottom of the center bracket. Wide RWR pages center each data group between separators and use the map's ring center and radius where space permits. Compact and rotorcraft scopes keep their dedicated dimensions.

The FS-12 stores page fits the rear view to the artwork's aspect ratio. Hardpoint and selection markers follow the narrower projection.

`WideTSD = true` enables the 09B Open Corners layout on fixed-wing TSD pages. The heading-up map reuses CNO-EVIL's terrain sprite, projection, contacts, compass and sensor effects. The active map supplies both dimensions, including the 2:1 Ignus Archipelago. `PortalMFDTsdTerrain` controls the terrain layer. The lower corners reuse the native target card's identification, bearing and range; VC is horizontal closure when a live located track supplies velocity. Rotorcraft retain their hover instruments and gain a wider terrain viewport. Set `WideTSD = false` to restore the previous layout.

## Radar warning receiver and missile alerts

TSD and cockpit RWR share the same missile warning dimensions on each display. Wide panels reserve up to 160 page units for the warning and keep the counters outside its sloped edges.

Cockpit TSD and RWR missile warnings fill the sloped frame through both flash phases. The enhanced cockpit RWR retains the green brackets between warnings when frames are enabled.

Moving missile rings on the cockpit and Q-4D displays reuse the same 31 points for each 30-segment circle. The same optimization applies to small circular markers on the hover, stores and gauge displays. Partial arcs and large circles retain their existing sampling.

Each enhanced cockpit RWR page builds its rings, clock ticks and crosshair on a separate mesh behind the contacts. Moving symbols and flashing warnings can update without rebuilding this fixed geometry. The page hides the grid when the native scope resumes and removes it when the page is disposed.

Cockpit RWR pages and helicopter stores share one countermeasure reading per display refresh. The extension skips this read when no page requests it. It reuses formatted counts, bearings, signal percentages and countermeasure labels while continuing to sample live readings at 10 Hz.

To reduce flicker, the cockpit and Q-4D give the previous leading visible emitter a four-percentage-point preference in signal strength and other visible emitters two points. This applies only to selection within the same threat level. Bearings, signal readouts and identification use current readings. Guidance still outranks locks, locks outrank searches, and missiles keep their own priority. The HMD ranking is unchanged.

The enhanced cockpit scope considers all valid receiver contacts in priority order until 16 symbols fit. Overlapping emitters leave space for weaker contacts on other bearings. The HMD still evaluates the first 24 candidates and displays up to eight.

The enhanced cockpit and Q-4D scopes apply the 16-symbol limit after missile grouping. Hidden missiles leave room for contacts from other directions.

Wide enhanced cockpit RWR pages show separate `SRCH`, `LOCK` and `GUIDE` counts. The center stays reserved for `MISSILE` and the native status badge stays at the right. Compact and helicopter headers retain their previous layouts.

The cockpit and Q-4D count a missile once during the transition from a direct seeker signal to an existing CNO-EVIL warning. An illuminator can confirm a warned missile without providing a separate seeker bearing. Its count is retained without putting a missile symbol on the illuminator. Guidance alone still produces no missile count. Separate missiles on one bearing count individually.

A working receiver with no contacts shows zero counts. A missing, disabled or mismatched receiver shows `RWR OFF` and `--` for unavailable counts. The extension clears its cached contacts and guidance warning on receiver loss.

The enhanced cockpit and Q-4D keep two M symbols even on identical bearings. Overlapping symbols shift along their bearings for clearance. A further missile is hidden if it fits within a 15° sector with two already displayed missiles. Counts include hidden contacts. The cockpit rim ticks within about 9° merge independently. Threat symbols have transparent interiors, with continuous bearing lines underneath. The primary emitter readout retains its permitted ID even when a missile obscures its symbol.

The cockpit RWR reads the existing CNO-EVIL receiver and warning feed. A red circled M connects to a rim tick only when a missile bearing is available. Guidance can trigger the warning banner on its own. Numeric aircraft codes require classification and a located high-tier track. Overlapping contacts yield to missiles, guidance and locks in that order. Counts include hidden symbols.

Set `EnhancedRWR = false` to restore the previous cockpit scope. The standalone Q-4D overlay is independent. See [TESTING.txt](TESTING.txt) for installation, supported aircraft, controls and rollback.

With `CockpitFont` enabled, the four native system indicators use centered, single-line Chakra labels sized to their individual button faces. The game retains control of their states and warning colors.

The vanilla Q-4D Hammerhead has a standalone lower-right Clear Glass RWR (420 px diameter, 36 px inset at 1440p). It follows the local drone in cockpit, chase and orbit views, and hides on the full map. `Q4DRWR = false` disables it. It reads CNO-EVIL's receiver and missile warnings without adding sensors. Signal strength sets radial placement for emitters; this is not a range scale. `RWR OFF` means receiver data is unavailable.

The Q-4D draws continuous lock, guidance and missile lines behind the symbols. Located aircraft with high identification use the same numeric codes as the cockpit when the receiver permits classification. The red banner includes the full detected missile count, including grouped returns. Guidance alone shows `MISSILE` without a number. The VL-49 RWR temporarily replaces `SRC` with `MSL` while missiles are detected.

With `HmdContacts = true`, the optional A1 overlay uses triangles for aircraft, squares for `RDR`, brackets for ships and fine corners for other emitters. `AZ` means only a horizontal bearing is available. At 1080p the lock and guidance stems are 17 pixels long. Two short dashes indicate inside estimated range, a 6-pixel stroke indicates outside and a dot means unknown.

On compact displays such as the KR-67 and CI-22, the TSD keeps heading, airspeed and altitude. The RWR reports searching radars (`SRCH`), hard locks (`LOCK`) and emitters providing missile guidance (`GUIDE`). `TRK` is the sum of locks and guidance. Missile seekers count separately under `MSL`. Rotorcraft keep the hover/cruise indication on the TSD and show `SRCH` on the RWR until a missile warning takes priority.

`CameraRWR` is enabled by default. While the cockpit MISSILE warning is active, a temporary RWR covers the EOTS camera page. Both follow detected seekers, confirmed missile warnings and active guidance within three seconds of the latest guidance ping. Search or hard lock alone leaves the camera visible. CNO keeps control of the camera and page selection, including its automatic return when the camera turns off. Select another page normally at any time. Set `CameraRWR = false` to disable this behavior independently.

## Optional HMD emitter display

A1 projects the receiver's last measured world direction through the current cockpit view on camera movement or zoom. A direction may contain measurement error or lag. It gives no range or confirmed target position. IDs stay upright beneath the marker and use the overlay font. Native instrument bounds refresh at the display rate. Overlapping strokes and IDs retain 40% opacity.

`HmdContacts = false` disables emitter cues independently. The overlay displays up to eight separated contacts. Guidance and hard locks take priority. Nearby edge arrows can stagger for clearance; overlapping in-view contacts retain the higher priority symbol. Check the RWR for the full picture. Missile spearheads retain their original aircraft-relative convention.

When CNO permits classification and the local faction has a located, high-identification track, aircraft use designation numbers such as `12` for FS-12. Otherwise a class label or `U` is shown. Range requires a recent precise track and a known type. The estimate uses the longest nominal anti-air weapon range available to that model in the game data. Actual loadout, weapon availability, altitude and launch conditions may differ. No enemy loadouts or exact enemy transforms are queried.

| Indication | Meaning |
|---|---|
| Gray dot | Unknown range or uncertain boundary |
| Short solid green | Outside estimated reach |
| Medium dashed amber | Inside estimated reach |
| Long solid red | Receiver reports a hard lock |
| Long solid red, symbol flashes at 3 Hz | Receiver reports missile guidance from this emitter. This cannot identify every launch. |

The extension adds no network messages or host-side services. Multiplayer requires a compatible CNO-EVIL session and permission to use these displays. Bearings, identification and warning states depend on the receiver and the data supplied by the session.

## Building, testing and artwork

Run `.\tests\check.ps1` for the offline suite. To include the installed maps, use UnityPy to generate the optional local test data first: `python -B tests/RunwayExamples.py "<game folder>\NuclearOption_Data"`. The test reads `bin/runways-local.json` when present. See [performance notes](PERFORMANCE.md) for additional cockpit geometry checks.

Run `.\build.ps1` to build under `bin\`. Add `-Install` to install while the game is closed. Run `.\package.ps1` to check the installed DLL, reflected bindings and embedded artwork, then create the four-file tester ZIP under `bin\`. Both scripts accept `-Game` for a different Steam library and `-Plugins` for a mod installer profile's plugins directory.

Keep `ChakraPetch-SemiBold.ttf` and `chakrapetch-OFL.txt` beside the DLL. The font is distributed under the [SIL Open Font License](assets/chakrapetch-OFL.txt). `CockpitFont = false` restores the original lettering.

The DLL embeds three image sheets from `assets/`:

- `HmdIcons.png`: FLARE, CHAFF, ECM and DECOY in that order. `HmdIcons = false` restores the original artwork.
- `Rear.png`: ten fixed-wing views in two columns of five, in `Runtime/Fleet.cs` order. The AB-4 uses the native bay diagram and a separate weapon strip.
- `Rotor.png`: UH-90, SAH-46 and VL-49. The VL-49 starts with center RWR when the configured center page is RADAR. `Left Ctrl + \` toggles its mirrored outer TSDs between map and stores. `OuterStores` is configurable.
