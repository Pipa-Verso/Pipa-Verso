# P05: chão real sob a base de um poste — malhas (colisor ou visível) das 9 células em volta + núcleo; altura interpolada em 5 pontos
# (centro e 4 a 15 cm); se nenhum triângulo cobre, usa o vértice mais alto a até 0,6 m. Ignora postes, fios, ramais e árvores.
import numpy as np, os
from asset_mesh import biblioteca_tri
_ns = {}; exec(open("sob_poste.py", encoding="utf-8").read().split("LIBS = {}; OBJS = {}")[0], _ns)
_L, _O = {}, {}
IGN = ("Poste", "Fios", "Ramal", "PosteEnergia", "PosteRE", "LOD1_T30", "Arvore", "Copa", "Tronco", "LuzLED", "Palmeira")
def _malhas(x, z):
    cx, cz = int(np.floor(x / 50)), int(np.floor(z / 50))
    for f in [_ns["SET"] + f"Perto_{cx+i}_{cz+j}.unity" for i in (-1, 0, 1) for j in (-1, 0, 1)] + [_ns["SET"] + "../ReeloCity.unity"]:
        if not os.path.exists(f): continue
        if f not in _O: _O[f] = list(_ns["objs"](f))
        for nome, tp, Wm, fid, guid in _O[f]:
            if nome.startswith(IGN): continue
            p = _ns["mp"].get(guid)
            if p is None: continue
            if p not in _L:
                try: _L[p] = biblioteca_tri(p)
                except Exception: _L[p] = {}
            e = _L[p].get(fid) or (list(_L[p].values())[0] if len(_L[p]) == 1 else None)
            if not e: continue
            yield nome, tp, Wm, e
def chao(x, z, ymax):
    best = (None, None)
    pts = [(x, z), (x + .15, z), (x - .15, z), (x, z + .15), (x, z - .15)]
    for nome, tp, Wm, e in _malhas(x, z):
        _, P, T = e; Pw = P @ Wm[:3, :3].T + Wm[:3, 3]
        if not (Pw[:, 0].min() - 0.6 <= x <= Pw[:, 0].max() + 0.6 and Pw[:, 2].min() - 0.6 <= z <= Pw[:, 2].max() + 0.6): continue
        A, B, C = Pw[T[:, 0]], Pw[T[:, 1]], Pw[T[:, 2]]
        den = (B[:, 2] - C[:, 2]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 2] - C[:, 2]); ok = np.abs(den) > 1e-9; den = np.where(ok, den, 1)
        achou = False
        for (px, pz) in pts:
            l1 = ((B[:, 2] - C[:, 2]) * (px - C[:, 0]) + (C[:, 0] - B[:, 0]) * (pz - C[:, 2])) / den
            l2 = ((C[:, 2] - A[:, 2]) * (px - C[:, 0]) + (A[:, 0] - C[:, 0]) * (pz - C[:, 2])) / den; l3 = 1 - l1 - l2
            m = ok & (l1 >= -1e-4) & (l2 >= -1e-4) & (l3 >= -1e-4)
            if m.any():
                ys = (l1 * A[:, 1] + l2 * B[:, 1] + l3 * C[:, 1])[m]; ys = ys[ys < ymax]
                if len(ys): achou = True; y = float(ys.max()); best = (y, nome) if best[0] is None or y > best[0] else best
        if not achou:
            d = np.linalg.norm(Pw[:, [0, 2]] - [x, z], axis=1); m = (d < 0.6) & (Pw[:, 1] < ymax)
            if m.any():
                y = float(Pw[m, 1].max())
                if best[0] is None or y > best[0]: best = (y, nome + " (vértice)")
    return best
