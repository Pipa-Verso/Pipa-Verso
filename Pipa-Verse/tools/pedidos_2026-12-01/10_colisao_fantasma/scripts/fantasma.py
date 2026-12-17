# Para cada objeto de PISO com colisão em malha separada: triângulos da colisão que NÃO existem na malha visual (fantasmas).
import sys, os, base, numpy as np; base.carregar(sys.argv[1]); from base import *
import malha
A = r"D:/Pipa Verse/Pipa-Verse/PipaVerse-Unity63/Assets/"
def chaves(pos, tri, q=0.005):
    C = pos[tri].mean(1)
    return set(map(tuple, np.round(C / q).astype(np.int64)))
alvos = []
for c in COL:
    gid = c["go"]; tid = GO2TR.get(gid)
    if c["cls"] != "64" or not tid or c["en"] == "0" or not ativo_hier(tid): continue
    mf = MF.get(gid); cm = c.get("mesh")
    if not mf or not cm or cm == mf or not cm[1] or not mf[1]: continue
    cam = caminho(tid)
    if not cam.startswith("ReeloCityBairros/"): continue
    pv, pc = G.get(mf[1], ""), G.get(cm[1], "")
    if not (pv.endswith(".asset") and pc.endswith(".asset")): continue
    if "Vila_Casas" in cam or "CasasNovas" in cam or "Predio" in cam: continue
    alvos.append((cam, pv, mf[0], pc, cm[0], MR.get(gid)))
print("objetos:", len(alvos))
for cam, pv, fv, pc, fc, mr in alvos:
    try:
        v = malha.ler(A + pv, fv); k = malha.ler(A + pc, fc)
    except Exception as e:
        print("ERRO", cam, e); continue
    if v is None or k is None: print("sem bloco", cam); continue
    kv = chaves(v["pos"], v["tri"]) if len(v["tri"]) else set()
    Ck = np.round(k["pos"][k["tri"]].mean(1) / 0.005).astype(np.int64) if len(k["tri"]) else np.zeros((0,3), np.int64)
    fant = np.array([tuple(x) not in kv for x in Ck], bool) if len(Ck) else np.zeros(0, bool)
    if fant.sum() == 0: continue
    T = k["pos"][k["tri"][fant]]
    area = 0.5*np.linalg.norm(np.cross(T[:,1]-T[:,0], T[:,2]-T[:,0]), axis=1).sum()
    print("%-60s visual %6d tri | colisão %6d tri | FANTASMA %6d tri (%.0f m²) y %.2f..%.2f | MR %s\n    V=%s\n    C=%s" % (cam[-60:], len(v["tri"]), len(k["tri"]), fant.sum(), area, T[:,:,1].min(), T[:,:,1].max(), mr, pv, pc))
