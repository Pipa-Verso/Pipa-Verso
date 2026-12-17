import sys, base, numpy as np; base.carregar(sys.argv[1]); from base import *
for cx, cz, r in [(180,188,15),(180,70,15),(562,188,15)]:
    print("== rotatória", cx, cz)
    for tid, t in TR.items():
        if t["stripped"]: continue
        p = mundo(tid)[0]
        if np.hypot(p[0]-cx, p[2]-cz) < r-1 and t["go"] in MF and ativo_hier(tid):
            print("   ", caminho(tid), tuple(round(float(x),1) for x in p))
