"""Read-only: python FleetAssets.py <resources.assets> <TacScreenPortalMFD.cs>

Use the installed DLL's `ilspycmd -t CnoEvil.Components.TacScreenPortalMFD`
output for the second file. Requires UnityPy. No game code is executed.
"""
import re
import struct
import sys
from collections import Counter
from pathlib import Path

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from CockpitGlass import require


# Fleet order is significant for gauges, stores, copilot and rotor branches.
# Mesh, airframe, physical HUD, number of glass copies per CNO rectangle.
profiles = {
    "CI-22": ("COIN_targetScreen", "COIN", "COIN", [1]),
    "T/A-30": ("trainer_targetscreen", "trainer", "Trainer", [1]),
    "VT-7": ("VTOLTrainer1_tacscreen", "VTOLTrainer1", "VTOLTrainer1", [1]),
    "A-19": ("CAS1_tacscreen", "CAS1", "Trainer", [1]),
    "FS-12": ("fighter1_targetScreen", "Fighter1", "Fighter1", [1]),
    "FS-20": ("smallFighter1_tacScreen", "SmallFighter1", "SmallFighter1", [1]),
    "KR-67": ("multirole1_tacScreen", "Multirole1", "Multirole1", [1]),
    "EW-25": ("EW1_targetScreen", "EW1", "EW1", [2, 2]),
    "SFB-81": ("sfb_tacscreen", "Darkreach", "SFB", [2]),
    "C-75": ("cargoJet1_tacscreen", "CargoJet1", "CargoJet1", [2]),
    "AB-4": ("fastBomber1_tacscreen", "FastBomber1", "FastBomber1", [2]),
    "UH-90": ("utilityHelo1_tacscreen", "UtilityHelo1", "UtilityHelo1", [2]),
    "SAH-46": ("attackhelo1_tacscreen", "AttackHelo1", "AttackHelo1", [1]),
    "VL-49": ("quadVTOL1_tacscreen", "QuadVTOL1", "QuadVTOL1", [2, 1]),
}


def strings(source, key):
    return re.findall(r'"([^"]+)"', re.search(rf'\b{key}\s*=\s*{{([^}}]+)}}', source)[1])


def components(root):
    names, scripts = set(), Counter()
    stack = [root.read().m_Component[0].component.read()]
    while stack:
        t = stack.pop()
        obj = t.m_GameObject.read()
        names.add(obj.m_Name.lower())
        stack.extend(child.read() for child in t.m_Children)
        for part in obj.m_Component:
            if part.component.type.name == "MonoBehaviour":
                # Only read Unity's common header; game-specific fields follow.
                header = part.component.deref().read(check_read=False)
                if header.m_Script.path_id:
                    scripts[header.m_Script.read().m_ClassName] += 1
    return names, scripts


def layout(portal, key):
    block = portal.split(f'"{key}",', 1)[1].split("},", 1)[0]
    rect = r'Px\((\d+)f, (\d+)f, (\d+)f, (\d+)f\)'
    split = re.findall(r'new PhysicalScreen\(' + rect + r', [\d.]+f, SlotRole\.(\w+)', block)
    if split:
        return [(s[-1], tuple(map(int, s[:4]))) for s in split]
    return [("Left+Right", tuple(map(int, re.search(rect, block).groups())))]


def islands(raw):
    mesh = MeshHandler(raw)
    mesh.process()
    groups = []
    for tri in mesh.get_triangles()[0]:
        group = set(tri)
        for other in groups[:]:
            if group & other:
                group.update(other)
                groups.remove(other)
        groups.append(group)
    for group in groups:
        u, v = zip(*(mesh.m_UV0[i] for i in group))
        yield (min(u)*1024, min(v)*512, max(u)*1024, max(v)*512)


def main(path, source):
    runtime = Path(__file__).resolve().parents[1] / "Runtime"
    fleet = (runtime / "Fleet.cs").read_text(encoding="utf-8-sig")
    stores = (runtime / "Stores.cs").read_text(encoding="utf-8-sig")
    portal = Path(source).read_text(encoding="utf-8-sig")
    keys = strings(fleet, "Keys")
    require(strings(fleet, "Names") == list(profiles) and len(keys) == 14, "Fleet changed")
    env = UnityPy.load(path)
    objects, parameters, definitions = {}, {}, {}
    for obj in env.objects:
        if obj.type.name in ("GameObject", "Mesh"):
            objects.setdefault((obj.type.name, obj.peek_name()), []).append(obj)
        elif obj.type.name == "MonoBehaviour" and obj.peek_name():
            header = obj.read(check_read=False)
            if not header.m_Script.path_id:
                continue
            kind = header.m_Script.read().m_ClassName
            key = header.m_Name.lower()
            if kind == "AircraftParameters":
                parameters[key.removesuffix("parameters").rstrip("_")] = obj.get_raw_data()
            elif kind == "AircraftDefinition":
                definitions[key] = obj.get_raw_data()

    def root(name):
        hits = [obj for obj in objects["GameObject", name]
                if not obj.read().m_Component[0].component.read().m_Father.path_id]
        require(len(hits) == 1, f"Ambiguous root: {name}")
        return components(hits[0])

    def aircraft(plane, name, hud):
        names, apps = root(name)
        require(apps["Aircraft"] == apps["WeaponManager"] == 1, name)
        key = "sfb" if name == "Darkreach" else name.lower()
        # Verify the serialized prefab reference, including the A-19 sharing
        # the trainer's HUD, and look for the exact length-prefixed unit code.
        prefab = hud + "_PhysicalHUDExtras"
        ref = objects["GameObject", prefab][0].path_id
        require(struct.pack("<iq", 0, ref) in parameters[key], f"{plane}: HUD reference")
        definition = definitions[key if key in definitions else plane.lower()]
        code = struct.pack("<i", len(plane)) + plane.encode()
        require(code in definition[32:], f"{plane}: code")
        _, indicators = root(prefab)
        for app in ("PhysicalWeaponIndicator", "PhysicalCounterMeasureIndicator"):
            require(indicators[app] == 1, f"{hud}: missing {app}")
        return names

    total = 0
    for index, (plane, (mesh, body, hud, copies)) in enumerate(profiles.items()):
        key = "tacScreen_" + keys[index]
        names = aircraft(plane, body, hud)
        if plane in ("SFB-81", "C-75"):
            for mount in strings(stores, "Darkreach" if plane == "SFB-81" else "Mercator"):
                require(mount.lower() in names, f"{plane}: missing {mount}")
        _, apps = root(key)
        needed = ["TacScreen", "MFDAppManager", "SystemIcons", "WeaponCMStatus",
                  "BasicFlightInstruments", "EngineTelemetry"]
        if plane == "CI-22":
            needed.append("PropGauge")
        if plane == "EW-25":
            needed.append("NozzleGauge")
        if 8 <= index <= 11:
            needed.append("StatusGauges")
        for app in needed:
            require(apps[app] > 0, f"{plane}: missing {app}")
        regions = layout(portal, key)
        require(len(regions) == len(copies), f"{plane}: slot count")
        tiles = list(islands(objects["Mesh", mesh][0].read()))
        for (role, (x, y, w, h)), expected in zip(regions, copies):
            # CNO leaves small margins on rounded edges, notably EW-25.
            bounds = (x, y, x+w, y+h)
            found = sum(max(abs(a-b) for a,b in zip(tile, bounds)) <= 7 for tile in tiles)
            require(found == expected, f"{plane} {role}: {found} matches, expected {expected}")
            total += found
        print(f"{plane}: {', '.join(r for r,_ in regions)}, glass regions: {sum(copies)}, "
              f"{apps['EngineTelemetry']} telemetry components, stores and HMD OK")
    aircraft("Q-4D", "UCAV1", "UCAV1")
    print(f"14 cockpits, {total} glass regions and Q-4D aircraft/HMD assets passed")


if __name__ == "__main__":
    main(*sys.argv[1:])
