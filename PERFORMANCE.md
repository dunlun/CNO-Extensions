# Cockpit performance | 2026-12-25

Run `.\performance.ps1` to generate `flight-report.html` from the current log and local backups. Override `-Log` and `-Backups` for other installations. The report includes build numbers, timestamps, portal boundaries and numeric performance records. Its generated copy stays outside Git. Open `assets/performance-template.html` for a blank report and drop in logs directly. Browser imports last until reload. Back up `LogOutput.log` before restarting the game to retain a recording.

The 33 archived BepInEx logs containing a plugin load line represent 26 distinct files by SHA-256. Eighteen mention an FS-12 portal. None contains comparable frame-time samples. Counts below describe log coverage, not flight duration or FPS.

| Phase | Distinct logs | FS-12 | Evidence |
|---|---:|---:|---|
| 0.1 | 1 | 1 | Initial cockpit work |
| 0.2 | 11 | 6 | Fleet and stores integration |
| 0.3 | 6 | 5 | Rotorcraft and HMD work |
| 0.4 | 4 | 2 | HMD, camera RWR and standalone scope work |
| 0.5 through 0.5.0.21 | 4 | 4 | 09B and high-resolution terrain |

### Measurements and estimates

- The RWR mesh replay avoided 2,240,160 vertices in dynamic rebuilds across 1,800 simulated frames. Static geometry is still rendered. The three-view mock reads countermeasures once per refresh. Neither test measures game FPS.
- 0.5.0.20 reused stock terrain directly. 0.5.0.21 added per-frame translation and a shared filtered texture, up to 21.3 MiB. 0.5.0.22 added a second layer and compressed copy. Estimated retained cache at 40 km: Heartland 50.7 MiB, Ignus 37.3 MiB, Inverno 74.7 MiB. Estimates exclude the game's source, temporary buffers and driver overhead.
- The 0.5.0.22 player log confirms gamma lift on the 8192² map. Streamline reported three intervals over 100 ms around 15:37:55–15:38:05 with frame generation active. The logs do not establish whether these occurred during flight, loading or focus changes.
- 0.5.0.23 releases both filtered textures and the compressed copy after 15 seconds of disuse. Measure the first return to TSD separately from steady flight.

### First flight recording: 0.5.0.23

FS-12, Inverno Highlands free flight, TSD at 40 km and RWR. All eight windows were layout 33. Two groups were separated by a cockpit portal reattachment. No extension-only baseline or extension toggle event was logged.

| Enabled segment | Frames | Seconds | Mean FPS | Window 1% lows | Window p99 ms | Mean plugin µs |
|---|---:|---:|---:|---:|---:|---:|
| Before reattachment | 5,848 | 60.01 | 97.45 | 52.3–82.2 | 11.74–12.20 | 13.42 |
| After reattachment | 5,670 | 60.02 | 94.47 | 72.2–81.8 | 11.97–12.28 | 13.85 |

Combined: 11,518 frames over 120.03 s, approximately 95.96 FPS. One measured interval exceeded 33.33 ms. The extension's measured work averaged 13.63 µs per frame (0.131% of elapsed time), peaking at 414.4 µs. The 2.98 FPS difference between groups cannot be attributed to the extension. DLSS frame generation changed state during the session. These summaries omit unrecorded intervals, including initial attachment.

### First extension-only comparison: 0.5.0.24

FS-12 on Inverno Highlands, 25 December 2026. Both Left Ctrl + Home toggles registered. The two enabled stretches used layout 33 at 40 km with gamma lift. CNO-EVIL remained present during the baseline; its range was unobserved. All 15,528 intervals measure Unity cadence before frame generation.

| Phase | Seconds | Frames | FPS | Mean ms | Window p99 ms | Intervals over 33.33 ms |
|---|---:|---:|---:|---:|---:|---:|
| Enabled | 87.40 | 8,470 | 96.91 | 10.32 | 11.72–12.16 | 1 |
| Extension off | 35.49 | 3,382 | 95.29 | 10.49 | 12.01–12.06 | 0 |
| Re-enabled | 37.22 | 3,676 | 98.76 | 10.13 | 11.66–12.15 | 0 |

Combined enabled FPS was 97.46, calculated from total frames divided by total seconds. Both enabled stretches averaged above baseline, with overlapping p99 ranges. There is no clear sustained FPS penalty in this flight. The sequential test did not control scenery or camera position, so it cannot establish a speedup or isolate GPU cost.

Median window 1% lows were 79.5 FPS enabled and 81.4 FPS off. The first enabled window had the only interval over 33.33 ms and a 50.6 FPS low. No individual trigger can be inferred from window summaries. The extension's measured LateUpdate work averaged 13.04 µs enabled versus 0.60 µs during baseline, a difference of about 0.0124 ms per frame. Keep the current terrain quality and use this free-flight run as a reference for later comparisons.

### 0.5.0.25: cache and simulated workload

The 5 km gamma copy and the two filtered textures expire independently after 15 seconds without a request from any display. Mixed near and distant views retain both. The first return to an expired range rebuilds the required resources and may hitch. Image resolution, filtering and brightness are unchanged.

| Map | Previous at 40 km | Settled at 40 km | Settled at 5 km |
|---|---:|---:|---:|
| Heartland | 50.7 MiB | 42.7 MiB | 8 MiB |
| Ignus Archipelago | 37.3 MiB | 21.3 MiB | 16 MiB |
| Inverno | 74.7 MiB | 42.7 MiB | 32 MiB |

`terrain_KiB` estimates the extension's retained texture data at the last refresh from the DXT1 dimensions and ARGB32 mip chain. Driver allocation, temporary buffers and the game's own textures are excluded.

The offline receiver test advances all bearings, samples once and draws one or three mock panels per refresh. One local run of 2,000 refreshes per case measured:

| Emitters + missiles | One view | Three views |
|---|---:|---:|
| 16 + 2 | 2.48 µs | 2.83 µs |
| 64 + 8 | 11.16 µs | 11.95 µs |
| 101 + 12 | 25.87 µs | 26.15 µs |

All cases allocated zero managed bytes after warm-up. The mock excludes Unity rendering and most cockpit processing. Rotor tests checked three consumers sharing one velocity read, hysteresis, heading-relative drift and missing velocity. Actual combat FPS, GPU memory, helicopter layouts and copilot behavior still need flight measurements.

For each timing window, `rx_samples` counts refreshes with a valid receiver. `emitters_max`, `tracks_max` (locks plus guidance) and `missiles_max` are separate peaks. `warnings`, `copilot` and `popup` count refreshes with active warnings, an independent copilot display and an EOTS popup respectively. `busy` counts receiver samples with a lock, guidance, missile, warning or at least 16 emitters. `busy_us` and `quiet_us` average the full extension refresh work in those two groups. A missing group reports -1. These are local counts from existing readings. No additional sensor scans are performed.

### 0.5.0.26: crowded receiver comparison

The missile placement search skips repeated endpoints and stops checking a candidate as soon as its minimum separation cannot beat the current best. Cockpit and Q-4D overlap checks use squared component distances. The reference test matched all 116,021 placement decisions and coordinates across 5,000 randomized layouts.

| Three mock panels, moving bearings | 0.5.0.25 rerun | 0.5.0.26 |
|---|---:|---:|
| 16 emitters + 2 missiles | 2.80 µs | 2.38 µs |
| 64 emitters + 8 missiles | 12.34 µs | 8.90 µs |
| 101 emitters + 12 missiles | 26.74 µs | 13.83 µs |

These are elapsed times per receiver refresh over 2,000 iterations per case, with zero managed allocations after warm-up. Flight FPS and Unity rendering costs are outside this test.

### 0.5.0.27: TSD geometry and weapons labels

The fixed-wing 09B page keeps its corner and header mesh until the separator setting or missile warning phase changes. Live text still refreshes and terrain motion remains independent. A synthetic replay with separator switches and alternating warning phases matched the reference geometry over 10,000 updates, skipping 8,266 geometry passes. This measures avoided CPU work preparing geometry; the previous build already suppressed uploads of unchanged meshes.

The G and MAX labels reuse the last formatted values. Stores and cargo counts reuse the existing number cache for 0–255. A mock test of 10,000 unchanged header pairs and seven station quantities allocated zero managed bytes after warm-up. This test excludes game ammunition formatting, changing readings and Unity rendering.

### 0.5.0.28: fleet layout review

The offline scope and header checks cover 16 page sizes across 14 profiles. CI-22, T/A-30 and UH-90 dimensions come from CNO-EVIL 1.1.9 screen rectangles and page sizing. The other 11 profiles use archived attachment measurements, including two widths each for EW-25 and VL-49. Portrait selection brackets are checked for 1–15 stations. These are geometry checks; text rendering, native masks and artwork still need visual confirmation in Unity.

Station spacing is calculated on loadout rebuild. A circular stencil mask now clips radar coverage inside the rectangular 09B viewport. This adds rendering work when coverage is visible; GPU cost has not been measured.

### 0.5.0.29: helicopter cargo and bomber bays

The UH-90 now reads each loaded bay's own definition. UH-90 and VL-49 TSDs share one cargo scan per refresh. With two mock cargo items and three views, 10,000 refreshes made 20,000 quantity reads, no further hardpoint name reads and zero managed allocations after warm-up. This excludes formatting the surrounding cockpit labels and Unity rendering. SFB-81 inner rack layout is resolved per side at loadout rebuild; all nine empty, combined and split pairings passed synthetic checks. Actual loadout availability and rendering remain unverified in flight.

### 0.5.0.30: copilot camera scheduling

The independent right-seat RWR camera uses the existing display refresh schedule. Its 1024 x 512 target holds the previous image between updates. Pending requests survive skipped Unity render frames. A lost texture is recreated at refresh; an unrecoverable target triggers the existing mirrored fallback.

In 60-second mock runs with exactly 10 display updates per second, the scheduler enabled 600 camera frames at each of 10, 30, 60, 100 and 120 FPS. At 100 FPS this skips 5,400 of 6,000 potential camera passes. The mock scheduler allocated zero managed bytes after warm-up. These counts exclude Unity camera activation, actual drawing and GPU time. Continuous rendering remains available via `LimitCopilotRendering = false`.

### 0.5.0.31: engine and status gauges

The dial scales share 21 tick directions and 24 arc samples. One visible dial avoids 42 trigonometric calls per refresh for the ticks alone, or 504 across the four VL-49 panels with three dials each. Shared arc samples also cover a cache miss when a changing fill shifts a later dial in the mesh. Moving needles and partial arcs retain their live angles. Fuel and throttle bars round once per column, and unchanged percentage and nozzle readouts reuse their strings.

10,000 mock dials with varying positions, radii and mesh offsets matched the previous fixed arcs and tick vertices, colors and caps. The same test checked percentage and angle formatting and string reuse. These checks do not measure in-game frame time.

### 0.5.0.32: HMD overlap fade

The HMD projects each distinct corner of an instrument's local bounds once. A stroke skips detailed clipping against boxes outside its extent. A synthetic scene of 32 flat and 32 volumetric instruments needed 384 projections per sample, down from 512. A warmed replay of 100,000 short strokes took 55 ms before and 14 ms after in one local comparison, with the same aggregate faded length and zero managed allocations in the stroke loop. Timing excludes projection, Unity rendering and the rest of the plugin. Actual savings depend on instrument geometry and placement.

### 0.5.0.33: shared terrain position

Each LateUpdate starts a fresh position sample. The first active terrain or TSD altitude read obtains the local aircraft's global position. Other displays reuse it with their own map radii and range settings. The mock replay moved two maps over 10,000 frames with one changing scale and 1,000 altitude reads. Position calls fell from 21,000 to 10,000, with exact expected offsets and zero managed allocations in the replay loop. The test also checks an aircraft change and an inactive terrain layer. It does not measure Unity rendering or FPS.

### 0.5.0.34: offline fleet review checkpoint

The local tester build compiled against Steam 27635720, BepInEx 5.4.23.6 and CNO-EVIL 1.1.9. The compatibility check covers 43 fields and two methods used through reflection or Harmony. The inherited HMD aircraft field is checked by name and declaring class because the desktop CLR cannot load every Unity interface on `Aircraft`. The package check also verifies the three embedded artwork sheets and the four allowed archive entries.

The offline suite covered 14 profiles at 16 page sizes, 116,021 missile placements, and 10,000 alternating warning/seeker handoffs with no managed allocations in the warmed handoff loop. The rotor stores tests exercised missing and replaced weapon managers, page changes, resizing and recovery. The three-view mock with 101 emitters and 12 missiles measured 14.33 µs per refresh in the final run. See earlier entries for the scope of each benchmark.

### 0.5.0.34: Inverno Highlands free flight

The first recording on Steam 27635720 contained 39 windows and 48,043 measured intervals. The FS-12 and KR-67 attached 09B, RWR and seven and ten physical mounts respectively. The SAH-46 attached wide terrain, RWR, stores and all three engine gauges. The logs showed no extension errors or warnings. These attachment records cannot confirm visual alignment.

| Aircraft | Extension | Seconds | Frames | FPS | Mean plugin µs/frame | Peak plugin ms | Frames over 33.33 ms |
|---|---|---:|---:|---:|---:|---:|---:|
| FS-12 | On | 208.11 | 18,618 | 89.46 | 14.27 | 5.76 | 2 |
| FS-12 | Off | 20.03 | 1,731 | 86.42 | 0.80 | 0.05 | 0 |
| KR-67 | On | 180.06 | 16,290 | 90.47 | 20.72 | 8.13 | 1 |
| SAH-46 | On | 129.72 | 11,404 | 87.91 | 24.75 | 11.44 | 0 |

FPS uses total frames divided by recorded time. Plugin means are frame-weighted. The two short FS-12 off windows were sequential, so the difference does not establish a speedup. All 4,891 receiver samples were quiet. The 40 km terrain estimate settled at 43,690 KiB (42.7 MiB) and the Unity log confirmed gamma lift. The largest plugin sample fell in a SAH-46 TSD-only window between RWR page changes. The log cannot attribute the spike to an individual operation. No measured interval in that window exceeded 33.33 ms. Combat, the copilot camera and mixed zoom were not exercised in these summaries.

### 0.5.0.35: locating intermittent peaks

With FrameSummary enabled, `spikes_2ms` counts measured LateUpdate calls taking at least 2 ms. For the slowest call in each window, `peak_stage` and `stage_us` identify the longest timed section, `peak_refresh` indicates a scheduled display refresh, and `following_ms` measures from that call's start to the next LateUpdate start within the window (-1 if unavailable). Timing includes scheduling pauses and any garbage collection during the section. A long section alone cannot establish cause. Layout transitions still start a new window and exclude the transition sample.

Starting with 0.13.0.2, `weapon_name` is timed separately. `hmd_entries` counts the first refresh with contacts after an empty or hidden HMD, including the first acquisition. `entry_peak_us` records the slowest such refresh. `hmd_repeats`, `repeat_us` and `repeat_peak_us` give the count, mean and maximum for continuing contact refreshes. These can include new emitters while other contacts remain visible. Both measurements include simultaneous flight cues. A zero count means no samples for that category. Earlier `hmd_sample` peaks included weapon name processing and cannot be assigned to either category retrospectively.

To repeat the SAH-46 test in Inverno free flight, keep the 40 km TSD visible. Fly 60 seconds with RWR, 60 seconds with another right page, then 60 seconds with RWR again. Keep focus and normal time scale throughout.

### 0.5.0.36: weapon icon readback

The 0.5.0.35 KR-67 recording covered 18,531 intervals in 194.79 seconds (95.13 FPS, 18.34 µs mean plugin time). Four plugin calls reached 2 ms. Stores dominated both affected windows' peaks (5.09 of 5.20 ms and 2.89 of 3.00 ms). The following intervals were 10.78 and 8.96 ms. These timings do not identify the individual operation or explain the 13 intervals over 33.33 ms.

On supported hardware, a first-use icon now requests asynchronous GPU readback, converts the pixels on a worker and uploads the result during a later stores refresh. Only one conversion per stores panel can be pending. Until ready, an uncached icon stays blank. Unsupported hardware retains synchronous conversion. The callback and worker are outside the LateUpdate timing; compare frame intervals as well as stores peaks. Repeat the KR-67 selection sequence with fresh and cached icons.

### 0.5.0.36: KR-67 follow-up

The follow-up contained 18 windows, 24,281 intervals in 261.61 seconds (92.81 FPS), 18.68 µs mean measured plugin time and two intervals over 33.33 ms. The longest measured call took 0.873 ms, including 0.762 ms in stores. No plugin call reached 2 ms. The earlier peaks did not recur in this recording. Conditions differed, and the callback and worker are outside the measured region.

### 0.13.0.4: Open Corners

The five `entry_*_us` fields (resolve, setup, mask, flight, draw) split the same slowest HMD acquisition in each window. Resolve includes initial countermeasure preparation; draw includes final canvas activation. Camera motion between receiver samples is charged to `hmd_frame`. Check both while turning and zooming. Instrument bounds and receiver data still refresh at the display rate.

The preceding 0.13.0.3 FS-12 log had two runs, 18,802 measured intervals, 12 entries and 895 continuing updates. The slowest entry was 2.088 ms inside a 3.022 ms plugin call. Only one measured call reached 2 ms. The two runs had different workloads; only the first had busy samples.

### 0.13.0.2: FS-12 combat baseline for 0.13.0.3

The December 27 recording session included 15,285 enabled intervals (172.67 s), 698 busy refreshes and six HMD entries. The two plugin calls above 2 ms took 3.588 and 2.287 ms, with HMD entry stages of 2.210 and 2.094 ms. The 798 continuing HMD refreshes averaged 152.46 µs. The separate 14.05 s disabled segment had a different workload and cannot establish the FPS cost.

0.13.0.3 prepares a hidden canvas, four steady IDs, one flashing ID and two flight labels over quiet refreshes, adding at most one label per refresh. Live cues bypass preparation. Compare both `hmd_sample` during setup and `hmd_entry` on acquisition and reacquisition. The timings above do not isolate Unity object creation, rendering or first-use compilation. Live improvement remains unverified.

### 0.13.0.2: FS-12 quiet flight

The 40 km TSD and RWR recording covered 10,785 measured intervals over 110.87 seconds (97.28 FPS). Mean plugin time was 12.62 µs. The peak was 0.788 ms, including 0.715 ms in stores. No measured plugin call reached 2 ms. Of 13 intervals over 33.33 ms, 11 occurred in window 5, where the longest measured plugin call was 0.417 ms. The log does not establish a cause. No emitters, HMD contact entries, warnings or extension-off baseline were recorded.

The dashboard's flight coverage table combines enabled windows from recordings of the selected build. It separates cockpit aircraft from the standalone Q-4D and excludes baseline and missing-portal windows. The slow interval table uses only the selected recording and aircraft. Dropping a combined log with several development build headers separates their measurements.

### Multi-display acceptance

Optional read-only fleet checks (UnityPy and ILSpy CLI, from the project directory):

```powershell
$assets = "$game\NuclearOption_Data\resources.assets"
$portal = Join-Path $env:TEMP 'CnoPortalLayout.cs'
ilspycmd -t CnoEvil.Components.TacScreenPortalMFD "$game\BepInEx\plugins\CNO-EVIL\CNOEVIL.dll" | Set-Content -Encoding utf8 $portal
python -B tests/FleetAssets.py $assets $portal
python -B tests/CockpitGlass.py $assets
python -B tests/StoresGlass.py $assets
```

With 0.14.0.1 and CNO-EVIL 1.2.0, all 14 cockpit prefabs and 23 glass regions passed the fleet check. It compares mesh UV bounds with the dependency's screen rectangles (seven atlas pixels of edge tolerance), checks the native display components, verifies physical HMD references including the shared trainer/A-19 HUD, and checks named SFB-81 and C-75 mounts. Q-4D has a separate aircraft and HUD check. The layout parser expects ILSpy 9.1 formatting. A separate comparison of all 16 page sizes with `FleetTest` found differences below 0.001 page units.

`CockpitGlass.py` checks the FS-12 respawn measurements, CI-22 propeller border and split glass geometry. Both sides matched expected UV area within 0.11% for SFB-81, C-75 and AB-4. VL-49 outer and center glass matched within 0.64%.

`StoresGlass.py` checks all 14 weapons layouts against the cockpit meshes. It models the native status layout groups and checks each mirrored readout separately, including the narrower C-75 copilot glass. It also checks the archived A-19 width and runs `AlkyonStrip.py` for the AB-4 mesh remap (Windows .NET Framework compiler required). Live GPU buffer access, material assignment, individual loadouts and camera output still require flights.

The report groups enabled windows by build across recordings. A layout is a distinct combination of TSD and RWR slots; two unrelated pages may share the same layout. Missing portal and extension-off windows do not count. The copilot field counts refreshes with an attached display root. Confirm camera output visually.

1. Start with SFB-81 free flight. Keep the pilot TSD for 30 seconds, cycle the pilot page with semicolon, hold another page for 30 seconds, then cycle back to TSD for 30 seconds. Watch the right-seat RWR for blanking or duplication during turns. Repeat on C-75 and AB-4. CNO-EVIL 1.1.9 assigns only the Left slot on these aircraft.
2. On VL-49, CNO-EVIL 1.1.9 exposes Left and Center. The two outer screens mirror Left. Hold the outer TSD and center RWR for 30 seconds at 40 km, then at 5 km, then back at 40 km. Check both outer maps and toggle outer stores. Cycle the center page and restore RWR. Layout 65 is Left TSD plus Center RWR.
3. Keep the game focused at normal time scale. Archive the log before restarting. A mirrored fallback can be intentional; check the configuration and attachment messages before diagnosing a failure.

### 0.5.0.37: receiver display completion

The Q-4D retains direction and return index for up to 16 displayed contacts, draws rays first and resolves aircraft codes only for visible classified aircraft. The mock verified 10,000 steady identified updates without managed allocations. A 101-missile replay retained three visible symbols and three rays across two opposing bearings, with all 101 in the warning count. The VL-49 uses the existing shared missile count. No additional receiver pass or network messages are involved.

### Repeatable comparison

Use the same aircraft, mission, map, cockpit view, graphics settings, frame generation setting and zoom. Fly straight for 35 seconds, use Left Ctrl + Home for 35 seconds, then toggle back for 35 seconds. Repeat during a sustained turn. Compare like windows and keep loading and page changes separate. Baseline retains CNO-EVIL and other mods. In 0.5.0.24 the comparison shortcut requires FrameSummary. Avoid F10 during tests because CNO-EVIL also binds it. Layout -2 marks a missing portal on a previously identified aircraft and must be analyzed separately.

`[Diagnostics] FrameSummary = true` writes `Perf` lines to BepInEx/LogOutput.log. Set false to disable. Copy the log before restarting. No telemetry leaves the machine. Each window covers roughly 15 seconds or 8192 frames, with partial windows retained at transitions after 5 seconds and 100 intervals. Focus loss and time scales other than 1 interrupt sampling. Layout -1 is the extension toggle baseline. Bits 0–3 mark TSD slots and 4–7 RWR slots in left/right/center/lower order. Mixed TSD ranges log `range=-1km`; baseline range is unobserved.

FPS measures Unity LateUpdate cadence before generated frames. `low1` is the reciprocal of mean duration for the slowest 1% of intervals. `p99_ms` is the nearest-rank 99th percentile. `over33` counts intervals longer than 1/30 s. `plugin_us`, `refresh_us` and `peak_us` measure mean, refresh-frame mean and maximum elapsed time inside the extension's LateUpdate work. These exclude later Unity rendering, GPU work, other callbacks and summary formatting. A slow frame alone cannot identify its cause.
