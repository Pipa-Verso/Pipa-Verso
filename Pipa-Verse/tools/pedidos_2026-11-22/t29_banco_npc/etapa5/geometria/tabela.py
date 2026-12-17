# Tabela dos bancos de sentar (malha real, orientada) + onde o código atual (caixa alinhada aos eixos) põe o quadril.
import pickle, os, sys, math, json
import numpy as np
S = os.path.dirname(os.path.abspath(__file__))
sys.argv = [sys.argv[0]]
import importlib.util
spec = importlib.util.spec_from_file_location('bancos', os.path.join(S, 'bancos.py'))
src = open(os.path.join(S, 'bancos.py'), encoding='utf-8').read().split('res = []')[0]
g = {'__file__': os.path.join(S, 'bancos.py')}; exec(compile(src, 'bancos_base', 'exec'), g)
go, tr, mf, malha, mundo, tr_do_go = g['go'], g['tr'], g['mf'], g['malha'], g['mundo'], g['tr_do_go']
ARQ = g['ARQ']
SAIDA = sys.argv[1] if len(sys.argv) > 1 else os.path.join(S, 'bancos_cidade.json')
tab = []; rel = []
nomes = {}
for k, o in go.items():
    n = o['nome']; nl = n.lower()
    if not nl.startswith('banco') or '_pe' in nl or not o['ativo']: continue
    if k not in mf or mf[k][1] not in ARQ: continue
    m = malha(*mf[k]); Mx, ok = mundo(tr_do_go.get(k))
    if m is None or not ok: rel.append((n, 'SEM MALHA/TRANSFORM')); continue
    pos = (np.c_[m[1], np.ones(len(m[1]))] @ Mx.T)[:, :3]; idx = m[2]
    xz = pos[:, [0, 2]]; c0 = xz.mean(0); w, v = np.linalg.eigh(np.cov((xz - c0).T)); eixo = v[:, 1]; lado = np.array([-eixo[1], eixo[0]])
    al = (xz - c0) @ eixo; tv = (xz - c0) @ lado
    comp = al.max() - al.min(); larg = tv.max() - tv.min()
    if comp < 0.8: continue                      # banquinho (o jogo já recusa: comp < 0,8)
    # amostras densas nos triângulos
    A, B, C = pos[idx[:, 0]], pos[idx[:, 1]], pos[idx[:, 2]]
    rng = np.random.default_rng(1); pts = [pos]
    area = 0.5 * np.linalg.norm(np.cross(B - A, C - A), axis=1)
    for a, b, cc, kk in zip(A, B, C, np.minimum(6000, np.maximum(1, (area / 4e-5).astype(int)))):
        r = rng.random((kk, 2)); s = np.sqrt(r[:, 0]); pts.append((1 - s)[:, None] * a + (s * (1 - r[:, 1]))[:, None] * b + (s * r[:, 1])[:, None] * cc)
    P = np.vstack(pts); pal = (P[:, [0, 2]] - c0) @ eixo; ptv = (P[:, [0, 2]] - c0) @ lado; y0 = pos[:, 1].min(); py = P[:, 1] - y0
    amid = (al.max() + al.min()) / 2; mio = np.abs(pal - amid) < comp * 0.3
    t0 = tv.min(); nb = int(math.ceil(larg / 0.005)) + 1; topo = np.full(nb, -1.0)
    np.maximum.at(topo, ((ptv[mio] - t0) / 0.005).astype(int), py[mio])
    seat = (topo > 0.30) & (topo < 0.62); enc = topo > 0.65
    if not seat.any() or not enc.any(): rel.append((n, 'sem assento/encosto no perfil')); continue
    i_s = np.where(seat)[0]; i_e = np.where(enc)[0]
    hs = float(np.median(topo[seat]))
    if i_e.mean() < i_s.mean(): sinal = 1.0; t_borda = t0 + (i_s.max() + 1) * 0.005; t_enc = t0 + (i_e.max() + 1) * 0.005
    else: sinal = -1.0; t_borda = t0 + i_s.min() * 0.005; t_enc = t0 + i_e.min() * 0.005
    frente = lado * sinal
    bm = c0 + eixo * amid + lado * t_borda        # meio da borda da frente do assento (x, z)
    prof = abs(t_borda - t_enc)
    if n in nomes: rel.append((n, 'NOME REPETIDO')); continue
    nomes[n] = 1
    tab.append(dict(nome=n, bx=round(float(bm[0]), 4), bz=round(float(bm[1]), 4), fx=round(float(frente[0]), 5), fz=round(float(frente[1]), 5), topo=round(float(y0 + hs), 4), base=round(float(y0), 4),
                    comp=round(float(comp), 3), fundo=round(float(prof), 3)))
    # código atual: caixa alinhada aos eixos
    mn = pos.min(0); mx = pos.max(0); cen = (mn + mx) / 2; sx, sz = mx[0] - mn[0], mx[2] - mn[2]
    emX = sx >= sz; lg = sz if emX else sx; cp = sx if emX else sz
    eixoA = np.array([1.0, 0.0]) if emX else np.array([0.0, 1.0]); ladoA = np.array([0.0, 1.0]) if emX else np.array([1.0, 0.0])
    fa = ladoA if ladoA @ frente >= 0 else -ladoA   # melhor caso: o código acerta o lado
    cap = max(1, min(4, int(cp / 0.65)))
    ang = math.degrees(math.acos(max(-1, min(1, float(fa @ frente)))))
    linhas = []
    for kq in range(cap):
        s = cen[[0, 2]] + eixoA * ((kq + 0.5) / cap - 0.5) * cp * 0.85
        q = s + fa * 0.05                         # quadril do código atual
        atras = (bm - q) @ frente                  # m atrás da borda real
        do_enc = prof - atras                      # m à frente da face do encosto
        ao_longo = abs((q - (c0 + eixo * amid)) @ eixo)   # m do meio do banco ao longo do assento
        linhas.append((kq, atras, do_enc, ao_longo))
    rel.append((n, dict(yaw_erro=ang, larg_caixa=lg, comp_caixa=cp, cap=cap, lugares=linhas, topo=y0 + hs, base=y0, fundo=prof, comp=comp)))
json.dump(dict(altMin=0.40, altMax=0.52, bancos=tab), open(SAIDA, 'w', encoding='utf-8'), ensure_ascii=False, indent=0)
print(len(tab), 'bancos de sentar na tabela ->', SAIDA)
ruins = 0; tot = 0
for n, r in sorted(rel, key=lambda x: x[0]):
    if isinstance(r, str): print(n, r); continue
    for kq, atras, do_enc, ao in r['lugares']:
        tot += 1
        ruim = r['yaw_erro'] > 3 or atras < 0.12 or do_enc < 0.14 or ao > r['comp'] / 2 - 0.25
        ruins += ruim
        print('%-20s #%d erro de giro %5.1f° | quadril atual: %4.0f mm atrás da borda real, %4.0f mm à frente do encosto, %4.0f mm do meio (meia largura %3.0f) | caixa %.2f x %.2f %s' % (
            n, kq, r['yaw_erro'], atras * 1000, do_enc * 1000, ao * 1000, r['comp'] * 500, r['comp_caixa'], r['larg_caixa'], 'ERRADO' if ruim else 'ok'))
print('lugares pelo código atual: %d; errados (giro > 3°, a < 12 cm da borda, a < 14 cm do encosto ou fora do assento): %d' % (tot, ruins))
