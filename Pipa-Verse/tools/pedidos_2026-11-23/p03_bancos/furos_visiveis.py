"""P03 (24/11/2026): teste de "buraco que o jogador vê" nas malhas novas da O12 (sem Unity).
O Unity não desenha a face de trás quando o material é de uma face só (_Cull 2). Para cada malha, raios vindos de FORA em 5
direções (±x, ±z e de cima), numa grade de 0,5 m sobre a caixa, deslocada das arestas (raio em cima de aresta empata): o primeiro
triângulo atingido tem de estar de frente para o raio. Se está de costas (cos > 0,05) e o material dele no Unity é de uma face só,
o jogador vê através dele (face invertida = buraco/rasgo). Material de duas faces (_Cull 0: folhas, vidro, mansão) não deixa buraco.
Uso: furos_visiveis.py arquivo.glb|.asset ... (imprime tsv)."""
import sys, os, re
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from malha_io import ler, mundo

MATS = []

def tris(arq, tirar=('_COL',)):
    V = []; T = []; MATS.clear()
    for m in ler(arq) or []:
        if any(t in (m['nome'] or '') for t in tirar): continue
        P = mundo(m); b = len(V); V += P
        for k, s in enumerate(m['subs']):
            for i in range(0, len(s) - 2, 3):
                T.append((b + s[i], b + s[i + 1], b + s[i + 2])); MATS.append(m['mats'][k] if k < len(m['mats']) else None)
    V = np.array(V, float).reshape(-1, 3); T = np.array(T, int).reshape(-1, 3)
    return V[T[:, 0]], V[T[:, 1]], V[T[:, 2]]

def cull_unity(arq, mat):
    """_Cull do material do Unity com esse nome (Comprimido/<modelo>/, LowPoly_Predios/Materiais, pasta do modelo). 2 = só frente; 0 = 2 faces."""
    if not mat: return None
    base = os.path.dirname(arq); mod = os.path.splitext(os.path.basename(arq))[0]
    for c in (os.path.join(base, 'Comprimido', mod, mat.replace('-', '_') + '_compr.mat'), os.path.join(base, 'Comprimido', mod, mat + '_compr.mat'),
              os.path.join(base, '..', 'Materiais', mat + '.mat'), os.path.join(base, mat + '.mat'), os.path.join(base, mat.replace('LowPoly', 'LP') + '.mat')):
        if os.path.exists(c):
            m = re.search(r'_Cull: (\d)', open(c, encoding='utf-8', errors='replace').read()); return int(m.group(1)) if m else None
    return None

def raios(A, B, C, O, D):
    """Möller–Trumbore, todos os raios × todos os triângulos (em blocos). Devolve (t, frente, triângulo) do 1º acerto de cada raio."""
    e1 = B - A; e2 = C - A; n = np.cross(e1, e2)
    tbest = np.full(len(O), np.inf); front = np.zeros(len(O), bool); iidx = np.zeros(len(O), int)
    for k in range(0, len(O), 256):
        o = O[k:k + 256][:, None, :]; d = D[k:k + 256][:, None, :]
        p = np.cross(d, e2[None]); det = np.einsum('rtk,tk->rt', p, e1)
        ok = np.abs(det) > 1e-12; inv = np.where(ok, 1.0 / np.where(ok, det, 1), 0)
        s = o - A[None]; u = np.einsum('rtk,rtk->rt', s, p) * inv
        q = np.cross(s, e1[None]); v = np.einsum('rtk,rtk->rt', d, q) * inv
        t = np.einsum('tk,rtk->rt', e2, q) * inv
        hit = ok & (u >= 0) & (v >= 0) & (u + v <= 1) & (t > 1e-6)
        t = np.where(hit, t, np.inf)
        # face de costas só conta se NÃO houver uma face de frente no mesmo lugar (até 1 cm): face interna colada na externa
        # (platibanda, parede dupla) fica escondida atrás da de frente e não é buraco
        cos_t = np.einsum('tk,rk->rt', n, D[k:k + 256]) / np.maximum(np.linalg.norm(n, axis=1), 1e-12)[None]
        tf = np.where(cos_t < 0.05, t, np.inf); tc = np.where(cos_t >= 0.05, t, np.inf)
        if_ = tf.argmin(1); ic = tc.argmin(1); tfm = tf[np.arange(len(if_)), if_]; tcm = tc[np.arange(len(ic)), ic]
        ruim = tcm < tfm - 0.01
        tbest[k:k + 256] = np.minimum(tfm, tcm); front[k:k + 256] = ~ruim; iidx[k:k + 256] = np.where(ruim, ic, if_)
    return tbest, front, iidx

def medir(arq, passo=0.5):
    A, B, C = tris(arq)
    if len(A) == 0: return None
    mats = list(MATS)
    mn = np.minimum(np.minimum(A, B), C).min(0); mx = np.maximum(np.maximum(A, B), C).max(0)
    O = []; D = []
    for eixo, sinal in ((0, 1), (0, -1), (2, 1), (2, -1), (1, -1)):
        outros = [a for a in (0, 1, 2) if a != eixo]
        g0 = np.arange(mn[outros[0]] + passo * 0.437, mx[outros[0]], passo); g1 = np.arange(mn[outros[1]] + passo * 0.371, mx[outros[1]], passo)
        if len(g0) * len(g1) > 6000:   # no máximo 6 mil raios por lado
            f = np.sqrt(len(g0) * len(g1) / 6000); g0 = g0[::max(1, int(f))]; g1 = g1[::max(1, int(f))]
        G0, G1 = np.meshgrid(g0, g1); n = G0.size
        o = np.zeros((n, 3)); o[:, outros[0]] = G0.ravel(); o[:, outros[1]] = G1.ravel()
        o[:, eixo] = (mn[eixo] - 1) if sinal > 0 else (mx[eixo] + 1)
        d = np.zeros((n, 3)); d[:, eixo] = sinal
        O.append(o); D.append(d)
    O = np.vstack(O); D = np.vstack(D)
    t, fr, idx = raios(A, B, C, O, D)
    acert = np.isfinite(t); bad = acert & ~fr
    por = {}
    for j in np.nonzero(bad)[0]: por[mats[idx[j]]] = por.get(mats[idx[j]], 0) + 1
    culls = {m: cull_unity(arq, m) for m in por}
    visiveis = sum(c for m, c in por.items() if culls[m] != 0)   # material de 2 faces (_Cull 0) não deixa buraco
    return dict(tri=len(A), raios=len(O), acertos=int(acert.sum()), costas=int(bad.sum()),
                pct=100.0 * bad.sum() / max(1, acert.sum()), visivel_pct=100.0 * visiveis / max(1, acert.sum()),
                por_material='; '.join(f'{m}:{c} (cull {culls[m]})' for m, c in por.items()))

if __name__ == '__main__':
    print('arquivo\ttri\traios\tacertos\tface_de_costas\tpct_costas\tpct_buraco_visivel\tpor_material')
    for a in sys.argv[1:]:
        r = medir(a)
        if r: print(f"{a}\t{r['tri']}\t{r['raios']}\t{r['acertos']}\t{r['costas']}\t{r['pct']:.2f}\t{r['visivel_pct']:.2f}\t{r['por_material']}", flush=True)
