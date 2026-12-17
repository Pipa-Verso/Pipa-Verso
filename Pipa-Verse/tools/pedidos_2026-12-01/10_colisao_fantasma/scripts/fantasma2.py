# Colisão × visual nos PISOS (cena fonte): triângulo de colisão sem superfície visual a até TOL, e quanto ele SOBE acima do chão visível.
import sys, os, re, base, numpy as np, pickle; base.carregar(sys.argv[1]); from base import *
import malha, geo
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
TOL = 0.04
def M3(r, s):
    x,y,z,w = r; R = np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
    return R*np.array(s)
def mundo_tri(m, tid):
    P,R,S = mundo(tid); W = m["pos"] @ M3(R,S).T + np.array(P); return W[m["tri"]]
CH = re.compile(r"(MalhaViaria/|Calcada|Piso|Rua|Praca|Quarteir|Lote|Chao|Asfalto|Canteiro|Ilha|Patamar|Encosto|Quadra)")
chao = []; alvos = []
for gid, mf in MF.items():
    tid = GO2TR.get(gid)
    if not tid or MR.get(gid) != "1" or not ativo_hier(tid) or not mf[1]: continue
    cam = caminho(tid)
    if not cam.startswith("ReeloCityBairros/") or not CH.search(cam) or "Casa" in cam or "Predio" in cam: continue
    pv = G.get(mf[1], "")
    if not pv.endswith(".asset"): continue
    chao.append((cam, tid, pv, mf[0]))
    for c in COL:
        if c["go"] == gid and c["cls"] == "64" and c["en"] == "1" and c.get("mesh") and c["mesh"][1] and c["mesh"] != mf:
            alvos.append((cam, tid, pv, mf[0], G.get(c["mesh"][1], ""), c["mesh"][0]))
print("pisos visuais:", len(chao), "| com colisão separada:", len(alvos)); sys.stdout.flush()
TT = []; cacheV = {}
for cam, tid, pv, fv in chao:
    try: m = malha.ler(A+pv, fv)
    except Exception as e: print("ERRO", pv, e); continue
    if m is None or len(m["tri"]) == 0: continue
    T = mundo_tri(m, tid); cacheV[cam] = T
    n = np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]); ln = np.linalg.norm(n,axis=1)+1e-12; ny = np.abs(n[:,1])/ln
    TT.append(T[(ny > 0.5) & (T[:,:,1].max(1) < 30)])
TT = np.concatenate(TT); print("faces de chão visíveis:", len(TT)); sys.stdout.flush()
gch = geo.grade(TT)
res = {}
for cam, tid, pv, fv, pc, fc in alvos:
    k = malha.ler(A+pc, fc) if pc.endswith(".asset") else None
    if k is None or len(k["tri"]) == 0: continue
    TK = mundo_tri(k, tid); TV = cacheV.get(cam)
    C = TK.mean(1)
    if TV is None or len(TV) == 0: d = np.full(len(C), 9e9)
    else: d = geo.dist_min(C, TV, geo.grade(TV))
    fant = d > TOL
    if not fant.any(): print("ok  ", cam, len(TK)); continue
    TF = TK[fant]; CF = C[fant]
    h = geo.altura_chao(CF, TT, gch)
    topo = TF[:,:,1].max(1)
    sobe = topo - np.where(np.isnan(h), -9, h)
    res[cam] = dict(pc=pc, TF=TF, sobe=sobe, h=h, n=len(TK))
    sal = sobe > 0.02
    print("FANT %-55s colisão %6d | fantasma %6d | acima do chão visível >2 cm: %6d (máx %.2f m) | sem chão visível embaixo: %d\n     C=%s" % (cam[-55:], len(TK), fant.sum(), sal.sum(), sobe[sal].max() if sal.any() else 0, np.isnan(h).sum(), pc))
    sys.stdout.flush()
pickle.dump(res, open(os.path.join(H, "..", "fantasma2.pkl"), "wb"))
