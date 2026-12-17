# varre TODA malha .asset da cena (cena_indice de 29/11) com bbox perto dos buracos e mede quem tem face de cima nos buracos
import os, sys, pickle, re, numpy as np
AQUI = os.path.dirname(os.path.abspath(__file__))
I07 = os.path.abspath(os.path.join(AQUI, "..", "..", "..", "..", "pedidos_2026-11-29", "i07_calcada")); sys.path.insert(0, I07)
from malha_unity import ler
from analisar import tris_sub
from mundo import GO, TR, MF, MR, mundo, caminho
from shapely.geometry import Polygon, Point, box
from shapely import STRtree
mapa = pickle.load(open(os.path.join(I07, "guids.pkl"), "rb"))
H = pickle.load(open(os.path.join(AQUI,"buracos_antes.pkl"),"rb"))
regioes = [box(190,-115,320,-70), box(200,55,290,140)]
go_tr = {t["go"]: k for k, t in TR.items() if not t["stripped"]}
achados = {}
def docs_ler(arq, fid):
    txt = open(arq, encoding="utf-8").read()
    partes = re.split(r"(\n--- !u!43 &-?\d+\n)", txt)
    if len(partes) == 1: return ler(arq)
    for i in range(1, len(partes), 2):
        if partes[i].strip().endswith("&" + fid):
            tmp = os.path.join(AQUI, "_tmp.asset"); open(tmp, "w", encoding="utf-8", newline="\n").write("%YAML 1.1" + partes[i] + partes[i + 1])
            m = ler(tmp); os.remove(tmp); return m
    return None
vistos = 0
for g, (fid, guid) in MF.items():
    if g not in go_tr or GO.get(g, {}).get("ativo") == "0": continue
    arq = mapa.get(guid)
    if not arq or not arq.endswith(".asset") or not os.path.exists(arq) or os.path.getsize(arq) > 80e6: continue
    P, R, S = mundo(go_tr[g])
    if tuple(np.round(R, 5)) != (0, 0, 0, 1): continue
    # caixa rápida pelo m_LocalAABB (fim do arquivo)
    try:
        with open(arq, "rb") as f:
            f.seek(max(0, os.path.getsize(arq) - 4000)); tail = f.read().decode("utf-8", "ignore")
        mm = re.search(r"m_LocalAABB:\n    m_Center: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}\n    m_Extent: \{x: ([-\d.e]+), y: ([-\d.e]+), z: ([-\d.e]+)\}", tail)
        if mm:
            c = np.array([float(v) for v in mm.groups()[:3]]) * np.array(S) + np.array(P); e = np.array([float(v) for v in mm.groups()[3:]]) * np.abs(np.array(S))
            bb = box(c[0]-e[0], c[2]-e[2], c[0]+e[0], c[2]+e[2])
            if not any(bb.intersects(r) for r in regioes): continue
            if c[1]-e[1] > 0.6: continue
    except Exception: pass
    try: m = docs_ler(arq, fid)
    except Exception as ex: continue
    if m is None or m["nv"] == 0: continue
    vistos += 1
    W = m["pos"].astype(np.float64) * np.array(S) + np.array(P)
    for k in range(len(m["subs"])):
        T = tris_sub(m, k)
        if not len(T): continue
        p = W[T]; n = np.cross(p[:,1]-p[:,0], p[:,2]-p[:,0]); L = np.linalg.norm(n,axis=1)+1e-15
        sel = (abs(n[:,1]/L) > 0.9) & (p[:,:,1].max(1) < 0.6)
        cx = p[:,:,0].mean(1); cz = p[:,:,2].mean(1)
        sel &= ((cx>185)&(cx<325)&(cz>-120)&(cz<-65)) | ((cx>195)&(cx<295)&(cz>50)&(cz<145))
        if not sel.any(): continue
        nome = caminho(go_tr[g]) + " | " + os.path.basename(arq) + " sub%d" % k
        achados[nome] = p[sel]
print("malhas lidas", vistos)
for nome, p in achados.items(): print(len(p), "tris y %.3f..%.3f" % (p[:,:,1].min(), p[:,:,1].max()), nome)
pickle.dump(achados, open(os.path.join(AQUI, "vizinhos.pkl"), "wb"))
