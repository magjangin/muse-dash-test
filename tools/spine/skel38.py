"""Spine 3.8.x 바이너리(.skel) 구조 해부기 (spine-csharp 3.8 SkeletonBinary 순서 그대로).

사용: python -I skel38.py <file.skel> [--json]
끝까지 정확히 읽혔는지(consumed == size)로 파싱 정확도를 검증한다.
"""
import json
import struct
import sys

ATT_TYPES = ["region", "boundingbox", "mesh", "linkedmesh", "path", "point", "clipping"]
TRANSFORM_MODES = ["normal", "onlyTranslation", "noRotationOrReflection", "noScale", "noScaleOrReflection"]
BLEND = ["normal", "additive", "multiply", "screen"]


class R:
    def __init__(self, b):
        self.b = b
        self.p = 0
        self.strings = []

    def byte(self):
        v = self.b[self.p]
        self.p += 1
        return v

    def sbyte(self):
        v = self.byte()
        return v - 256 if v > 127 else v

    def boolean(self):
        return self.byte() != 0

    def int32(self):
        v = struct.unpack_from(">i", self.b, self.p)[0]
        self.p += 4
        return v

    def varint(self, positive=True):
        b = self.byte()
        r = b & 0x7F
        if b & 0x80:
            b = self.byte(); r |= (b & 0x7F) << 7
            if b & 0x80:
                b = self.byte(); r |= (b & 0x7F) << 14
                if b & 0x80:
                    b = self.byte(); r |= (b & 0x7F) << 21
                    if b & 0x80:
                        b = self.byte(); r |= (b & 0x7F) << 28
        r &= 0xFFFFFFFF
        if positive:
            return r
        r = (r >> 1) ^ -(r & 1)
        return r

    def f32(self):
        v = struct.unpack_from(">f", self.b, self.p)[0]
        self.p += 4
        return v

    def string(self):
        n = self.varint()
        if n == 0:
            return None
        if n == 1:
            return ""
        n -= 1
        s = self.b[self.p:self.p + n].decode("utf-8", "replace")
        self.p += n
        return s

    def sref(self):
        i = self.varint()
        return None if i == 0 else self.strings[i - 1]


def read_vertices(r, count):
    if not r.boolean():
        r.p += 8 * count  # x,y float * count
        return False
    for _ in range(count):
        bc = r.varint()
        for _ in range(bc):
            r.varint(); r.p += 12
    return True


def read_attachment(r, slot, key, nonessential):
    name = r.sref() or key
    t = r.byte()
    tn = ATT_TYPES[t]
    info = {"name": key, "type": tn}
    if name != key:
        info["realName"] = name
    if t == 0:  # region
        info["path"] = r.sref()
        rot, x, y, sx, sy, w, h = (r.f32() for _ in range(7))
        r.int32()
        info.update(w=round(w, 1), h=round(h, 1))
    elif t == 1:
        vc = r.varint(); read_vertices(r, vc)
        if nonessential: r.int32()
    elif t == 2:  # mesh
        info["path"] = r.sref()
        r.int32()
        vc = r.varint()
        r.p += 4 * vc * 2  # uvs
        tn_ = r.varint(); r.p += 2 * tn_  # triangles (short)
        info["weighted"] = read_vertices(r, vc)
        info["verts"] = vc
        r.varint()  # hull
        if nonessential:
            en = r.varint(); r.p += 2 * en
            r.f32(); r.f32()
    elif t == 3:  # linked mesh
        info["path"] = r.sref()
        r.int32()
        info["skin"] = r.sref()
        info["parent"] = r.sref()
        r.boolean()
        if nonessential:
            r.f32(); r.f32()
    elif t == 4:  # path
        r.boolean(); r.boolean()
        vc = r.varint(); read_vertices(r, vc)
        r.p += 4 * (vc // 3)
        if nonessential: r.int32()
    elif t == 5:  # point
        r.f32(); r.f32(); r.f32()
        if nonessential: r.int32()
    elif t == 6:  # clipping
        info["endSlot"] = r.varint()
        vc = r.varint(); read_vertices(r, vc)
        if nonessential: r.int32()
    return info


def read_skin(r, default, nonessential):
    skin = {"bones": [], "constraints": 0, "slots": {}}
    if default:
        sc = r.varint()
        if sc == 0:
            return None
        skin["name"] = "default"
    else:
        skin["name"] = r.sref()
        skin["bones"] = [r.varint() for _ in range(r.varint())]
        for _ in range(3):
            n = r.varint()
            for _ in range(n):
                r.varint()
            skin["constraints"] += n
        sc = r.varint()
    for _ in range(sc):
        si = r.varint()
        atts = []
        for _ in range(r.varint()):
            key = r.sref()
            atts.append(read_attachment(r, si, key, nonessential))
        skin["slots"][si] = atts
    return skin


def read_curve(r):
    c = r.byte()
    if c == 2:
        r.p += 16
    return c


def read_animation(r, name, sd):
    a = {"name": name, "slots": {}, "bones": {}, "ik": 0, "transform": 0, "path": 0,
         "deform": [], "drawOrder": 0, "events": []}
    dur = 0.0

    def t(v):
        nonlocal dur
        if v > dur:
            dur = v

    for _ in range(r.varint()):  # slot timelines
        si = r.varint()
        kinds = []
        for _ in range(r.varint()):
            tt = r.byte(); fc = r.varint()
            kinds.append(["attachment", "color", "twoColor"][tt] + f"x{fc}")
            for fi in range(fc):
                if tt == 0:
                    t(r.f32()); r.sref()
                elif tt == 1:
                    t(r.f32()); r.int32()
                    if fi < fc - 1: read_curve(r)
                elif tt == 2:
                    t(r.f32()); r.int32(); r.int32()
                    if fi < fc - 1: read_curve(r)
                else:
                    raise ValueError(f"slot timeline {tt}")
        a["slots"][sd["slots"][si]["name"]] = kinds
    for _ in range(r.varint()):  # bone timelines
        bi = r.varint()
        kinds = []
        for _ in range(r.varint()):
            tt = r.byte(); fc = r.varint()
            kinds.append(["rotate", "translate", "scale", "shear"][tt] + f"x{fc}")
            for fi in range(fc):
                t(r.f32()); r.f32()
                if tt != 0: r.f32()
                if fi < fc - 1: read_curve(r)
        a["bones"][sd["bones"][bi]["name"]] = kinds
    for _ in range(r.varint()):  # ik
        r.varint(); fc = r.varint(); a["ik"] += 1
        for fi in range(fc):
            t(r.f32()); r.f32(); r.f32(); r.sbyte(); r.boolean(); r.boolean()
            if fi < fc - 1: read_curve(r)
    for _ in range(r.varint()):  # transform
        r.varint(); fc = r.varint(); a["transform"] += 1
        for fi in range(fc):
            t(r.f32()); r.p += 16
            if fi < fc - 1: read_curve(r)
    for _ in range(r.varint()):  # path
        r.varint()
        for _ in range(r.varint()):
            tt = r.sbyte(); fc = r.varint(); a["path"] += 1
            for fi in range(fc):
                t(r.f32()); r.f32()
                if tt == 2: r.f32()
                if fi < fc - 1: read_curve(r)
    for _ in range(r.varint()):  # deform
        ski = r.varint()
        for _ in range(r.varint()):
            si = r.varint()
            for _ in range(r.varint()):
                an = r.sref(); fc = r.varint()
                a["deform"].append(f"{sd['skins'][ski]['name']}/{sd['slots'][si]['name']}/{an}")
                for fi in range(fc):
                    t(r.f32())
                    end = r.varint()
                    if end:
                        r.varint(); r.p += 4 * end
                    if fi < fc - 1: read_curve(r)
    dc = r.varint()  # draw order
    a["drawOrder"] = dc
    for _ in range(dc):
        t(r.f32())
        for _ in range(r.varint()):
            r.varint(); r.varint()
    ec = r.varint()  # events
    for _ in range(ec):
        tm = r.f32(); t(tm)
        ed = sd["events"][r.varint()]
        r.varint(False); r.f32()
        s = r.string() if r.boolean() else ed["string"]
        if ed["audio"] is not None:
            r.f32(); r.f32()
        a["events"].append((round(tm, 4), ed["name"], s))
    a["duration"] = round(dur, 4)
    return a


def parse(b):
    r = R(b)
    sd = {"hash": r.string(), "version": r.string()}
    sd["x"], sd["y"], sd["width"], sd["height"] = (round(r.f32(), 2) for _ in range(4))
    ne = r.boolean()
    sd["nonessential"] = ne
    if ne:
        sd["fps"] = r.f32(); sd["images"] = r.string(); sd["audio"] = r.string()
    r.strings = [r.string() for _ in range(r.varint())]
    sd["stringTable"] = len(r.strings)
    bones = []
    for i in range(r.varint()):
        nm = r.string()
        parent = None if i == 0 else r.varint()
        rot, x, y, sx, sy, shx, shy, ln = (r.f32() for _ in range(8))
        tm = r.varint(); sk = r.boolean()
        if ne: r.int32()
        bones.append({"name": nm, "parent": parent, "x": round(x, 2), "y": round(y, 2), "rot": round(rot, 1),
                      "sx": round(sx, 3), "sy": round(sy, 3), "mode": TRANSFORM_MODES[tm], "skinRequired": sk})
    sd["bones"] = bones
    slots = []
    for _ in range(r.varint()):
        nm = r.string(); bi = r.varint(); col = r.int32(); dark = r.int32()
        att = r.sref(); bl = r.varint()
        slots.append({"name": nm, "bone": bi, "attachment": att, "blend": BLEND[bl],
                      "color": f"{col & 0xFFFFFFFF:08x}", "dark": dark != -1})
    sd["slots"] = slots
    iks = []
    for _ in range(r.varint()):
        nm = r.string(); r.varint(); r.boolean()
        bs = [r.varint() for _ in range(r.varint())]
        tg = r.varint(); r.f32(); r.f32(); r.sbyte(); r.boolean(); r.boolean(); r.boolean()
        iks.append({"name": nm, "bones": bs, "target": tg})
    sd["ik"] = iks
    tcs = []
    for _ in range(r.varint()):
        nm = r.string(); r.varint(); r.boolean()
        bs = [r.varint() for _ in range(r.varint())]
        tg = r.varint(); r.boolean(); r.boolean(); r.p += 4 * 10
        tcs.append({"name": nm, "bones": bs, "target": tg})
    sd["transform"] = tcs
    pcs = []
    for _ in range(r.varint()):
        nm = r.string(); r.varint(); r.boolean()
        bs = [r.varint() for _ in range(r.varint())]
        tg = r.varint(); r.varint(); r.varint(); r.varint(); r.p += 4 * 5
        pcs.append({"name": nm, "bones": bs, "target": tg})
    sd["path"] = pcs
    skins = []
    ds = read_skin(r, True, ne)
    if ds:
        skins.append(ds)
    for _ in range(r.varint()):
        skins.append(read_skin(r, False, ne))
    sd["skins"] = skins
    evs = []
    for _ in range(r.varint()):
        nm = r.sref(); iv = r.varint(False); fv = r.f32(); sv = r.string(); au = r.string()
        if au is not None:
            r.f32(); r.f32()
        evs.append({"name": nm, "int": iv, "float": fv, "string": sv, "audio": au})
    sd["events"] = evs
    anims = []
    for _ in range(r.varint()):
        anims.append(read_animation(r, r.string(), sd))
    sd["animations"] = anims
    sd["_consumed"] = r.p
    sd["_size"] = len(b)
    return sd


def summary(sd):
    out = []
    ok = "OK" if sd["_consumed"] == sd["_size"] else f"MISMATCH {sd['_consumed']}/{sd['_size']}"
    out.append(f"version={sd['version']} size={sd['width']}x{sd['height']} nonessential={sd['nonessential']} parse={ok}")
    out.append(f"bones={len(sd['bones'])} slots={len(sd['slots'])} ik={len(sd['ik'])} transform={len(sd['transform'])} path={len(sd['path'])} skins={[s['name'] for s in sd['skins']]} events={[e['name'] for e in sd['events']]} anims={len(sd['animations'])}")
    return "\n".join(out)


if __name__ == "__main__":
    data = open(sys.argv[1], "rb").read()
    sd = parse(data)
    if "--json" in sys.argv:
        print(json.dumps(sd, ensure_ascii=False, indent=1, default=str))
    else:
        print(summary(sd))
