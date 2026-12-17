# Testa o aplicador numa copia: copia os .asset alvo para PASTA/Assets, roda aplicar.py --copia, e confere malha por malha:
#  - a malha nova abre no leitor; - a area vista de cima (uniao das faces voltadas para cima, mesma malha) nao muda (sem buraco);
#  - a sobreposicao interna (soma - uniao) cai.
import sys, os, shutil, subprocess, numpy as np
from shapely.geometry import Polygon
from shapely.ops import unary_union
import malha_asset, aplicar
C = sys.argv[1]
por, _, usos = aplicar.plano()
for a in por:
    os.makedirs(os.path.join(C, "Assets", os.path.dirname(a)), exist_ok=True)
    shutil.copy2(os.path.join(aplicar.PROJ, "Assets", a), os.path.join(C, "Assets", a))
print(subprocess.run([sys.executable, "aplicar.py", "--copia", C], capture_output=True, text=True).stdout.splitlines()[-3:])
def cima(m):
    ps = []
    for t in m["subs"]:
        if not len(t): continue
        w = m["pos"][t]; nn = np.cross(w[:, 1] - w[:, 0], w[:, 2] - w[:, 0]); a = np.linalg.norm(nn, axis=1)
        for k in np.where((a > 1e-6) & (nn[:, 1] > 0.9 * a))[0]: ps.append(Polygon(w[k][:, [0, 2]]).buffer(0))
    return ps
pior = 0; n = 0; sa_t = sb_t = 0
for arq, mal in por.items():
    for fid in mal:
        if usos.get(f"{arq}|{fid}", 1) > 1: continue
        A = malha_asset.ler(os.path.join(aplicar.PROJ, "Assets", arq), fid); malha_asset._txt.clear(); malha_asset._indice.clear()
        B = malha_asset.ler(os.path.join(C, "Assets", arq), fid); malha_asset._txt.clear(); malha_asset._indice.clear()
        pa, pb = cima(A), cima(B)
        ua, ub = unary_union(pa).area, unary_union(pb).area
        sa_t += sum(p.area for p in pa) - ua; sb_t += sum(p.area for p in pb) - ub
        pior = max(pior, abs(ua - ub)); n += 1
        if abs(ua - ub) > 0.01: print("DIFERENCA de area", arq, A["nome"], round(ua, 3), round(ub, 3))
print(f"{n} malhas conferidas; maior diferenca na area vista de cima da propria malha: {pior:.4f} m2")
print(f"sobreposicao interna (soma - uniao, projecao) antes {sa_t:.1f} m2 -> depois {sb_t:.1f} m2")
