# Matrizes de mundo dos Transforms da cena e lista de renderizáveis (só leitura).
import numpy as np, json, os
import cena
AQUI = os.path.dirname(os.path.abspath(__file__))
ASSETS = r"D:\Pipa Verse\Pipa-Verse\PipaVerse-Unity63\Assets"
G = json.load(open(os.path.join(AQUI, "guid_caminho.json"), encoding="utf-8"))

def trs(p, q, s):
    x, y, z, w = q
    R = np.array([[1-2*(y*y+z*z), 2*(x*y-z*w), 2*(x*z+y*w)],
                  [2*(x*y+z*w), 1-2*(x*x+z*z), 2*(y*z-x*w)],
                  [2*(x*z-y*w), 2*(y*z+x*w), 1-2*(x*x+y*y)]])
    M = np.eye(4); M[:3, :3] = R * np.array(s); M[:3, 3] = p
    return M

def montar():
    d = cena.ler()
    tr, go = d["tr"], d["go"]
    goTr = {}
    for fid, t in tr.items():
        if not t.get("stripped"): goTr[t["go"]] = fid
    W = {}; ATV = {}; CAM = {}
    def mundo(fid):
        if fid in W: return W[fid]
        t = tr.get(fid)
        if t is None or t.get("stripped"):
            W[fid] = None; return None
        L = trs(t["pos"], t["rot"], t["esc"])
        if t["pai"] == 0: M = L; a = True; c = ""
        else:
            P = mundo(t["pai"])
            if P is None: W[fid] = None; return None
            M = P @ L; a = ATV[t["pai"]]; c = CAM[t["pai"]]
        g = go.get(t["go"], {})
        ATV[fid] = a and g.get("ativo", True)
        CAM[fid] = c + "/" + g.get("nome", "?")
        W[fid] = M
        return M
    itens = []
    renders = {r["go"]: dict(r, fid=k) for k, r in d["mr"].items()}
    sem = 0
    for fid, f in d["mf"].items():
        g = f["go"]; t = goTr.get(g)
        r = renders.get(g)
        if t is None or r is None: continue
        M = mundo(t)
        if M is None: sem += 1; continue
        if not ATV[t] or not r["on"]: continue
        mid, guid, typ = f["mesh"]
        itens.append(dict(go=g, tr=t, mf=fid, mr=r["fid"], mats=r["mats"], caminho=CAM[t], M=M, mesh_fid=mid, guid=guid,
                          arquivo=G.get(guid, "?" if guid else "(interno)")))
    return itens, sem

if __name__ == "__main__":
    itens, sem = montar()
    from collections import Counter
    c = Counter(os.path.splitext(i["arquivo"])[1] for i in itens)
    print(len(itens), "sem matriz (dentro de prefab):", sem, c)
