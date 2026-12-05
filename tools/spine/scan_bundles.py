"""Muse Dash 번들 전수 스캔: Spine 관련 객체 인벤토리 (읽기 전용).

사용: python -I scan_bundles.py <MuseDash_Data 폴더> <출력 all.jsonl> [작업자수]
번들마다 한 줄 JSON: {bundle, skel_text, atlas_text, mono:[{script,name,go,fields}], err}
"""
import json
import os
import sys
import time
from concurrent.futures import ProcessPoolExecutor, as_completed

SPINE_SCRIPTS = {
    "SkeletonDataAsset", "SpineAtlasAsset", "AtlasAssetBase",
    "SkeletonAnimation", "SkeletonGraphic", "SkeletonMecanim", "SkeletonRenderer",
    "SkeletonRendererCustomMaterials", "SkeletonGraphicCustomMaterials",
    "BoneFollower", "BoneFollowerGraphic", "SkeletonUtility", "SkeletonUtilityBone",
    "SkeletonRenderSeparator", "SkeletonPartsRenderer", "SkeletonRootMotion",
    "SkeletonSubmeshGraphic", "PointFollower", "SkeletonRagdoll2D",
    "EquipsVisualsComponentExample",
}


def _pptr_name(pptr):
    try:
        if pptr is None or pptr.path_id == 0:
            return None
    except Exception:
        return None
    try:
        o = pptr.deref()
        try:
            return o.peek_name()
        except Exception:
            return o.read().m_Name
    except Exception:
        try:
            ext = pptr.assetsfile.externals[pptr.file_id - 1].path
            return "ext:" + ext.split("/")[-1] + ":" + str(pptr.path_id)
        except Exception:
            return "?"


def scan_one(path):
    import UnityPy  # noqa: 자식 프로세스에서 import
    out = {"bundle": os.path.basename(path), "skel_text": [], "atlas_text": [],
           "json_text": [], "mono": [], "script_counts": {}, "err": None}
    try:
        env = UnityPy.load(path)
        for obj in env.objects:
            t = obj.type.name
            if t == "TextAsset":
                try:
                    n = obj.peek_name()
                except Exception:
                    n = "?"
                ln = (n or "").lower()
                if ln.endswith(".skel") or ln.endswith("skel"):
                    out["skel_text"].append(n)
                elif ln.endswith(".atlas") or "atlas" in ln:
                    out["atlas_text"].append(n)
                elif ln.endswith(".json"):
                    out["json_text"].append(n)
            elif t == "MonoBehaviour":
                try:
                    d = obj.read(check_read=False)
                    script = d.m_Script.read().m_Name if d.m_Script and d.m_Script.path_id else ""
                except Exception:
                    continue
                out["script_counts"][script] = out["script_counts"].get(script, 0) + 1
                if script not in SPINE_SCRIPTS:
                    continue
                rec = {"script": script, "name": getattr(d, "m_Name", ""), "go": None, "fields": {},
                       "cab": obj.assets_file.name, "pid": obj.path_id}
                try:
                    if d.m_GameObject and d.m_GameObject.path_id:
                        rec["go"] = _pptr_name(d.m_GameObject)
                except Exception:
                    pass
                try:
                    tree = obj.read_typetree()
                except Exception as e:  # 타입트리 없음
                    rec["fields"]["_typetree_err"] = str(e)[:120]
                    out["mono"].append(rec)
                    continue
                f = rec["fields"]
                if script == "SkeletonDataAsset":
                    f["scale"] = tree.get("scale")
                    f["defaultMix"] = tree.get("defaultMix")
                    f["skeletonJSON"] = _pptr_name(d.skeletonJSON) if hasattr(d, "skeletonJSON") else None
                    try:
                        f["atlasAssets"] = [_pptr_name(a) for a in d.atlasAssets]
                    except Exception:
                        f["atlasAssets"] = None
                    try:
                        f["controller"] = _pptr_name(d.controller)
                    except Exception:
                        pass
                elif script in ("SpineAtlasAsset", "AtlasAssetBase"):
                    try:
                        f["atlasFile"] = _pptr_name(d.atlasFile)
                    except Exception:
                        pass
                    try:
                        f["materials"] = [_pptr_name(m) for m in d.materials]
                    except Exception:
                        pass
                elif script in ("SkeletonAnimation", "SkeletonGraphic", "SkeletonMecanim", "SkeletonRenderer"):
                    try:
                        f["skeletonDataAsset"] = _pptr_name(d.skeletonDataAsset)
                    except Exception:
                        pass
                    for k in ("initialSkinName", "AnimationName", "_animationName", "startingAnimation",
                              "loop", "startingLoop", "timeScale", "initialFlipX", "freeze",
                              "unscaledTime", "allowMultipleCanvasRenderers", "updateWhenInvisible",
                              "pmaVertexColors", "tintBlack", "zSpacing"):
                        if k in tree:
                            f[k] = tree[k]
                    if script == "SkeletonGraphic":
                        try:
                            f["material"] = _pptr_name(d.m_Material)
                        except Exception:
                            pass
                elif script in ("BoneFollower", "BoneFollowerGraphic"):
                    f["boneName"] = tree.get("boneName")
                out["mono"].append(rec)
    except Exception as e:
        out["err"] = f"{type(e).__name__}: {e}"[:300]
    return out


def main():
    root, dst = sys.argv[1], sys.argv[2]
    workers = int(sys.argv[3]) if len(sys.argv) > 3 else max(1, (os.cpu_count() or 4) - 2)
    files = []
    for dp, _, fns in os.walk(root):
        for fn in fns:
            if fn.endswith(".bundle") or fn.endswith(".assets") or fn in ("level0", "globalgamemanagers"):
                files.append(os.path.join(dp, fn))
    files.sort()
    t0 = time.time()
    done = 0
    with open(dst, "w", encoding="utf-8") as fo, ProcessPoolExecutor(workers) as ex:
        futs = {ex.submit(scan_one, p): p for p in files}
        for fu in as_completed(futs):
            r = fu.result()
            fo.write(json.dumps(r, ensure_ascii=False) + "\n")
            done += 1
            if done % 250 == 0:
                print(f"{done}/{len(files)} {time.time()-t0:.0f}s", flush=True)
    print(f"done {done} files in {time.time()-t0:.0f}s", flush=True)


if __name__ == "__main__":
    main()
