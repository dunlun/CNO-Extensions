"""Generate optional runway test data with UnityPy, without running the game.

python -B tests/RunwayExamples.py <NuclearOption_Data>
Only static scene runway geometry and sample mission starting teams are used.
The output is ignored by Git and is never read by the plugin.
"""
import json
import math
import struct
import sys
from pathlib import Path

import UnityPy


examples = [(6, "Escalation"), (7, "Terminal Control"), (8, "Cold Front")]


def xyz(v):
    return v.x, v.y, v.z


def position(t):
    # Apply each local scale, quaternion rotation and translation to the
    # threshold's origin. Project the result onto east / north in metres.
    p = (0, 0, 0)
    while True:
        x, y, z = (a*b for a, b in zip(p, xyz(t.m_LocalScale)))
        q = t.m_LocalRotation
        i, j, k = xyz(q)
        a, b, c = 2*(j*z-k*y), 2*(k*x-i*z), 2*(i*y-j*x)
        tx, ty, tz = xyz(t.m_LocalPosition)
        p = x+q.w*a+j*c-k*b+tx, y+q.w*b+k*a-i*c+ty, z+q.w*c+i*b-j*a+tz
        if not t.m_Father.path_id:
            return p[0], p[2]
        t = t.m_Father.read()


def parse(obj, ownership):
    # Serialized Airbase in Steam build 27635720. Verify the scene structure
    # before relying on coordinates; mission-created fields are excluded.
    data = obj.get_raw_data()
    offset = 52

    def consume(fmt):
        nonlocal offset
        ret = struct.unpack_from('<'+fmt, data, offset)
        offset += struct.calcsize('<'+fmt)
        return ret

    def count():
        n, = consume('i')
        if not 0 <= n < 1000:
            raise ValueError("Airbase format changed")
        return n

    def string():
        n = count()
        return consume(str((n+3)//4*4)+'s')[0][:n].decode()

    def point():
        file, ident = consume('iq')
        ref = obj.assets_file.objects[ident]
        if file or ref.type.name != 'Transform':
            raise ValueError("Unexpected runway transform")
        return position(ref.read())

    _, key, label = string(), string(), string()
    consume('2i8f')  # capture settings and positions
    string()  # tower
    if consume('4i') != (0, 0, 0, 0):
        raise ValueError(f"{label}: unexpected custom airfield data")
    consume('24x')  # selection and camera
    center = point()
    consume(str(12*count())+'x')  # service points
    strips = []
    for _ in range(count()):
        string()
        a, b = point(), point()
        for _ in range(2):  # entry and exit transforms
            consume(str(12*count())+'x')
        reverse, takeoff, landing, arrestor, ski, multi, width = consume('6if')
        consume('36x')  # rigidbody and two light renderers
        if (not all(v in (0, 1) for v in (reverse, takeoff, landing, arrestor, ski, multi))
                or not 1 < width < 400 or not 30 < math.dist(a, b) < 8000
                or max(math.dist(a, center), math.dist(b, center)) >= 8000):
            raise ValueError(f"{label}: check the runway layout")
        if takeoff or landing:
            strips.append([*[round(p, 1) for p in (*a, *b)], width, reverse, landing, takeoff])
    saved = ownership.get(key)
    if not saved or saved["Disabled"]:
        return None
    # Check the sample mission and the scene use the same coordinate system.
    location = saved["Center"]
    if math.dist(center, (location["x"], location["z"])) > 100:
        raise ValueError(f"{label}: unexpected map coordinates")
    return {"name": label, "owner": saved["faction"], "strips": strips}


def extract(root, level, title, ownership):
    env = UnityPy.load(str(root/f"level{level}"))
    bases = []
    for obj in env.objects:
        if obj.type.name != "MonoBehaviour":
            continue
        script = obj.read(check_read=False).m_Script
        if script.path_id and script.read().m_ClassName == "Airbase":
            base = parse(obj, ownership)
            if base and base["strips"]:
                bases.append(base)
    print(title, len(bases), "fixed airfields,", sum(len(b["strips"]) for b in bases), "runways")
    return sorted(bases, key=lambda b: b["name"])


def main(root):
    missions = {}
    env = UnityPy.load(str(root/"resources.assets"))
    titles = {title for _, title in examples}
    for obj in env.objects:
        if obj.type.name != "TextAsset" or obj.peek_name() not in titles:
            continue
        text = obj.read().m_Script
        if text.lstrip().startswith("{"):
            mission = json.loads(text)
            if "airbases" in mission:
                missions[obj.peek_name()] = {b["UniqueName"]: b for b in mission["airbases"]}
    maps = [extract(root, i, title, missions[title]) for i, title in examples]
    if [len(bases) for bases in maps] != [8, 9, 16]:
        raise ValueError("Check airfield references against the installed game")
    dest = Path(__file__).resolve().parents[1]/"bin/runways-local.json"
    dest.parent.mkdir(exist_ok=True)
    dest.write_text(json.dumps(maps, separators=(',', ':'))+"\n", encoding="utf-8")


if __name__ == "__main__":
    main(Path(sys.argv[1]))
