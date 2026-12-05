"""게임 전체 .skel 전수 해부 → census.jsonl (번들, 이름, 요약).

사용: python -I census.py <번들폴더> <all.jsonl> <출력 census.jsonl>
"""
import collections
import json
import os
import sys
from concurrent.futures import ProcessPoolExecutor, as_completed

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))


def work(path):
    import UnityPy
    from skel38 import parse
    res = []
    env = UnityPy.load(path)
    for obj in env.objects:
        if obj.type.name != "TextAsset":
            continue
        try:
            n = obj.peek_name()
        except Exception:
            continue
        if not n or "skel" not in n.lower():
            continue
        d = obj.read()
        raw = d.m_Script
        b = raw.encode("utf-8", "surrogateescape") if isinstance(raw, str) else bytes(raw)
        rec = {"bundle": os.path.basename(path), "name": n, "bytes": len(b)}
        try:
            sd = parse(b)
            att = collections.Counter()
            weighted = 0
            for sk in sd["skins"]:
                for atts in sk["slots"].values():
                    for a in atts:
                        att[a["type"]] += 1
                        weighted += 1 if a.get("weighted") else 0
            rec.update({
                "ok": sd["_consumed"] == sd["_size"],
                "version": sd["version"], "nonessential": sd["nonessential"],
                "fps": sd.get("fps"), "w": sd["width"], "h": sd["height"],
                "bones": len(sd["bones"]), "slots": len(sd["slots"]),
                "ik": len(sd["ik"]), "transform": len(sd["transform"]), "path": len(sd["path"]),
                "skins": [s["name"] for s in sd["skins"]],
                "events": [e["name"] for e in sd["events"]],
                "event_audio": [e["audio"] for e in sd["events"] if e["audio"]],
                "anims": [(a["name"], a["duration"]) for a in sd["animations"]],
                "anim_events": sorted({ev[1] for a in sd["animations"] for ev in a["events"]}),
                "att": dict(att), "weighted": weighted,
                "blend": dict(collections.Counter(s["blend"] for s in sd["slots"])),
                "darkSlots": sum(1 for s in sd["slots"] if s["dark"]),
                "drawOrderAnims": sum(1 for a in sd["animations"] if a["drawOrder"]),
                "deformAnims": sum(1 for a in sd["animations"] if a["deform"]),
                "twoColorTl": sum(1 for a in sd["animations"] for k in a["slots"].values() for x in k if x.startswith("twoColor")),
                "root": sd["bones"][0]["name"] if sd["bones"] else None,
                "boneNames": [bn["name"] for bn in sd["bones"]],
                "slotNames": [s["name"] for s in sd["slots"]],
            })
        except Exception as e:
            rec.update({"ok": False, "err": f"{type(e).__name__}: {e}"[:200]})
        res.append(rec)
    return res


def main():
    src, alljs, dst = sys.argv[1:4]
    bundles = set()
    for line in open(alljs, encoding="utf-8"):
        r = json.loads(line)
        if r["skel_text"]:
            bundles.add(r["bundle"])
    paths = []
    for dp, _, fns in os.walk(src):
        for fn in fns:
            if fn in bundles:
                paths.append(os.path.join(dp, fn))
    with open(dst, "w", encoding="utf-8") as fo, ProcessPoolExecutor(10) as ex:
        for fu in as_completed([ex.submit(work, p) for p in paths]):
            for rec in fu.result():
                fo.write(json.dumps(rec, ensure_ascii=False) + "\n")
    print("bundles", len(paths))


if __name__ == "__main__":
    main()
