"""Optional read-only preflight: python CockpitGlass.py <resources.assets>.

Requires UnityPy. Screen rectangles are from CNO-EVIL 1.1.9, in atlas pixels.
No game assets are exported.
"""
import math
from pathlib import Path
import re
import sys
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler


screens = {
    "sfb_tacscreen": ("SFB-81", (0, 144, 588, 368)),
    "cargojet1_tacscreen": ("C-75", (0, 146, 512, 366)),
    "fastbomber1_tacscreen": ("AB-4", (3, 146, 583, 342)),
    "quadvtol1_tacscreen": ("VL-49", (1, 142, 509, 368)),
}


def require(ok, message):
    if not ok:
        raise ValueError(message)


def check_transform(obj):
    # SplitGlass uses aircraft-relative X. Confirm local X is equivalent.
    t = obj.m_Component[0].component.read()
    while t.m_Father.path_id:
        q = t.m_LocalRotation
        require(abs(t.m_LocalPosition.x) + abs(t.m_LocalScale.x - 1)
                + abs(q.y) + abs(q.z) < 1e-6, "Recheck aircraft X transform")
        t = t.m_Father.read()


def check_screen(mesh, rect, sides):
    x, y, w, h = rect
    u, v, width, height = x / 1024, y / 512, w / 1024, h / 512
    areas = {side: 0.0 for side in sides}
    counts = dict.fromkeys(sides, 0)
    for tri in mesh.get_triangles()[0]:
        uv = [mesh.m_UV0[i] for i in tri]
        if not all(u-.012 <= a < u+width+.012 and v-.012 <= b < v+height+.012
                   for a, b in uv):
            continue
        (a, b), (c, d), (e, f) = uv
        area = abs((c-a)*(f-b) - (d-b)*(e-a)) / 2
        center = sum(mesh.m_Vertices[i][0] for i in tri) / 3
        side = ("right" if center > .03 else "left" if center < -.03 else None)
        if "center" in sides:
            side = "center"
        require(side in sides, "Unexpected glass across aircraft centerline")
        areas[side] += area / (width * height)
        counts[side] += 1
    for side, ratio in areas.items():
        print(f"  {side}: {counts[side]} triangles, {ratio:.2%} of expected UV area")
        require(abs(ratio-1) < .09, "Glass outside SplitGlass tolerance")


def glass_contains(mesh, min_y=0, seat=0):
    uv = [(u * 1024, v * 512) for u, v in mesh.m_UV0]
    triangles = mesh.get_triangles()[0]
    if seat:
        # Mirrored panels share the texture but may have different UV edges.
        triangles = [tri for tri in triangles
                     if seat * sum(mesh.m_Vertices[i][0] for i in tri) / 3 > .03]

    def side(a, b, point):
        return (b[0]-a[0])*(point[1]-a[1]) - (b[1]-a[1])*(point[0]-a[0])

    def inside(point):
        for tri in triangles:
            a, b, c = (uv[i] for i in tri)
            if abs(side(a, b, c)) < 1e-6 or min(a[1], b[1], c[1]) < min_y:
                continue
            signs = side(a, b, point), side(b, c, point), side(c, a, point)
            if max(signs) <= 0 or min(signs) >= 0:
                return True
        return False
    return inside


def check_prop(mesh):
    # CI-22's prop face is rotated 90 degrees on the atlas.
    inside = glass_contains(mesh, 365)

    for x, y in ((1, 12), (12, 1)):
        for sx in (-1, 1):
            for sy in (-1, 1):
                point = (920 + sx*(110-y)*188/220, 434 + sy*(75-x)*130/150)
                require(inside(point), f"CI-22 PROP border outside glass at {point}")
    print("CI-22: all eight PROP border vertices inside glass")


def check_revoker(env):
    raw = next(o.read() for o in env.objects if o.type.name == "Mesh"
               and o.peek_name() == "fighter1_targetScreen")
    mesh = MeshHandler(raw)
    mesh.process()
    inside = glass_contains(mesh)
    stores = (Path(__file__).resolve().parents[1] / "Runtime/Stores.cs").read_text(encoding="utf-8-sig")
    spec = re.search(r"RevokerTile\s*=\s*new Rect\(([^)]+)\)", stores)
    x, y, w, h = [float(s.strip().rstrip("f")) for s in spec[1].split(",")]
    for a in (x, x+w):
        for b in (y, y+h):
            require(inside((a, b)), f"FS-12 weapons outside glass: {a}, {b}")
    u = [a*1024 for a, b in mesh.m_UV0 if a*1024 > 700 and b*512 < 150]
    require(abs((max(u)+min(u))/2 - (x+w/2)) < .1, "FS-12 horizontal centering")
    v = mesh.m_Vertices
    scale_x = math.dist(v[9], v[17])/(max(u)-min(u))
    scale_y = math.dist(v[12], v[13])/((mesh.m_UV0[13][1]-mesh.m_UV0[12][1])*512)
    error = abs((w*scale_x)/(h*scale_y)*148/285-1)
    require(error < .002, "FS-12 rear projection stretched")

    def child(t, name):
        return next(c.read() for c in t.m_Children if c.read().m_GameObject.read().m_Name == name)

    obj = next(o.read() for o in env.objects if o.type.name == "GameObject"
               and o.peek_name() == "tacScreen_fighter1")
    canvas = child(obj.m_Component[0].component.read(), "Canvas")
    status = child(canvas, "StatusPanel")
    icons = child(status, "SystemIcons")
    app = child(status, "WeaponCMStatus")
    lower = 512*status.m_AnchorMin.y + status.m_AnchoredPosition.y - status.m_SizeDelta.y*status.m_Pivot.y
    top = lower + icons.m_AnchoredPosition.y + icons.m_SizeDelta.y*(1-icons.m_Pivot.y)*icons.m_LocalScale.y
    require(y > top, "FS-12 weapons cover the native status strip")
    # The same aircraft produced both measurements on consecutive 0.14.0.3 spawns.
    for bottom, height, fits in [(-58.89, 120.03, True), (-86.89, 240.77, False)]:
        old_y = lower + app.m_AnchoredPosition.y + bottom*app.m_LocalScale.y
        old_top = old_y + height*app.m_LocalScale.y
        require((old_y > top and inside((889, old_top))) == fits, "FS-12 clipping fixture changed")
    print(f"FS-12: centered {w:g} x {h:g} tile clears SystemIcons; aspect error {error:.2%}")


def main(path):
    env = UnityPy.load(path)
    check_revoker(env)
    prop = next(o for o in env.objects if o.type.name == "Mesh"
                and o.peek_name() == "COIN_targetScreen")
    panel = MeshHandler(prop.read())
    panel.process()
    check_prop(panel)
    meshes = {o.path_id: o for o in env.objects if o.type.name == "Mesh"
              and (o.peek_name() or "").lower() in screens}
    found = set()
    for obj in env.objects:
        if obj.type.name != "MeshFilter":
            continue
        filt = obj.read()
        if filt.m_Mesh.file_id or filt.m_Mesh.path_id not in meshes:
            continue
        raw = meshes[filt.m_Mesh.path_id].read()
        plane, rect = screens[raw.m_Name.lower()]
        print(plane)
        check_transform(filt.m_GameObject.read())
        mesh = MeshHandler(raw)
        mesh.process()
        require(len(raw.m_SubMeshes) == 1 and len(mesh.m_Vertices) < 65536,
                "Unexpected cockpit mesh layout")
        check_screen(mesh, rect, ("left", "right"))
        if plane == "VL-49":
            check_screen(mesh, (514, 228, 386, 283), ("center",))
        found.add(plane)
    require(len(found) == len(screens), "Missing aircraft glass")


if __name__ == "__main__":
    main(sys.argv[1])
