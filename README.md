# CNO Extensions

**0.12.0.3 development build** · [Published 0.5.0.38 tester ZIP](https://github.com/dunlun/CNO-Extensions/releases/download/v0.5.0.38/CNO-Extensions-0.5.0.38-test.zip) · [Release notes](https://github.com/dunlun/CNO-Extensions/releases/tag/v0.5.0.38)

The [KR-67 integration preview](fleet/integration.html) shows the first aircraft with damage and fuel information on existing instruments. Two `[Display]` settings default to true:

- `StoresDamage` highlights the wings and tail on the [FS-12 weapons display](FS12-damage.html) and the wings and engines on the KR-67. The FS-12 groups flaps and ailerons with their wing, and rudder and vertical stabilizers with the tail. Each section shows the worst observed damage. Amber indicates damage. Red indicates detachment or at most 25 of 100 hit points. Missing parts cannot be assessed. Unmarked areas are not a guarantee of airworthiness.
- On the [FS-20](FS20-damage.html), `StoresDamage` tracks both wings, both fins and the engine independently. Wing readings include ailerons and elevators. The engine includes the nozzle and excludes the lift fan. Hardpoint connectors follow the lower silhouette even with damage cues disabled.
- `EngineFuel` adds fuel percentage and measured mass loss per minute to the left engine gauge, and endurance (hours:minutes) and RTB margin (minutes) to the right. After five seconds, the estimate uses recent fuel loss including leaks. RTB margin subtracts a direct flight to the nearest friendly base at current ground speed and a five-minute reserve. Negative values mean the reserve is at risk. Missing estimates show `--`.

The [defensive avionics preview](fleet/defense.html) illustrates RWR C and compares HMD missile cues. New `[Display]` settings:

- `RWRBeams = true`: Green diamonds mark perpendicular headings for displayed missile bearings. Before a warning, the primary hard lock supplies the reference. No bearing means no steering cue. The diamonds do not confirm a radar notch. Motion chevrons require warning kinematics; seeker signal strength alone cannot establish closure.
- `HmdFlight = true`: Low selected flares (eight or fewer), missile count and inward spearheads with an open trailing chevron and upright M labels. The game controls bank and altitude displays. The former `LowAltitudeMetres` setting is ignored.
- `HmdWeaponName = true`: Expand short weapon designations using the station's full name. The game retains its own icons, ammunition, safety colors, ID, RCS and engagement cues. Aryx weapons use the same station interface as vanilla weapons.

Cockpit readings follow Nuclear Option's Metric or Imperial setting automatically. Aircraft speed and closure use km/h or knots, altitude uses metres or feet, vertical speed uses m/s or ft/min, and map scales use km or nautical miles. The zoom distances and hover thresholds stay fixed. Engine dials use kW and kN or hp and lbf. Diagnostic logs keep kilometres for comparison across flights.

`TSDContactData = true` in `[Display]` enables [B3](fleet/target-vectors.html) on fixed-wing 09B maps. Ground speed is normally centered above each eligible hostile aircraft and altitude MSL below. The selected readings and 30-second ground track use the thin selection ring's green. Crossbars mark 10 and 20 seconds where space permits. The arrow assumes constant horizontal velocity. Other readings match each aircraft symbol. Only visible, live, located tracks with recent precise observations qualify. Readings expire within four seconds of their sample; missing velocity also hides the vector.

[Hybrid D](fleet/formation.html) gives the selected track first choice of space. It checks speed and altitude separately, tries small shifts and then uses a thin leader to a nearby pair. Each display remembers usable offsets as contacts move. Symbols stay at their native positions. Up to 16 aircraft can have labels; a fully occupied display can still run out of space. The browser comparison uses simulated tracks.

Built for Steam 27635720, BepInEx 5.4.23.6 and CNO-EVIL 1.1.9. Install both dependencies separately. Start with the short checks in [TESTING.txt](TESTING.txt). Use `Left Ctrl + Home` with `FrameSummary` enabled to compare displays without toggling CNO-EVIL. The configured `Left Ctrl + F10` shortcut can also trigger CNO-EVIL.

On the SFB-81, C-75 and AB-4, the independent copilot RWR reuses its last image between display updates. Set `[Display]` → `LimitCopilotRendering = false` for continuous camera rendering, or `CopilotRWR = false` to mirror the pilot screen.

Terrain textures expire individually after 15 seconds without a display using them. On Inverno the cache settles at 42.7 MiB at 40 km or 32 MiB at 5 km. Helicopter pages share motion readings. Development builds log local frame timing, receiver activity and estimated terrain memory by default. See [performance history and measurement notes](PERFORMANCE.md).

`HighResolutionTSD = true` uses the active map's terrain with a green tint, per-frame movement, full detail at 5 km and trilinear filtering at longer ranges. The coverage fill is 20% lighter in opacity. Disable this option to restore CNO's relief and update cadence.

`MapBrightness = 1.5` in `[Display]` targets a 50% lift at mid-gray while preserving black and white. Range: 1 (previous terrain) to 2. Linear rendering with stock sRGB DXT1 maps uses an extra blended layer. Other formats use a smaller tint adjustment. The shared terrain cache uses up to 74.7 MiB on Inverno plus a temporary buffer of up to 64 MiB. Starting at 1 skips the extra layer and limits retained textures to 21.3 MiB.

The fixed-wing 09B and RWR headers share a thin green divider that also forms the bottom of the center bracket. Wide RWR pages center each data group between separators and use the map's ring center and radius where space permits. Compact and rotorcraft scopes keep their dedicated dimensions.

The FS-12 stores page fits the rear view to the artwork's aspect ratio. Hardpoint and selection markers follow the narrower projection.

`WideTSD = true` enables the 09B Open Corners layout on fixed-wing TSD pages. The heading-up map reuses CNO-EVIL's terrain sprite, projection, contacts, compass and sensor effects. The active map supplies both dimensions, including the 2:1 Ignus Archipelago. `PortalMFDTsdTerrain` controls the terrain layer. The lower corners reuse the native target card's identification, bearing and range; VC is horizontal closure when a live located track supplies velocity. Rotorcraft retain their hover instruments and gain a wider terrain viewport. Set `WideTSD = false` to restore the previous layout.

TSD and cockpit RWR share the same missile warning dimensions on each display. Wide panels reserve up to 160 page units for the warning and keep the counters outside its sloped edges.

Cockpit TSD and RWR missile warnings fill the sloped frame through both flash phases. The enhanced cockpit RWR retains the green brackets between warnings when frames are enabled.

Moving missile rings on the cockpit and Q-4D displays reuse the same 31 points for each 30-segment circle. The same optimization applies to small circular markers on the hover, stores and gauge displays. Partial arcs and large circles retain their existing sampling.

Each enhanced cockpit RWR page builds its rings, clock ticks and crosshair on a separate mesh behind the contacts. Moving symbols and flashing warnings can update without rebuilding this fixed geometry. The page hides the grid when the native scope resumes and removes it when the page is disposed.

Cockpit RWR pages and helicopter stores share one countermeasure reading per display refresh. The extension skips this read when no page requests it. It reuses formatted counts, bearings, signal percentages and countermeasure labels while continuing to sample live readings at 10 Hz.

To reduce flicker, the cockpit and Q-4D give the previous leading visible emitter a four-percentage-point preference in signal strength and other visible emitters two points. This applies only to selection within the same threat level. Bearings, signal readouts and identification use current readings. Guidance still outranks locks, locks outrank searches, and missiles keep their own priority. The HMD ranking is unchanged.

The enhanced cockpit scope considers all valid receiver contacts in priority order until 16 symbols fit. Overlapping emitters leave space for weaker contacts on other bearings. The HMD still evaluates the first 24 candidates and displays up to eight.

[Salvo preview](fleet/rwr-salvo.html): the enhanced cockpit and Q-4D scopes apply the 16-symbol limit after missile grouping. Hidden missiles leave room for contacts from other directions. The preview uses 100 simulated missiles from one direction and one from the opposite direction.

Wide enhanced cockpit RWR pages show separate `SRCH`, `LOCK` and `GUIDE` counts. The center stays reserved for `MISSILE` and the native status badge stays at the right. Compact and helicopter headers retain their previous layouts.

The cockpit and Q-4D count a missile once during the transition from a direct seeker signal to an existing CNO-EVIL warning. An illuminator can confirm a warned missile without providing a separate seeker bearing. Its count is retained without putting a missile symbol on the illuminator. Guidance alone still produces no missile count. Separate missiles on one bearing count individually.

A working receiver with no contacts shows zero counts. A missing, disabled or mismatched receiver shows `RWR OFF` and `--` for unavailable counts. The extension clears its cached contacts and guidance warning on receiver loss. The preview's Receiver menu simulates both states.

[Close pair preview](fleet/rwr-close-pair.html): the enhanced cockpit and Q-4D keep two M symbols even on identical bearings. Overlapping symbols shift along their bearings for clearance. A further missile is hidden if it fits within a 15° sector with two already displayed missiles. Counts include hidden contacts. The cockpit rim ticks within about 9° merge independently. Threat symbols have transparent interiors, with continuous bearing lines underneath. The primary emitter readout retains its permitted ID even when a missile obscures its symbol.

The cockpit RWR uses [01 Open Scope](fleet/rwr-concepts.html) with [04 Bearing Line](fleet/rwr-missiles.html). The previews use simulated signals. The development build reads the existing CNO-EVIL receiver and warning feed. A red circled M connects to a rim tick only when a missile bearing is available. Guidance can trigger the warning banner on its own. Numeric aircraft codes require classification and a located high-tier track. Overlapping contacts yield to missiles, guidance and locks in that order. Counts include hidden symbols.

Set `EnhancedRWR = false` to restore the previous cockpit scope. The standalone Q-4D overlay is independent. See [TESTING.txt](TESTING.txt) for installation, supported aircraft, controls and rollback.

With `CockpitFont` enabled, the four native system indicators use centered, single-line Chakra labels sized to their individual button faces. The game retains control of their states and warning colors.

The vanilla Q-4D Hammerhead has a standalone lower-right Clear Glass RWR (420 px diameter, 36 px inset at 1440p). It follows the local drone in cockpit, chase and orbit views, and hides on the full map. `Q4DRWR = false` disables it. It reads CNO-EVIL's receiver and missile warnings without adding sensors. Signal strength sets radial placement for emitters; this is not a range scale. `RWR OFF` means receiver data is unavailable.

The Q-4D draws continuous lock, guidance and missile lines behind the symbols. Located aircraft with high identification use the same numeric codes as the cockpit when the receiver permits classification. The red banner includes the full detected missile count, including grouped returns. Guidance alone shows `MISSILE` without a number. The VL-49 RWR temporarily replaces `SRC` with `MSL` while missiles are detected.

HMD contact strokes use a one-screen-pixel opacity transition at the edges. At 1440p the hooks and normal rays are 2 pixels wide, with 2.5-pixel critical rays. Low resolutions have a minimum width for readability. Cockpit meshes and game graphics settings are unchanged.

On compact displays such as the KR-67 and CI-22, the TSD keeps heading, airspeed and altitude. The RWR reports searching radars (`SRCH`), hard locks (`LOCK`) and emitters providing missile guidance (`GUIDE`). `TRK` is the sum of locks and guidance. Missile seekers count separately under `MSL`. Rotorcraft keep the hover/cruise indication on the TSD and show `SRCH` on the RWR until a missile warning takes priority.

`CameraRWR` is enabled by default. While the cockpit MISSILE warning is active, a temporary RWR covers the EOTS camera page. It uses the same detected seekers, missile warnings and five-second guidance transition hold as the banner. Search or hard lock alone leaves the camera visible. CNO keeps control of the camera and page selection, including its automatic return when the camera turns off. Select another page normally at any time. Set `CameraRWR = false` to disable this behavior independently.

The [A12 preview](fleet/hmd-redesign.html) shows the selected 30% smaller hooks at radius 385 on a 1440-high reference display. The game projects active physical HUD renderer bounds into screen space at the display refresh rate. Overlapping line sections and intersecting ID labels retain 40% opacity. Labels fade as a unit. The preview uses fixed FS-12 regions.

`HmdContacts = false` disables the overlay independently. Up means aircraft forward, including when looking sideways. The overlay displays up to eight separated bearings from the local receiver. It prioritizes guidance and hard locks; closely spaced returns can share a direction, in which case only the higher priority contact is shown. Check the RWR for the full picture.

When CNO permits classification and the local faction has a located, high-identification track, aircraft use designation numbers such as `12` for FS-12. Otherwise a class label or `U` is shown. Range requires a recent precise track and a known type. The estimate uses the longest nominal anti-air weapon range available to that model in the game data. Actual loadout, weapon availability, altitude and launch conditions may differ. No enemy loadouts or exact enemy transforms are queried.

| Indication | Meaning |
|---|---|
| Gray dot | Unknown range or uncertain boundary |
| Short solid green | Outside estimated reach |
| Medium dashed amber | Inside estimated reach |
| Long solid red | Receiver reports a hard lock |
| Long solid red, symbol flashes at 3 Hz | Receiver reports missile guidance from this emitter. This cannot identify every launch. |

The extension adds no network messages or host-side services. Multiplayer requires a compatible CNO-EVIL session and permission to use these displays. Bearings, identification and warning states depend on the receiver and the data supplied by the session.

The physical HMD keeps one active countermeasure readout. `HmdIcons = false` restores the original artwork. `Runtime/HmdIcons.png` is the transparent 1024×256 canvas exported by `fleet/hmd.html?atlas` in FLARE, CHAFF, ECM, DECOY order.
Run `.\tests\check.ps1` for the offline suite. Build and install with `.\build.ps1 -Install` while the game is closed. Run `.\package.ps1` to check the installed DLL, reflected bindings and embedded artwork, then create the four-file tester ZIP. Four-part development versions go under `bin\`. Both build and package scripts accept `-Game` for a different Steam library and `-Plugins` for a mod installer profile's plugins directory.
Keep `ChakraPetch-SemiBold.ttf` and `chakrapetch-OFL.txt` beside the DLL. The font is distributed under the [SIL Open Font License](fleet/fonts/chakrapetch-OFL.txt). `CockpitFont = false` restores the original lettering.

The DLL embeds `Runtime/Rear.png`. Export the 2560×2400 canvas in `fleet/atlas.html` at device scale 1. The ten views fill two columns of five in `Runtime/Fleet.cs` order; AB-4 uses the native bay diagram and a separate weapon strip.

The UH-90, SAH-46 and VL-49 use `Runtime/Rotor.png`, the transparent 1200×900 canvas from `fleet/rotor-atlas.html`. Preview the layouts in `fleet/rotor.html`. The VL-49 starts with center RWR when the configured center page is RADAR. `Left Ctrl + \` toggles its mirrored outer TSDs between map and stores. `OuterStores` is configurable.

## Historical FS-12 development notes (0.1.x)

Local plugin for Nuclear Option, BepInEx 5 and CNO-EVIL 1.1.9. Reference cockpit: FS-12 (`tacScreen_fighter1`), `PortalMFD` preset.

## Установка и управление

Запустить `.\build.ps1` из PowerShell. Для копирования сборки в игру использовать `.\build.ps1 -Install` при закрытой игре. Для другой библиотеки Steam указать `-Game 'путь к Nuclear Option'`. Сборка использует системный компилятор .NET Framework и ссылки на библиотеки установленной игры.

**Левый Ctrl + F10** в кабине переключает дополнительные слои до конца сеанса. В `BepInEx\config\local.nuclearoption.cnoextensions.cfg` можно изменить сочетание, отключить разделители (`Separators`), нижнюю панель (`Stores`) или весь плагин (`Enabled`). Чтобы удалить плагин, при закрытой игре уберите `BepInEx\plugins\CNO-Extensions\CnoExtensions.dll`.

## Индикация

- TSD: курс, приближённая приборная скорость по плотности воздуха, барометрическая шкала высоты в футах относительно уровня моря, Мах, нормальная перегрузка и максимум за время работы слоя. `END` — оценка оставшегося времени по расходу топлива за интервалы по пять секунд. `BASE` и `ETE` — ближайшая база своей стороны и время по текущей скорости сближения. Высота и скорость сближения цели берутся из доступного контакта TSD. Карточку цели рисует CNO-EVIL.
- RWR: основная угроза по силе сигнала, число источников и сопровождений, относительный пеленг, отметки на 3 и 9 часах. `OTH` объединяет прочие и нераспознанные источники. `PRG` — запущенная программа контрмер CNO-EVIL. `DECOY RDY` означает наличие ловушек. Значения недоступных станций отображаются как `--`.
- Экран вооружения: вид сзади, выбранная станция, боезапас и спрайт из `WeaponInfo.weaponIcon`. Позиции идут слева направо по локальной координате узла. На месте пустой подвески стоит прочерк. При недоступной панели или выборе груза сохраняется исходная индикация.

В версии `0.1.1` плагин скрывает штатные надписи и изображения `WeaponCMStatus` на нижнем экране FS-12 после отрисовки своего слоя. При отключении он восстанавливает только те элементы, которые сам скрыл. Счётчик `native graphics` в журнале показывает, сколько элементов найдено (ожидается 10).

## Проверка в игре

В одиночном вылете на FS-12 выбрать TSD и RWR. Проверить переключение оружия, контрмер, страниц и возврат на исходные страницы. Сравнить экраны с включённым и выключенным слоем. Проверить, что ряд `LSR / RDR / FLA / NAV` остаётся читаемым. В `BepInEx\LogOutput.log` искать `CNO Extensions`, строки `Attached`, `Stores attached`, `physical mounts` и сообщения об ошибках.

`FS12.html` и файлы изображений — отдельный макет с демонстрационными данными. Игра для работы плагина их не читает.
