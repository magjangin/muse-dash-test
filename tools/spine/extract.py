"""번들에서 .skel/.atlas/텍스처를 뽑아 sv-cli가 읽을 수 있는 폴더로 둔다 (읽기 전용).

사용: python -I extract.py <번들폴더> <출력폴더> <번들 접두사> [접두사...]
출력: <출력>/<번들그룹>/<이름>.skel|.atlas|.png
"""
import os
import re
import sys

import UnityPy


def main():
    src, dst, prefixes = sys.argv[1], sys.argv[2], sys.argv[3:]
    for fn in sorted(os.listdir(src)):
        grp = re.sub(r"_[0-9a-f]{32}\.bundle$", "", fn)
        grp = re.sub(r"_assets_all$", "", grp)
        if not any(grp == p for p in prefixes):
            continue
        out = os.path.join(dst, grp)
        os.makedirs(out, exist_ok=True)
        env = UnityPy.load(os.path.join(src, fn))
        n = 0
        for obj in env.objects:
            t = obj.type.name
            if t == "TextAsset":
                d = obj.read()
                name = d.m_Name
                low = name.lower()
                if not (low.endswith(".skel") or low.endswith(".atlas") or low.endswith(".json")):
                    continue
                raw = d.m_Script
                data = raw.encode("utf-8", "surrogateescape") if isinstance(raw, str) else bytes(raw)
                with open(os.path.join(out, name), "wb") as f:
                    f.write(data)
                n += 1
            elif t == "Texture2D":
                d = obj.read()
                if not d.m_Name:  # 이름 없는 폰트 텍스처 등은 건너뜀
                    continue
                try:
                    d.image.save(os.path.join(out, d.m_Name + ".png"))
                    n += 1
                except Exception as e:
                    print("텍스처 건너뜀(번들 밖 데이터 등):", d.m_Name, type(e).__name__)
        print(grp, n, "files")


if __name__ == "__main__":
    main()
