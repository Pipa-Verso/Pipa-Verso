"""Pedido 11/12 item 9 — GERADOR da guia nova da esquina da img07 (12/12, plano aprovado). Passo 2 de 3 (fora do Unity).
Lê o export de base (g_exportar.cs) e escreve edicoes.txt para o g_aplicar.cs:
  1) apaga TODA face de guia (vertical, ou virada para baixo) a até 0,6 m da linha nova, entre as duas pontas (guia velha da
     MalhaViaria/Calcadas e guias das Calcada_quadra_20/21/25);
  2) gera UMA guia contínua (MalhaViaria/Calcadas, submalha 4, Meio_fio.002) na linha de curva.py: face vertical de y −0,08 a 0,15
     (o perfil da reta vizinha, sem chanfro), cordas ≤ 0,25 m, vértices das pontas = os da reta, normal suave para a rua,
     UV U = U da ponta sul + k·s (k ≈ 1, ajustado para o U chegar na ponta norte igual ao da reta, módulo 1), V = y;
  3) topos de calçada (quadras 20/21/25 e preenche) recortados na linha (só o lado da calçada) e o que faltar até a linha
     (≤ 0,3 m) preenchido no mesmo plano/UV da malha mais próxima;
  4) asfalto (MalhaViaria/Asfalto) recortado na linha (só o lado da rua) e o que faltar até a face (≤ 0,3 m) preenchido.
Uso: python g_gerar.py base_export.txt edicoes.txt curva.json"""
import sys, json, math, numpy as np, shapely
from shapely.geometry import Polygon, LineString, box, Point
from shapely.ops import unary_union
sys.path.insert(0, __import__('os').path.dirname(__file__))
from ler import ler
import curva

BANDA, FAIXA_ENCHE, RAIO_APAGA = 0.8, 0.3, 0.6
JANELA = box(255, 455, 300, 500)

def normal(d):
    n = np.cross(d[1, :3] - d[0, :3], d[2, :3] - d[0, :3]); L = np.linalg.norm(n); return (n / L) if L > 1e-12 else n

def tri_poly(d): return Polygon([(p[0], p[2]) for p in d])

def triangular(g):
    out = []
    for pol in getattr(g, 'geoms', [g]):
        if pol.geom_type != 'Polygon' or pol.area < 1e-10: continue
        for t in shapely.constrained_delaunay_triangles(pol).geoms:
            if t.area < 1e-12: continue
            c = list(t.exterior.coords)[:3]; out.append(c)
    return out

def tri_topo(c, y, mapa, nrm=(0, 1, 0), tan=(0, 0, 0)):
    """3 vértices (x,z) -> triângulo deitado com face para cima (Cross(b-a,c-a).y > 0, como os topos da cidade)."""
    a, b, cc = [np.array([p[0], y, p[1]]) for p in c]
    if np.cross(b - a, cc - a)[1] < 0: b, cc = cc, b
    return [(tuple(p), nrm, mapa(p[0], p[2]), tan) for p in (a, b, cc)]

def principal(arq_in, arq_out, arq_curva):
    M = ler(arq_in)
    # ---- pontas da reta vizinha (vértices exatos da guia velha em x = 268,16)
    ponta = {}
    for s, i, d in M['Calcadas']['tris']:
        if s != 4: continue
        for p in d:
            if abs(p[0] - 268.16) < 0.005:
                for k, zt in (('S', 465.854), ('N', 492.946)):
                    if abs(p[2] - zt) < 0.005: ponta.setdefault(k, {})[round(p[1], 3)] = p
    S, N = ponta['S'], ponta['N']; YT, YB = S[0.15][1], S[-0.08][1]
    X0, Z1, Z2 = S[0.15][0], S[0.15][2], N[0.15][2]; U0, UN = S[0.15][6], N[0.15][6]
    assert abs(N[0.15][0] - X0) < 1e-6 and abs(N[0.15][1] - YT) < 1e-6 and abs(N[-0.08][1] - YB) < 1e-6
    A = curva.pontos_guia(M); cx, cz, R, nfit = curva.circulo(A)
    P, T, info = curva.montar(X0, Z1, Z2, cx, cz, R)
    s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]; L = s[-1]
    m = round(L - (UN - U0)); k = ((UN - U0) + m) / L
    U = U0 + k * s
    linha = LineString(P)
    Rpol = Polygon(list(map(tuple, P)) + [(X0, Z1)])
    assert Rpol.is_valid
    Z = linha.buffer(BANDA).intersection(box(X0, 0, 1000, 1000)).intersection(JANELA)
    ZR, ZS = Z.intersection(Rpol), Z.difference(Rpol)
    faixa = linha.buffer(FAIXA_ENCHE)
    info.update(n_pontos_ajuste=nfit, L=L, k_u=k, U0=U0, U_fim=float(U[-1]), U_reta_norte=UN, voltas_m=m, corda_max=float(np.diff(s).max()))
    rem = []; novos = []   # rem: (malha, sub, idx, x,y,z do 1º vértice)   novos: (malha, sub, [3 vértices (pos, nrm, uv, tan)])
    # ---- 1) guia antiga: apagar
    apagadas = {}
    for nome in ('Calcadas', 'Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25', 'Calcada_q21_preenche'):
        for sub, idx, d in M[nome]['tris']:
            n = normal(d)
            if n[1] > 0.3: continue
            c = Point(d[:, 0].mean(), d[:, 2].mean()); t = linha.project(c)
            if linha.distance(c) > RAIO_APAGA or t < 0.01 or t > L - 0.01 or d[:, 1].min() < -0.1 or d[:, 1].max() > 0.2: continue
            rem.append((nome, sub, idx, d[0, :3])); apagadas[nome] = apagadas.get(nome, 0) + 1
            far = max(linha.distance(Point(p[0], p[2])) for p in d)
            if far > 0.7: info.setdefault('apagada_longe', []).append([nome, sub, idx, far])
    # ---- 1b) guia antiga ESCONDIDA atrás/embaixo da calçada da esquina (LEI: peça nova substitui a velha, nenhuma sobra atrás nem
    #      embaixo): face de guia vertical (y −0,08…0,15) na caixa da esquina com topo de calçada (0,15) dos DOIS lados a 5 cm.
    #      Guia com rua de um lado (visível, de outra rua) fica.
    topos_calc = unary_union([tri_poly(d) for nome in ('Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25', 'Calcada_q21_preenche')
                              for sub, idx, d in M[nome]['tris'] if normal(d)[1] > 0.9 and abs(d[0, 1] - YT) < 0.002])
    ja = set((r[0], r[1], r[2]) for r in rem); escondidas = {}
    for nome in ('Calcadas', 'Calcada_quadra_20', 'Calcada_quadra_21', 'Calcada_quadra_25'):
        for sub, idx, d in M[nome]['tris']:
            if (nome, sub, idx) in ja: continue
            n = normal(d)
            if np.linalg.norm(n) < 0.5 or abs(n[1]) > 0.3 or d[:, 1].min() < -0.1 or d[:, 1].max() > 0.2: continue
            cx_, cz_ = d[:, 0].mean(), d[:, 2].mean()
            if not (X0 + 0.02 < cx_ < 286.5 and 462 < cz_ < 498): continue
            h = np.array([n[0], n[2]]); h = h / np.linalg.norm(h)
            amos = [(d[a_, 0] * w0 + d[b_, 0] * (1 - w0), d[a_, 2] * w0 + d[b_, 2] * (1 - w0)) for a_ in range(3) for b_ in range(3) if a_ < b_ for w0 in (0.02, 0.25, 0.5, 0.75, 0.98)]
            if nome == 'Calcadas' and all(topos_calc.contains(Point(x_ + sg * 0.05 * h[0], z_ + sg * 0.05 * h[1])) or linha.distance(Point(x_, z_)) < 0.03
                                          for x_, z_ in amos for sg in (1, -1)):   # só a guia velha (submalha 4); a que encosta na linha nova também
                rem.append((nome, sub, idx, d[0, :3])); escondidas[nome] = escondidas.get(nome, 0) + 1
                info.setdefault('escondidas_lista', []).append([nome, round(d[:, 0].min(), 2), round(d[:, 0].max(), 2), round(d[:, 2].min(), 2), round(d[:, 2].max(), 2)])
    info['escondidas_apagadas'] = escondidas
    # ---- 2) guia nova
    nrm = np.c_[-T[:, 1], T[:, 0]]
    nrm = nrm / np.linalg.norm(nrm, axis=1)[:, None]
    for i in range(len(P) - 1):
        q = []
        for j in (i, i + 1):
            n3 = (nrm[j, 0], 0.0, nrm[j, 1]); t3 = (T[j, 0], 0.0, T[j, 1])
            q.append([((P[j, 0], YT, P[j, 1]), n3, (U[j], YT), t3), ((P[j, 0], YB, P[j, 1]), n3, (U[j], YB), t3)])
        (a_t, a_b), (b_t, b_b) = q
        fn = np.array([nrm[i, 0] + nrm[i + 1, 0], 0, nrm[i, 1] + nrm[i + 1, 1]])
        for tri in ([a_t, b_t, a_b], [a_b, b_t, b_b]):
            pa, pb, pc = [np.array(v[0]) for v in tri]
            if np.dot(np.cross(pb - pa, pc - pa), fn) < 0: tri = [tri[0], tri[2], tri[1]]
            novos.append(('Calcadas', 4, tri))
    # ---- 3) e 4) topos: calçada (fica fora de R) e asfalto (fica dentro de R)
    grupos = {'calcada': [('Calcada_quadra_20', None), ('Calcada_quadra_21', None), ('Calcada_quadra_25', None), ('Calcada_q21_preenche', None)],
              'asfalto': [('Asfalto', None)]}
    medida = {}
    for grupo, malhas in grupos.items():
        corte = ZR if grupo == 'calcada' else ZS
        enche_alvo = (ZS if grupo == 'calcada' else ZR).intersection(faixa)
        ficam = {}; mapas = {}; subs = {}; ys = {}
        for nome, _ in malhas:
            topos = [(sub, idx, d) for sub, idx, d in M[nome]['tris'] if normal(d)[1] > 0.9]
            if not topos: continue
            Pt = np.vstack([d for _, _, d in topos]); Aa = np.c_[Pt[:, 0], Pt[:, 2], np.ones(len(Pt))]
            cu = np.linalg.lstsq(Aa, Pt[:, 6], rcond=None)[0]; cv = np.linalg.lstsq(Aa, Pt[:, 7], rcond=None)[0]
            mapas[nome] = (lambda cu, cv: (lambda x, z: (cu[0] * x + cu[1] * z + cu[2], cv[0] * x + cv[1] * z + cv[2])))(cu, cv)
            ys[nome] = float(np.median(Pt[:, 1])); subs[nome] = max(set(t[0] for t in topos), key=[t[0] for t in topos].count)
            lst = []
            for sub, idx, d in topos:
                tp = tri_poly(d)
                if not tp.intersects(corte) or tp.intersection(corte).area < 1e-10: lst.append(tp); continue
                assert abs(d[:, 1].max() - d[:, 1].min()) < 1e-5, 'topo inclinado na esquina: não previsto'
                rem.append((nome, sub, idx, d[0, :3])); resto = tp.difference(corte)
                for c in triangular(resto): novos.append((nome, sub, tri_topo(c, d[0, 1], mapas[nome]))); lst.append(Polygon(c))
            ficam[nome] = lst
        uni = unary_union([p for l in ficam.values() for p in l])
        falta = enche_alvo.difference(uni)
        nenche = 0
        for c in triangular(falta):
            cen = Polygon(c).centroid
            dono = min(ficam, key=lambda nm: min((p.distance(cen) for p in ficam[nm]), default=9e9))
            novos.append((dono, subs[dono], tri_topo(c, ys[dono], mapas[dono]))); nenche += 1
        medida[grupo] = dict(area_enchida_mm2=falta.area * 1e6, tri_enchidos=nenche, area_cortada_mm2=sum(tri_poly(d).intersection(corte).area for nome, _ in malhas for sub, idx, d in M[nome]['tris'] if normal(d)[1] > 0.9) * 1e6)
    info['apagadas'] = apagadas; info['medida_gerador'] = medida; info['n_rem'] = len(rem); info['n_novos'] = len(novos)
    with open(arq_out, 'w', encoding='utf-8') as f:
        for nome, sub, idx, p in rem: f.write('R|%s|%d|%d|%r,%r,%r\n' % (M[nome]['caminho'], sub, idx, float(p[0]), float(p[1]), float(p[2])))
        for nome, sub, tri in novos:
            f.write('N|%s|%d' % (M[nome]['caminho'], sub))
            for pos, n3, uv, t3 in tri: f.write('|' + ','.join(repr(float(x)) for x in (*pos, *n3, *uv, *t3)))
            f.write('\n')
    json.dump(dict(info=info, P=P.tolist()), open(arq_curva, 'w'), indent=1, default=float)
    print(json.dumps(info, indent=1, default=float)[:3000])

if __name__ == '__main__': principal(*sys.argv[1:4])
