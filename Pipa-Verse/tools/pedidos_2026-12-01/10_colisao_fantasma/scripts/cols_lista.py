import sys, base, numpy as np; base.carregar(sys.argv[1]); from base import *
cx, cz, r = float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4])
for c in COL:
    tid = GO2TR.get(c["go"])
    if not tid: print("  (sem transform)", c["cls"]); continue
    p = mundo(tid)[0]; d = np.hypot(p[0]-cx, p[2]-cz)
    if d > r: continue
    print("  %5.1f m | %s | cls %s en %s trig %s ativo %s | MF %s MR %s | %s" % (d, caminho(tid), c["cls"], c["en"], c["trig"], ativo_hier(tid), MF.get(c["go"]) is not None, MR.get(c["go"]), nome_malha(c.get("mesh")) if c["cls"]=="64" else (c.get("center"), c.get("size"))))
