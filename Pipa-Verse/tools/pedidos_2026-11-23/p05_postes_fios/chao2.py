# P05: chão exato por colisor OU malha visível (pente fino dos postes)
import numpy as np
def chao_y2(x, z, ymax):
    "altura exata do chão (colisores, interpolada no triângulo) em (x,z), o mais alto abaixo de ymax; e o nome"
    best = (None, None)
    _cx, _cz = int(np.floor(x/50)), int(np.floor(z/50))
    for f in [so["SET"] + f"Perto_{_cx+i}_{_cz+j}.unity" for i in (-1, 0, 1) for j in (-1, 0, 1)] + [so["SET"] + "../ReeloCity.unity"]:
        import os
        if not os.path.exists(f): continue
        if f not in _O: _O[f] = list(so["objs"](f))
        for nome, tp, Wm, fid, guid in _O[f]:
            if nome.startswith(("Poste", "Fios", "Ramal", "PosteEnergia", "PosteRE", "LOD1", "Arvore", "Copa", "Tronco", "LuzLED")) or "colisor" in nome.lower() and tp != "64": continue
            p = so["mp"].get(guid)
            if p is None: continue
            if p not in _L:
                try: _L[p] = biblioteca_tri(p)
                except Exception: _L[p] = {}
            ent = _L[p].get(fid) or (list(_L[p].values())[0] if len(_L[p]) == 1 else None)
            if not ent: continue
            _, P, T = ent; Pw = P @ Wm[:3, :3].T + Wm[:3, 3]
            if not (Pw[:, 0].min() <= x <= Pw[:, 0].max() and Pw[:, 2].min() <= z <= Pw[:, 2].max()): continue
            A, B, C = Pw[T[:, 0]], Pw[T[:, 1]], Pw[T[:, 2]]
            den = (B[:, 2] - C[:, 2]) * (A[:, 0] - C[:, 0]) + (C[:, 0] - B[:, 0]) * (A[:, 2] - C[:, 2])
            ok = np.abs(den) > 1e-9; den = np.where(ok, den, 1)
            l1 = ((B[:, 2] - C[:, 2]) * (x - C[:, 0]) + (C[:, 0] - B[:, 0]) * (z - C[:, 2])) / den
            l2 = ((C[:, 2] - A[:, 2]) * (x - C[:, 0]) + (A[:, 0] - C[:, 0]) * (z - C[:, 2])) / den; l3 = 1 - l1 - l2
            m = ok & (l1 >= -1e-6) & (l2 >= -1e-6) & (l3 >= -1e-6)
            if not m.any(): continue
            ys = (l1 * A[:, 1] + l2 * B[:, 1] + l3 * C[:, 1])[m]; ys = ys[ys < ymax]
            if len(ys) and (best[0] is None or ys.max() > best[0]): best = (float(ys.max()), nome)
    return best
