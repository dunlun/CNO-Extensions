"""Read-only stores and status glass checks using the installed resources.assets."""
import math
import re
import struct
import sys
from pathlib import Path

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler
from FleetAssets import profiles, strings, require
from CockpitGlass import glass_contains, screens
from AlkyonStrip import verify as check_alkyon


class Rect:
    """Unity RectTransform corners in the 1024 x 512 cockpit canvas."""
    def __init__(self, t=None, parent=None):
        if t is None:
            self.w, self.h, self.pos, self.dx, self.dy = 1024, 512, 0j, 1, 1j
            return
        a, b, d, p = t.m_AnchorMin, t.m_AnchorMax, t.m_SizeDelta, t.m_Pivot
        self.w = parent.w*(b.x-a.x)+d.x
        self.h = parent.h*(b.y-a.y)+d.y
        s, q, offset = t.m_LocalScale, t.m_LocalRotation, t.m_AnchoredPosition
        rot = complex(q.w, q.z)**2
        self.dx = parent.vector(rot*s.x)
        self.dy = parent.vector(rot*s.y*1j)
        pivot = complex((a.x+(b.x-a.x)*p.x)*parent.w+offset.x,
                        (a.y+(b.y-a.y)*p.y)*parent.h+offset.y)
        self.pos = parent.pos+parent.vector(pivot)-self.vector(complex(p.x*self.w, p.y*self.h))

    def vector(self, z):
        return self.dx*z.real + self.dy*z.imag

    def inset(self, left=0, bottom=0, right=0, top=0):
        self.pos += self.vector(complex(left, bottom))
        self.w -= left+right
        self.h -= bottom+top

    def points(self):
        return [self.pos+self.vector(complex(x, y)) for x in (0, self.w) for y in (0, self.h)]

    def bounds(self):
        points = self.points()
        return tuple(op([f(z) for z in points]) for op in (min, max)
                     for f in (lambda z: z.real, lambda z: z.imag))


def vertical(t, parent):
    # Unity's layout pass sets these initially zero-width children. The vanilla
    # status groups force-expand both axes and keep the two authored heights.
    for part in t.m_GameObject.read().m_Component:
        if part.component.type.name != "MonoBehaviour":
            continue
        data = part.component.deref()
        if data.read(check_read=False).m_Script.read().m_ClassName != "VerticalLayoutGroup":
            continue
        l, r, top, bottom, align, spacing, *flags = struct.unpack("<5if7i", data.get_raw_data()[32:])
        require(flags[:2] == [1, 1] and not any(flags[3:]) and align in (1, 4), "Status layout changed")
        items = [child.read() for child in t.m_Children]
        require([c.m_GameObject.read().m_Name for c in items] == ["WeaponCMStatus", "SystemIcons"],
                "Unexpected status children")
        extra = max(0, parent.h-top-bottom-spacing-sum(c.m_SizeDelta.y for c in items))/2
        result = {}
        for child in items:
            rect = Rect(child, parent)
            if flags[2]:
                rect.w = parent.w-l-r
            x = l+(parent.w-l-r-rect.w)/2
            y = parent.h-top-rect.h-extra*(align//3)/2
            rect.pos = parent.pos+parent.vector(complex(x, y))
            result[child.m_GameObject.read().m_Name] = rect
            top += rect.h + spacing + extra
        return result
    return {}


def panels(canvas):
    def children(t, parent, path):
        layout = vertical(t, parent) if path.endswith("StatusPanel/") else {}
        for pointer in t.m_Children:
            child = pointer.read()
            name = child.m_GameObject.read().m_Name
            rect = layout.get(name) or Rect(child, parent)
            if name in ("WeaponCMStatus", "SystemIcons", "WeaponPanel"):
                yield path+name, rect
            if child.m_Children and name not in ("WeaponCMStatus", "SystemIcons", "WeaponPanel"):
                yield from children(child, rect, path+name+"/")
    return dict(children(canvas, Rect(), ""))


def tile(source, name):
    spec = re.search(name+r"Tile\s*=\s*new Rect\(([^)]+)\)", source)
    x, y, w, h = [float(s.strip().rstrip("f")) for s in spec[1].split(",")]
    return x, y, x+w, y+h


def check(plane, name, region, icons, panes):
    x, y, right, top = region
    a, b, c, d = icons
    require(right-x > 60 and top-y > 60, plane+" empty area")
    require(min(c, right)-max(a, x) < .001 or min(d, top)-max(b, y) < .001,
            plane+" overlaps native status buttons")
    if plane == "KR-67":
        # This tile has a rounded contour. Sample the outside edge of each arc.
        points = [(x+(cx+14.65*math.cos(math.radians(t)))*(right-x)/285,
                   top-(cy+14.65*math.sin(math.radians(t)))*(top-y)/148)
                  for cx, cy, start in ((20,20,180),(265,20,270),(265,128,0),(20,128,90))
                  for t in range(start, start+91, 5)]
    else:
        points = [(u, v) for u in (x, right) for v in (y, top)]
    for seat, inside in panes.items():
        for point in points:
            require(inside(point), f"{plane}: {name} outside {seat} glass at {point}")
    print(f"{plane} {name}: ({x:.1f}, {y:.1f}) to ({right:.1f}, {top:.1f}) clear ({', '.join(panes)})")


def main(path):
    runtime = Path(__file__).resolve().parents[1] / "Runtime"
    fleet = (runtime/"Fleet.cs").read_text(encoding="utf-8-sig")
    keys = strings(fleet, "Keys")
    require(len(keys) == 14 and strings(fleet, "Names") == list(profiles), "Fleet changed")
    stores = (runtime/"Stores.cs").read_text(encoding="utf-8-sig")
    rotor = (runtime/"RotorStores.cs").read_text(encoding="utf-8-sig")
    require("GetWorldCorners" not in stores and "BoundsOfReadouts" not in stores,
            "Stores bounds depend on changing readouts")
    require("InverseTransformPoint" not in rotor, "Rotor stores use world space")
    env = UnityPy.load(path)
    roots = {"tacScreen_"+key for key in keys}
    meshes = {v[0] for v in profiles.values()}
    wanted = roots | meshes
    objects = {(o.type.name, o.peek_name()): o for o in env.objects
               if o.type.name in ("GameObject", "Mesh") and o.peek_name() in wanted}
    for (plane, (mesh, _, _, copies)), key in zip(profiles.items(), keys):
        raw = objects["Mesh", mesh].read()
        glass = MeshHandler(raw)
        glass.process()
        root = objects["GameObject", "tacScreen_"+key].read().m_Component[0].component.read()
        canvas = next(t.read() for t in root.m_Children if t.read().m_GameObject.read().m_Name == "Canvas")
        areas = panels(canvas)
        icons = next(rect.bounds() for name, rect in areas.items() if name.endswith("SystemIcons"))
        app = next(rect for name, rect in areas.items() if name.endswith("WeaponCMStatus"))
        area = app.bounds()
        if plane == "AB-4":
            check_alkyon(glass)
            continue
        panes = ({"left": glass_contains(glass, seat=-1), "right": glass_contains(glass, seat=1)}
                 if copies[0] == 2 else {"single": glass_contains(glass)})
        if plane == "VL-49":
            # CNO scales the 300-unit page and compensates for the 1.09 stretch.
            _, (x, y, w, h) = screens[mesh.lower()]
            pad = 2*h/300
            area = (x+pad/1.09, y+pad, x+w-pad/1.09, y+h-pad)
        elif plane == "UH-90":
            check(plane, "diagram", areas["LeftPanel/WeaponPanel"].bounds(), icons, panes)
            require("uh?160:360,uh?1:0" in rotor, "Recheck the UH-90 readout inset")
            app.inset(bottom=1)
            area = app.bounds()
        elif plane == "FS-12":
            area = tile(stores, "Revoker")
        elif plane == "FS-20":
            area = tile(stores, "Vortex")
        elif plane == "KR-67":
            area = tile(stores, "Kr")
        elif plane == "T/A-30":
            require("bounds.xMin+=3;bounds.xMax-=3;bounds.yMax-=3;" in stores,
                    "Recheck the Compass glass inset")
            app.inset(left=3, right=3, top=3)
            area = app.bounds()
        elif plane == "C-75":
            require("bounds.xMin+=2;" in stores, "Recheck the Mercator left edge")
            edge = (area[0], (area[1]+area[3])/2)
            require(panes["left"](edge) and not panes["right"](edge), "C-75 seat mismatch changed")
            app.inset(left=2)
            area = app.bounds()
        elif plane == "A-19":
            # The archived 0.14.0.3 readout-based width crossed the bezel.
            rows = [v*512 for u, v in glass.m_UV0 if 628 <= u*1024 <= 820 and v*512 < 149]
            require(app.w*abs(app.dx) < max(rows)-min(rows) < 160.57*abs(app.dx),
                    "Recheck the A-19 width against the archived flight")
        check(plane, "stores", area, icons, panes)


if __name__ == "__main__":
    main(sys.argv[1])
