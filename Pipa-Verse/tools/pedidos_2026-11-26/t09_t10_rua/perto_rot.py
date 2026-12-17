import sys, numpy as np
from mundo import *
ROT = [(180,188,24),(562,188,24),(180,70,24),(180,559,20),(562,559,20),(562,-130,20),(-205,188,20),(999,188,20)]
for tid, t in TR.items():
    pass
    wp = mundo(tid)[0]
    for cx, cz, r in ROT:
        d = np.hypot(wp[0]-cx, wp[2]-cz)
        if d < r + 6:
            go = t["go"]; mf = MF.get(go)
            print("%s|%.1f|(%.1f,%.1f,%.1f)|%s|%s|%s" % ((cx,cz), d, *wp, caminho(tid), mf[1] if mf else "-", GO.get(go,{}).get("ativo")))
for pid, p in PI.items():
    # raiz de prefab: achar Transform stripped dele
    pass
