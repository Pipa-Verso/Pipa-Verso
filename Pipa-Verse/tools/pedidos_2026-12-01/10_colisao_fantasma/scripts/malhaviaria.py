import sys, base; base.carregar(sys.argv[1]); from base import *
for gid, g in GO.items():
    tid = GO2TR.get(gid)
    if not tid: continue
    cam = caminho(tid)
    if "/MalhaViaria/" not in cam or cam.count("/") > 2: continue
    cols = [c for c in COL if c["go"] == gid]
    print(cam, "| ativo", ativo_hier(tid), "| MR", MR.get(gid), "| V", nome_malha(MF.get(gid)))
    for c in cols: print("     COL", c["cls"], "en", c["en"], "trig", c["trig"], nome_malha(c.get("mesh")) if c["cls"]=="64" else (c.get("center"), c.get("size")))
