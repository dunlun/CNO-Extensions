# CNO Extensions

**0.3.5 fleet test** — see [TESTING.txt](TESTING.txt) for installation, supported aircraft, controls and rollback.

The physical HMD keeps one active countermeasure readout. `HmdIcons = false` restores the original artwork. `Runtime/HmdIcons.png` is the transparent 1024×256 canvas exported by `fleet/hmd.html?atlas` in FLARE, CHAFF, ECM, DECOY order.
Build and install with `.\build.ps1 -Install` while the game is closed. Run `.\package.ps1` to verify the installed DLL and create the tester ZIP. Both accept `-Game` for a different Steam library.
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
### HMD emitter display convention (preview only)

For an identified aircraft, display the numeric part of its designation (FS-12 → 12, VT-7 → 7). Preserve a class-only or unknown indication if the receiver cannot identify the model. Never infer an exact aircraft type from a generic fighter classification.

The [interactive HMD contact preview](fleet/hmd-contacts.html) uses these bearing lines:

- Non-lethal, outside engagement range: short solid.
- Lethal, inside engagement range: medium dashed.
- Critical, confirmed single-target track (STT) or missile launch: long solid. Flash only the launching emitter symbol rapidly; keep its line steady. STT alone has a steady symbol.

The preview uses simulated states and a 3 Hz flash. For live integration, require evidence of engagement range, lock and launch attribution. Signal strength alone cannot establish weapon reach. Do not treat unknown range as safe or generic tracking as confirmed STT.
