# Mede os colisores-fantasma da build (origem desligada): o que fica ACIMA do chão visível, onde o jogador bate.
import sys, os, re, base, numpy as np, pickle; base.carregar(sys.argv[1]); from base import *
import malha, geo
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
def M3(r, s):
    x,y,z,w = r; R = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    return R*np.array(s)
CH = re.compile(r"(MalhaViaria/|Calcada|Piso|Rua|Praca|Quarteir|Lote|Chao|Asfalto|Canteiro|Ilha|Patamar|Encosto|Quadra)")
TT = []
for gid, mf in MF.items():
    tid = GO2TR.get(gid)
    if not tid or MR.get(gid) != "1" or not ativo_hier(tid) or not mf[1]: continue
    cam = caminho(tid)
    if not cam.startswith("ReeloCityBairros/") or not CH.search(cam) or "Casa" in cam or "Predio" in cam: continue
    pv = G.get(mf[1], "")
    if not pv.endswith(".asset"): continue
    try: m = malha.ler(A+pv, mf[0])
    except Exception: continue
    if m is None or len(m["tri"]) == 0: continue
    P,R,S = mundo(tid); T = (m["pos"] @ M3(R,S).T + np.array(P))[m["tri"]]
    n = np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]); ny = np.abs(n[:,1])/(np.linalg.norm(n,axis=1)+1e-12)
    TT.append(T[(ny > 0.5) & (T[:,:,1].max(1) < 30)])
TT = np.concatenate(TT); g = geo.grade(TT); print("faces de chão:", len(TT)); sys.stdout.flush()
alvos = [l.rstrip("\n").split("\t") for l in open(sys.argv[2], encoding="utf-8")]
caminhos = {a[4]: a for a in alvos}
out = []
for gid, gg in GO.items():
    tid = GO2TR.get(gid)
    if not tid: continue
    cam = caminho(tid)
    if cam not in caminhos: continue
    P,R,S = mundo(tid); M = M3(R,S)
    for c in COL:
        if c["go"] != gid or c["en"] == "0" or c["trig"] == "1": continue
        if c["cls"] == "64" and c.get("mesh") and c["mesh"][1]:
            pc = G.get(c["mesh"][1], "")
            m = malha.ler(A+pc, c["mesh"][0]) if pc.endswith(".asset") else None
            if m is None or len(m["tri"]) == 0: out.append((cam, "MeshCollider", "malha não lida: %s" % pc)); continue
            T = (m["pos"] @ M.T + np.array(P))[m["tri"]]; C = T.mean(1)
            h = geo.altura_chao(C, TT, g); topo = T[:,:,1].max(1); sobe = topo - np.where(np.isnan(h), -9, h)
            sel = (sobe > 0.03) & (T[:,:,1].min(1) - np.where(np.isnan(h), -9, h) < 2.2)
            if sel.any():
                Ts = T[sel]; out.append((cam, "MeshCollider", "%d tri batem (acima do chão 3 cm…, abaixo de 2,2 m); sobe até %.2f m; caixa x %.0f..%.0f z %.0f..%.0f | malha %s" % (sel.sum(), sobe[sel].max(), Ts[:,:,0].min(), Ts[:,:,0].max(), Ts[:,:,2].min(), Ts[:,:,2].max(), pc.split("/")[-1])))
            else: out.append((cam, "MeshCollider", "nada acima do chão visível (%d tri) | %s" % (len(T), pc.split("/")[-1])))
        elif c["cls"] in ("136", "135", "65"):
            p = np.array(P); h = geo.altura_chao(p[None,:], TT, g)[0]
            out.append((cam, {"136":"Capsule","135":"Sphere","65":"Box"}[c["cls"]], "em x %.1f z %.1f; chão visível embaixo y %.3f (%s)" % (p[0], p[2], h, "ASFALTO" if abs(h-0.02) < 0.012 else ("calçada" if 0.12 < h < 0.2 else "outro"))))
with open(sys.argv[3], "w", encoding="utf-8") as f:
    for o in sorted(out): f.write("%s\t%s\t%s\n" % o)
print(len(out))
