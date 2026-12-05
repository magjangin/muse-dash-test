"""번들 안 SpineActionController.actionData(키 → 애니메이션 목록) 덤프. 사용: python -I actiondata.py <번들> [go필터]"""
import sys, json, UnityPy
env = UnityPy.load(sys.argv[1]); flt = sys.argv[2] if len(sys.argv) > 2 else None
for obj in env.objects:
    if obj.type.name != "MonoBehaviour": continue
    d = obj.read(check_read=False)
    try: sc = d.m_Script.read().m_Name
    except Exception: continue
    if sc != "SpineActionController": continue
    go = d.m_GameObject.read().m_Name
    if flt and flt not in go: continue
    t = obj.read_typetree()
    print("##", go, "actionMode", t.get("actionMode"), "keys", [k for k in t if k not in ("m_GameObject","m_Script","m_Enabled","m_Name","m_EditorHideFlags","m_EditorClassIdentifier")])
    for a in t.get("actionData", []):
        print(f"   {a['name']!r:28} -> {a.get('actionIdx')} prot={a.get('protectLevel')} rand={a.get('isRandomSequence')} endLoop={a.get('isEndLoop')} ev={a.get('actionEventIdx')}")
    fv = t.get("m_FeverActionData") or []
    if fv: print("   fever:", [(a['name'], a.get('actionIdx')) for a in fv])
