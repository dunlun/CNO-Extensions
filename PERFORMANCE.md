# Cockpit performance | 2026-12-25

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

### Repeatable comparison

Use the same aircraft, mission, map, cockpit view, graphics settings, frame generation setting and zoom. Fly straight for 30 seconds, use Left Ctrl + F10 for 30 seconds, then toggle back for 30 seconds. Repeat during a sustained turn. Compare like windows and keep loading and page changes separate. Baseline retains CNO-EVIL and other mods.

`[Diagnostics] FrameSummary = true` writes `Perf` lines to BepInEx/LogOutput.log. Set false to disable. Copy the log before restarting. No telemetry leaves the machine. Each window covers roughly 15 seconds or 8192 frames, with partial windows retained at transitions after 5 seconds and 100 intervals. Focus loss and time scales other than 1 interrupt sampling. Layout -1 is the extension toggle baseline. Bits 0–3 mark TSD slots and 4–7 RWR slots in left/right/center/lower order. Range is the last tracked TSD's setting; baseline range is unobserved.

FPS measures Unity LateUpdate cadence before generated frames. `low1` is the reciprocal of mean duration for the slowest 1% of intervals. `p99_ms` is the nearest-rank 99th percentile. `over33` counts intervals longer than 1/30 s. `plugin_us`, `refresh_us` and `peak_us` measure mean, refresh-frame mean and maximum elapsed time inside the extension's LateUpdate work. These exclude later Unity rendering, GPU work, other callbacks and summary formatting. A slow frame alone cannot identify its cause.
