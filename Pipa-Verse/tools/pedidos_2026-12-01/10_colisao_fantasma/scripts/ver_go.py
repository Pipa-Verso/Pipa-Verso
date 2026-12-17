import sys, base; base.carregar(sys.argv[1]); from base import *
alvo = sys.argv[2:]
for gid, g in GO.items():
    tid = GO2TR.get(gid)
    if not tid: continue
    cam = caminho(tid)
    if any(cam.endswith(a) for a in alvo):
        print(cam, "| pos", tuple(round(float(x),3) for x in mundo(tid)[0]), "| ativo", ativo_hier(tid), "| MF", nome_malha(MF.get(gid)), "| MR", MR.get(gid))
        for c in COL:
            if c["go"] == gid: print("   COL", c["cls"], "en", c["en"], nome_malha(c.get("mesh")) if c["cls"]=="64" else (c.get("center"), c.get("size")))
