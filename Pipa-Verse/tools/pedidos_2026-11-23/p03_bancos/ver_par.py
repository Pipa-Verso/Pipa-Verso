"""P03: desenha um par antigo × novo do O12G (pontos amostrados): cinza = original, azul = low poly, vermelho = pontos da nova
a mais de LIM m de qualquer superfície antiga; e lista onde estão e de qual malha/nó da nova vêm. Uso: ver_par.py <chave> <lod0|lod1> [lim]"""
import sys, os, json
import numpy as np, matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from scipy.spatial import cKDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import comparar_pares as cp
from malha_io import ler, mundo
k, lod = sys.argv[1], sys.argv[2]; LIM = float(sys.argv[3]) if len(sys.argv) > 3 else 3.0
lp = json.load(open(cp.R + 'tools/agentes_2026-11-12/o12g/exportar/integracao_lp.json', encoding='utf-8'))[k]
orig = cp.U + lp['original']; novo = cp.U + 'Assets/PipaVerse/Cenario/LowPoly_Predios/Glb/' + lp[lod]
rng = np.random.default_rng(3)
Va, Ta, *_ = cp.juntar(orig); Va = Va - np.array(lp.get('centro_no_glb_gltf', [0, 0, 0]))
sa = cp.amostrar(Va, Ta, 300000, rng); arv = cKDTree(sa)
rel = []; pts = []
for m in ler(novo):
    if '_COL' in (m['nome'] or ''): continue
    P = np.array(mundo(m)); T = np.array([s[i:i + 3] for s in m['subs'] for i in range(0, len(s) - 2, 3)])
    if len(T) == 0: continue
    sn = cp.amostrar(P, T, 20000, rng); d, _ = arv.query(sn)
    far = sn[d > LIM]
    rel.append(f"{m['nome']}: {len(T)} tri, mats {m['mats']}, pontos > {LIM} m: {len(far)} ({100 * len(far) / len(sn):.1f}%), máx {d.max():.2f} m"
               + (f", caixa dos longe {np.round(far.min(0), 2)}..{np.round(far.max(0), 2)}" if len(far) else ''))
    pts.append((sn, far))
fig, ax = plt.subplots(1, 3, figsize=(18, 6))
for i, (a, b, t) in enumerate([(0, 2, 'de cima (x,z)'), (0, 1, 'frente (x,y)'), (2, 1, 'lado (z,y)')]):
    s = sa[rng.choice(len(sa), 40000)]; ax[i].scatter(s[:, a], s[:, b], s=0.2, c='0.6')
    for sn, far in pts:
        ax[i].scatter(sn[:, a], sn[:, b], s=0.2, c='tab:blue')
        if len(far): ax[i].scatter(far[:, a], far[:, b], s=2, c='red')
    ax[i].set_aspect('equal'); ax[i].set_title(f'{k} {lod} — {t}')
saida = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'pares_fotos'); os.makedirs(saida, exist_ok=True)
plt.tight_layout(); plt.savefig(os.path.join(saida, f'{k}_{lod}.png'), dpi=70)
print('\n'.join(rel))
