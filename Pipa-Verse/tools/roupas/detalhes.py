# 29/10/2026 — peças costuradas por cima da roupa (vista, bolsos, lapelas, platinas, faixas refletivas, etiqueta, botões,
# cordão). Cada peça é uma ilha da MESMA malha (o Genies pede 1 malha só): grade projetada na superfície da roupa,
# levantada pela espessura do pano e com a borda dobrada até encostar na roupa (sem fresta, sem ficar por dentro).
import bmesh, numpy as np
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree


def bvh(bm):
    bm.normal_update()
    return BVHTree.FromBMesh(bm)


def _fora(n, p):
    """Normal virada para fora do corpo (o eixo do corpo passa por x=0, y=0.03)."""
    rad = Vector((p.x, p.y - 0.03, 0.0))
    return n if n.dot(rad) >= 0 or rad.length < 1e-6 else -n


def grade(bm, alvo, origens, direcoes, eleva, borda=0.0002, tag=None, fechar_u=False, mascara=None):
    """origens/direcoes: matriz nu x nv de raios (Vector). Gruda a grade em 'alvo' (BVH) a 'eleva' da superfície e faz a
    parede da borda descendo até 'borda' da superfície. mascara(u, v) -> bool recorta a grade (ex.: escudo).
    Devolve a grade de BMVerts (nu x nv) e os pontos da superfície."""
    nu, nv = len(origens), len(origens[0])
    vs = [[None] * nv for _ in range(nu)]; sup = [[None] * nv for _ in range(nu)]
    falhou = []
    for i in range(nu):
        for j in range(nv):
            h = alvo.ray_cast(origens[i][j], direcoes[i][j], 1.0)
            if h[0] is None:
                for dd in (Vector((0.0004, 0, 0)), Vector((-0.0004, 0, 0)), Vector((0, 0, 0.0004)), Vector((0, 0, -0.0004))):
                    h = alvo.ray_cast(origens[i][j] + dd, direcoes[i][j], 1.0)
                    if h[0] is not None: break
            if h[0] is None: falhou.append((i, j)); sup[i][j] = None; continue
            p = h[0]; n = h[1] if h[1].dot(direcoes[i][j]) < 0 else -h[1]
            sup[i][j] = (p, n)
    # raio que escapou (fresta entre faces): vale a média dos vizinhos que acertaram — nunca o ponto mais perto qualquer
    # (29/10: o "mais perto" puxava um canto da etiqueta para as costas, aresta de 13 cm)
    for _ in range(nu + nv):
        if not falhou: break
        resto = []
        for (i, j) in falhou:
            viz = [sup[a][b] for a, b in ((i - 1, j), (i + 1, j), (i, j - 1), (i, j + 1)) if 0 <= a < nu and 0 <= b < nv and sup[a][b] is not None]
            if viz:
                p = sum((x[0] for x in viz), Vector()) / len(viz); n = sum((x[1] for x in viz), Vector()).normalized()
                hn = alvo.find_nearest(p); sup[i][j] = (hn[0] if hn[0] is not None else p, n)
            else: resto.append((i, j))
        falhou = resto
    for i in range(nu):
        for j in range(nv):
            p, n = sup[i][j]
            vs[i][j] = bm.verts.new(p + n * eleva)
    faces = []
    for i in range(nu - 1 + (1 if fechar_u else 0)):
        i2 = (i + 1) % nu
        for j in range(nv - 1):
            if mascara and not mascara((i + 0.5) / (nu - 1), (j + 0.5) / (nv - 1)): continue
            faces.append(bm.faces.new((vs[i][j], vs[i2][j], vs[i2][j + 1], vs[i][j + 1])))
    usados = set(v for f in faces for v in f.verts)
    for i in range(nu):
        for j in range(nv):
            if vs[i][j] not in usados: bm.verts.remove(vs[i][j]); vs[i][j] = None
    # parede: cada aresta de borda da peça desce até a roupa
    idx = {vs[i][j]: (i, j) for i in range(nu) for j in range(nv) if vs[i][j] is not None}
    baixo = {}
    paredes = []
    for f in faces:
        for e in f.edges:
            if len([g for g in e.link_faces]) != 1: continue
            a, b = e.verts
            if f.normal_flip if False else False: pass
            loop = [l for l in f.loops if l.edge == e][0]
            a, b = loop.vert, loop.link_loop_next.vert
            for v in (a, b):
                if v not in baixo:
                    p, n = sup[idx[v][0]][idx[v][1]]; baixo[v] = bm.verts.new(p + n * borda)
            paredes.append((b, a, baixo[a], baixo[b]))
    for q in paredes:
        try: faces.append(bm.faces.new(q))
        except ValueError: pass
    if tag:
        lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
        for f in faces: f[lay] = tag
    luv = bm.loops.layers.uv.get('local') or bm.loops.layers.uv.new('local')
    for f in faces:
        for l in f.loops:
            k = idx.get(l.vert)
            if k is None:                       # vértice da parede: usa o de cima correspondente
                cima = [a for a, b in baixo.items() if b == l.vert]
                k = idx.get(cima[0]) if cima else (0, 0)
            l[luv].uv = (k[0] / max(1, nu - (0 if fechar_u else 1)), k[1] / max(1, nv - 1))
    return vs, sup


def frente(x0, x1, z0, z1, nu, nv, y0=-0.4):
    """Raios de frente (−Y → +Y) numa janela x0..x1, z0..z1."""
    O = [[Vector((x0 + (x1 - x0) * i / (nu - 1), y0, z0 + (z1 - z0) * j / (nv - 1))) for j in range(nv)] for i in range(nu)]
    D = [[Vector((0, 1, 0))] * nv for _ in range(nu)]
    return O, D


def anel_tronco(z0, z1, nu, nv, c=(0.0, 0.03)):
    """Raios radiais de fora para dentro em volta do tronco (faixa que dá a volta)."""
    O, D = [], []
    for i in range(nu):
        a = 2 * np.pi * i / nu; d = Vector((np.cos(a), np.sin(a), 0))
        O.append([Vector((c[0], c[1], z0 + (z1 - z0) * j / (nv - 1))) + d * 0.5 for j in range(nv)])
        D.append([-d] * nv)
    return O, D


def anel_eixo(A, ax, s0, s1, nu, nv):
    """Raios radiais em volta de um eixo (braço/perna): A = ponto, ax = direção, s0..s1 ao longo do eixo."""
    ax = Vector(ax).normalized(); ref = Vector((0, 0, 1)) if abs(ax.z) < 0.9 else Vector((1, 0, 0))
    e1 = ax.cross(ref).normalized(); e2 = ax.cross(e1)
    O, D = [], []
    for i in range(nu):
        a = 2 * np.pi * i / nu; d = e1 * np.cos(a) + e2 * np.sin(a)
        O.append([Vector(A) + ax * (s0 + (s1 - s0) * j / (nv - 1)) + d * 0.3 for j in range(nv)])
        D.append([-d] * nv)
    return O, D


def botao(bm, alvo, p_ray, d_ray, raio=0.0062, alto=0.0028, seg=16, tag=None):
    """Botão de 4 furos em relevo: aro + cúpula, assentado na normal da roupa."""
    h = alvo.ray_cast(p_ray, d_ray, 1.0)
    if h[0] is None: return None
    p = h[0]; n = h[1] if h[1].dot(d_ray) < 0 else -h[1]
    t = n.orthogonal().normalized(); b = n.cross(t)
    aneis = [(raio * 0.9, 0.0002), (raio, alto * 0.45), (raio * 0.92, alto * 0.85), (raio * 0.55, alto), (raio * 0.18, alto * 0.95)]
    vs = []
    for r, z in aneis:
        vs.append([bm.verts.new(p + n * z + (t * np.cos(2 * np.pi * k / seg) + b * np.sin(2 * np.pi * k / seg)) * r) for k in range(seg)])
    topo = bm.verts.new(p + n * alto * 0.93)
    faces = []
    for a, c in zip(vs[:-1], vs[1:]):
        for k in range(seg):
            faces.append(bm.faces.new((a[k], a[(k + 1) % seg], c[(k + 1) % seg], c[k])))
    for k in range(seg): faces.append(bm.faces.new((vs[-1][k], vs[-1][(k + 1) % seg], topo)))
    if tag:
        lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
        for f in faces: f[lay] = tag
    luv = bm.loops.layers.uv.get('local') or bm.loops.layers.uv.new('local')
    for f in faces:
        for l in f.loops:
            d = l.vert.co - p; d = d - n * d.dot(n)
            l[luv].uv = (0.5 + d.dot(t) / (2 * raio), 0.5 + d.dot(b) / (2 * raio))
    return p, n


def tubo(bm, pontos, raio, seg=8, tag=None):
    """Tubo (cordão) ao longo de uma lista de pontos."""
    aneis = []; u = None
    for i, p in enumerate(pontos):
        a = pontos[max(0, i - 1)]; c = pontos[min(len(pontos) - 1, i + 1)]
        t = (c - a).normalized()
        # transporte paralelo: o anel não gira de um ponto para o outro (sem torção nem lascas)
        u = t.orthogonal().normalized() if u is None else (u - t * u.dot(t)).normalized()
        w = t.cross(u)
        aneis.append([bm.verts.new(p + (u * np.cos(2 * np.pi * k / seg) + w * np.sin(2 * np.pi * k / seg)) * raio) for k in range(seg)])
    faces = []
    for a, c in zip(aneis[:-1], aneis[1:]):
        for k in range(seg): faces.append(bm.faces.new((a[k], a[(k + 1) % seg], c[(k + 1) % seg], c[k])))
    for anel, ponta in ((aneis[0], pontos[0]), (aneis[-1], pontos[-1])):
        cv = bm.verts.new(ponta)
        for k in range(seg): faces.append(bm.faces.new((anel[k], anel[(k + 1) % seg], cv)))
    if tag:
        lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
        for f in faces: f[lay] = tag
    luv = bm.loops.layers.uv.get('local') or bm.loops.layers.uv.new('local')
    pos = {}
    for i, anel in enumerate(aneis):
        for k, v in enumerate(anel): pos[v] = (i / max(1, len(aneis) - 1), k / seg)
    for f in faces:
        for l in f.loops: l[luv].uv = pos.get(l.vert, (0.0, 0.0))
    return aneis


def faixa_corte(bm, centro, normal, d0, d1, eleva=0.0009, tag=2, filtro=None, tags_base=(0,)):
    """Faixa costurada feita DO PRÓPRIO TECIDO (29/10): corta a roupa em dois planos (distância d0 e d1 ao longo de 'normal'
    a partir de 'centro'), copia a fatia de faces entre eles, levanta a cópia 'eleva' pela normal e fecha as bordas com
    uma parede até o tecido. Fica colada na roupa, com borda reta, fechada em volta, sem raio errando nem fresta.
    filtro(co) -> bool limita a região (ex.: só a manga de um lado)."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    N = Vector(normal).normalized(); C0 = Vector(centro)
    def regiao(f):
        if f[lay] not in tags_base or (filtro is not None and not all(filtro(v.co) for v in f.verts)): return False
        if f[lay] != tags_base[0]:                       # peças costuradas (vista): só o tampo, nunca a parede lateral
            f.normal_update(); rad = Vector((f.calc_center_median().x, f.calc_center_median().y - 0.03, 0)).normalized()
            if abs(f.normal.dot(rad)) < 0.6: return False
        return True
    for d in (d0, d1):
        fs = [f for f in bm.faces if regiao(f)]
        es = list({e for f in fs for e in f.edges}); vs = list({v for f in fs for v in f.verts})
        bmesh.ops.bisect_plane(bm, geom=vs + es + fs, plane_co=C0 + N * d, plane_no=N)
    bm.faces.ensure_lookup_table()
    fatia = [f for f in bm.faces if regiao(f) and d0 - 1e-5 < (f.calc_center_median() - C0).dot(N) < d1 + 1e-5]
    if not fatia: return []
    bm.normal_update()
    nrm = {}
    for f in fatia:                                      # normal só das faces da fatia (a parede da vista entortava)
        for v in f.verts: nrm[v] = nrm.get(v, Vector()) + f.normal * f.calc_area()
    for v in nrm: nrm[v] = nrm[v].normalized()
    r = bmesh.ops.duplicate(bm, geom=fatia)
    vmap = r['vert_map']
    novas = [g for g in r['geom'] if isinstance(g, bmesh.types.BMFace)]
    for v0, v1 in vmap.items():
        if isinstance(v0, bmesh.types.BMVert) and v0 in nrm: v1.co = v0.co + nrm[v0] * eleva
    for f in novas: f[lay] = tag
    # parede: cada aresta de borda da cópia desce até a aresta original
    inv = {v1: v0 for v0, v1 in vmap.items() if isinstance(v0, bmesh.types.BMVert)}
    paredes = []
    for f in novas:
        for l in f.loops:
            e = l.edge
            if len([g for g in e.link_faces if g in set(novas)]) != 1: continue
            a, b = l.vert, l.link_loop_next.vert
            try:
                w = bm.faces.new((b, a, inv[a], inv[b])); w[lay] = tag; paredes.append(w)
            except (ValueError, KeyError): pass
    return novas + paredes


def passante(bm, alvo, ang_graus, z0, z1, larg=0.012, eleva=0.0032, tag=4, c=(0.0, 0.03)):
    """Passante do cinto: tira vertical presa no cós. Os 8 raios precisam bater perto uns dos outros (no mesmo lado do
    corpo); se algum escapar pela lateral (raio tangente) o ângulo anda 4° até achar (29/10: passante cruzava o corpo)."""
    for tentativa in range(8):
        a = np.radians(ang_graus + (tentativa // 2 + 1) * 4 * (1 if tentativa % 2 else -1) * (tentativa > 0))
        d = Vector((np.cos(a), np.sin(a), 0)); t = d.cross(Vector((0, 0, 1)))
        O = [[Vector((c[0], c[1], z0 + (z1 - z0) * j / 3)) + d * 0.3 + t * (-larg / 2 + larg * i) for j in range(4)] for i in range(2)]
        D = [[-d] * 4 for _ in range(2)]
        hits = [alvo.ray_cast(O[i][j], D[i][j], 0.5)[0] for i in range(2) for j in range(4)]
        if any(h is None for h in hits): continue
        m = sum(hits, Vector()) / len(hits)
        if max((h - m).length for h in hits) < 0.03:
            return grade(bm, alvo, O, D, eleva=eleva, tag=tag)
    return None


def faixa_refletiva(bm, centro, normal, d0, d1, eleva=0.0009, filtro=None, tags_base=(0,), limao=0.30):
    """Faixa refletiva de uniforme como na foto: limão / prata / limão (limão = 'limao' da largura em cada borda),
    cada listra feita do próprio tecido (peça 2 = limão, 12 = prata)."""
    w = d1 - d0; a = d0 + w * limao; b = d1 - w * limao
    faixa_corte(bm, centro, normal, d0, a, eleva=eleva, tag=2, filtro=filtro, tags_base=tags_base)
    faixa_corte(bm, centro, normal, a, b, eleva=eleva, tag=12, filtro=filtro, tags_base=tags_base)
    faixa_corte(bm, centro, normal, b, d1, eleva=eleva, tag=2, filtro=filtro, tags_base=tags_base)


def trancado(bm, pontos, raio=0.0015, afast=0.0021, passo=0.011, seg=6, tag=8):
    """Cordão trançado (como o da foto do policial): dois fios girando um em volta do outro ao longo do caminho
    (uma volta a cada 'passo'), com transporte paralelo do referencial (sem torção falsa)."""
    import math
    comp = [0.0]
    for a, b in zip(pontos[:-1], pontos[1:]): comp.append(comp[-1] + (b - a).length)
    u = None; fios = ([], [])
    for i, p in enumerate(pontos):
        a = pontos[max(0, i - 1)]; c = pontos[min(len(pontos) - 1, i + 1)]; t = (c - a).normalized()
        u = t.orthogonal().normalized() if u is None else (u - t * u.dot(t)).normalized(); w = t.cross(u)
        th = 2 * math.pi * comp[i] / passo
        for k, f in enumerate(fios):
            ang = th + k * math.pi
            f.append(p + (u * math.cos(ang) + w * math.sin(ang)) * afast)
    for f in fios: tubo(bm, f, raio, seg=seg, tag=tag)
