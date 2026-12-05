import UnityPy, glob, os, collections, json, sys, tempfile

UnityPy.config.FALLBACK_UNITY_VERSION = "2019.4.41f1"
D = sys.argv[1] if len(sys.argv) > 1 else os.environ.get(
    "MUSE_DASH_AA_DIR",
    r"H:\muse dash hwa\MuseDash_Data\StreamingAssets\aa\StandaloneWindows64",
)
if not os.path.isdir(D):
    sys.stderr.write(f"[ERROR] Addressables 폴더가 없습니다: {D}\n")
    sys.exit(1)

bundles = sorted(glob.glob(os.path.join(D, "gamescene_*_assets_all_*.bundle")))
if not bundles:
    sys.stderr.write(f"[ERROR] gamescene 번들을 찾지 못했습니다: {D}\n")
    sys.exit(1)

out = {}


def survey(f):
    env = UnityPy.load(f)
    objs = {o.path_id: o for o in env.objects}
    gos = {}
    comps = collections.defaultdict(list)
    for pid, o in objs.items():
        if o.type.name == "GameObject":
            d = o.read()
            gos[pid] = d
            for c in d.m_Component:
                try:
                    comps[pid].append(c.component.path_id)
                except Exception:
                    comps[pid].append(
                        c["component"]["m_PathID"] if isinstance(c, dict) else c[1].path_id
                    )

    father = {}
    goOfTr = {}
    trOfGo = {}
    for pid, o in objs.items():
        if o.type.name in ("Transform", "RectTransform"):
            d = o.read()
            father[pid] = d.m_Father.path_id
            goOfTr[pid] = d.m_GameObject.path_id
            trOfGo[d.m_GameObject.path_id] = pid

    def path(gid):
        parts = []
        t = trOfGo.get(gid)
        seen = set()
        while t and t not in seen:
            seen.add(t)
            gid_t = goOfTr.get(t)
            parts.append(gos[gid_t].m_Name if gid_t in gos else "?")
            t = father.get(t)
            if t == 0:
                break
        return "/".join(reversed(parts))

    def cls(o):
        d = o.read()
        try:
            s = d.m_Script.read()
            return s.m_ClassName
        except Exception:
            return "?mono"

    res = {}
    clips = {}
    for pid, o in objs.items():
        if o.type.name == "AnimationClip":
            d = o.read()
            ppt = len(getattr(d, "m_PPtrCurves", []) or [])
            pos = [c.path for c in (getattr(d, "m_PositionCurves", []) or [])]
            settings = getattr(d, "m_AnimationClipSettings", None)
            stop_time = round(settings.m_StopTime, 2) if settings is not None else None
            loop_time = bool(settings.m_LoopTime) if settings is not None else None
            clips[f"{d.m_Name}#{pid}"] = dict(
                ppt=ppt,
                len=stop_time,
                loop=loop_time,
                pos=len(pos),
                rot=len(getattr(d, "m_RotationCurves", []) or []),
                scale=len(getattr(d, "m_ScaleCurves", []) or []),
                color=len(getattr(d, "m_FloatCurves", []) or []),
            )

    for gid in gos:
        p = path(gid)
        if not p:
            continue
        root = p.split("/")[0]
        r = res.setdefault(
            root,
            dict(
                sprites=0,
                monos=collections.Counter(),
                spine=[],
                animators=0,
                particles=0,
                mesh=0,
                spritenames=collections.Counter(),
                children=set(),
                monoPaths=collections.defaultdict(list),
            ),
        )
        if "/" in p and p.count("/") == 1:
            r["children"].add(p.split("/")[1])
        for cid in comps[gid]:
            o = objs.get(cid)
            if not o:
                continue
            t = o.type.name
            if t == "SpriteRenderer":
                r["sprites"] += 1
                try:
                    sp = o.read().m_Sprite.read().m_Name
                    r["spritenames"][sp] += 1
                except Exception:
                    pass
            elif t == "MonoBehaviour":
                c = cls(o)
                r["monos"][c] += 1
                if len(r["monoPaths"][c]) < 3:
                    r["monoPaths"][c].append(p)
                if c == "SkeletonAnimation":
                    r["spine"].append(p)
            elif t == "Animator":
                r["animators"] += 1
            elif t == "ParticleSystem":
                r["particles"] += 1
            elif t == "MeshRenderer":
                r["mesh"] += 1

    for r in res.values():
        r["nsprites_distinct"] = len(r["spritenames"])
        r["monos"] = dict(r["monos"])
        r["children"] = sorted(r["children"])
        r["spritenames"] = dict(r["spritenames"].most_common(400))
        r["monoPaths"] = dict(r["monoPaths"])
    return res, clips


for f in bundles:
    n = os.path.basename(f).split("_assets_all")[0]
    try:
        res, clips = survey(f)
    except Exception as e:
        print(n, "ERR", e)
        continue
    out[n] = dict(roots=res, clips=clips)
    print(
        n,
        [(k, v["sprites"], len(v["spine"])) for k, v in res.items() if k.lower().startswith("scene")],
        flush=True,
    )

out_path = os.path.join(tempfile.gettempdir(), "_scene_survey.json")
with open(out_path, "w", encoding="utf8") as fp:
    json.dump(out, fp, ensure_ascii=False, indent=1)
print(f"Saved: {out_path}")
