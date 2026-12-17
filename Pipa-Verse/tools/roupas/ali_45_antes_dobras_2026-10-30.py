# 30/10/2026 — conjuntos 4 e 5 do AliExpress (meninas, dança de rua). Arquivo SÓ destes conjuntos (não mexe nos módulos
# compartilhados: camisa/camiseta/blusa/calca/jeans/texturas são só importados).
#   Conjunto 4: regata cropped "dupla" (regata canelada de gola careca por baixo + regata larga por cima com decote aberto e
#               cava caída no ombro: a pele aparece numa fenda entre as duas no ombro) + calça cargo larga metalizada.
#   Conjunto 5: top xadrez faixa (tomara que caia reto) com alça frente-única de cordão vermelho + saia jeans de 2 babados.
# Cortes por campo escalar G(p) (G < 0 = sai): a aresta que atravessa G = 0 é dividida no ponto exato e a borda fica lisa.
import bpy, bmesh, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import camisa, camiseta
from camisa import lacos_borda, corpo_bvh


def smin(*vals, k=0.25):
    """Mínimo suave (une regiões de corte com quina arredondada; k em unidades de G ~ 3 cm)."""
    a = vals[0]
    for b in vals[1:]:
        h = max(k - abs(a - b), 0.0) / k
        a = min(a, b) - h * h * k * 0.25
    return a


def smax(a, b, k=0.25):
    return -smin(-a, -b, k=k)


def suave(t):
    t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)


# ------------------------------------------------------------------ corte pelo campo G
def refinar(bm, G, perto=0.5, voltas=2, minimo=0.005):
    """Divide as arestas perto da linha de corte (|G| < perto) para a borda sair lisa."""
    for _ in range(voltas):
        ed = [e for e in bm.edges if min(abs(G(v.co)) for v in e.verts) < perto and e.calc_length() > minimo]
        if not ed: break
        bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
        bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])


def cortar(bm, G):
    """Tira o que tem G < 0; a borda nova fica exatamente em G = 0 (interpolação linear na aresta). Faces que ainda tenham
    os dois lados depois de ligar os pontos são trianguladas e cortadas de novo (nenhuma ponta de fora sobra)."""
    vals = {v: G(v.co) for v in bm.verts}
    EPS = 1e-7
    for passo in range(4):
        novos = set(v for v in bm.verts if abs(vals[v]) <= EPS)
        for e in list(bm.edges):
            a, b = e.verts; ga, gb = vals[a], vals[b]
            if not ((ga < -EPS and gb > EPS) or (ga > EPS and gb < -EPS)): continue
            t = ga / (ga - gb)
            if t < 0.06:   a.co = a.co.lerp(b.co, t); vals[a] = 0.0; novos.add(a); continue
            if t > 0.94:   b.co = a.co.lerp(b.co, t); vals[b] = 0.0; novos.add(b); continue
            ne, nv = bmesh.utils.edge_split(e, a, t)
            vals[nv] = 0.0; novos.add(nv)
        for f in list(bm.faces):
            vs = [v for v in f.verts if v in novos]
            if len(vs) == 2 and not any(e.other_vert(vs[0]) == vs[1] for e in vs[0].link_edges):
                try: bmesh.ops.connect_verts(bm, verts=vs)
                except Exception: pass
        mistas = [f for f in bm.faces if min(vals[v] for v in f.verts) < -EPS and max(vals[v] for v in f.verts) > EPS]
        if not mistas: break
        bmesh.ops.triangulate(bm, faces=mistas)
    fora = [f for f in bm.faces if min(vals[v] for v in f.verts) < -EPS
            or (max(vals[v] for v in f.verts) <= EPS and G(f.calc_center_median()) < 0)]
    bmesh.ops.delete(bm, geom=fora, context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.0006)
    ilhas_pequenas(bm)


def ilhas_pequenas(bm, minimo=0.25):
    """Tira pedaços soltos (ilhas com menos de 'minimo' da maior)."""
    vistos = set(); ilhas = []
    for f0 in bm.faces:
        if f0 in vistos: continue
        pilha = [f0]; ilha = []; vistos.add(f0)
        while pilha:
            f = pilha.pop(); ilha.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in vistos: vistos.add(g); pilha.append(g)
        ilhas.append(ilha)
    if len(ilhas) < 2: return
    mx = max(len(i) for i in ilhas)
    fora = [f for i in ilhas if len(i) < mx * minimo for f in i]
    if fora:
        bmesh.ops.delete(bm, geom=fora, context='FACES')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')


def alisar_borda(bm, sup, voltas=6, filtro=None):
    """Borda aberta sem serrilhado: média ao longo do laço e de volta na superfície original (BVH 'sup')."""
    for l in lacos_borda(bm):
        if filtro and not filtro(l): continue
        n = len(l)
        fechado = any(e.other_vert(l[0]) == l[-1] for e in l[0].link_edges)
        for _ in range(voltas):
            cs = [v.co.copy() for v in l]
            for i in range(n):
                if not fechado and i in (0, n - 1): continue
                c = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
                h = sup.find_nearest(c); l[i].co = h[0] if h[0] is not None else c


def relaxar_perto_borda(bm, sup, dist=0.012, voltas=4):
    """Malha regular junto da borda (sem triângulo fino): Laplaciano nos vértices de dentro, de volta na superfície."""
    from mathutils.kdtree import KDTree
    bd = [v for v in bm.verts if v.is_boundary]
    kd = KDTree(len(bd)); [kd.insert(v.co, i) for i, v in enumerate(bd)]; kd.balance()
    vs = [v for v in bm.verts if not v.is_boundary and kd.find(v.co)[2] < dist]
    for _ in range(voltas):
        nv = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5) for v in vs}
        for v, c in nv.items():
            h = sup.find_nearest(c); v.co = h[0] if h[0] is not None else c


def faces_viradas(bm, corpo):
    bm.normal_update(); out = []
    lay = bm.faces.layers.int.get('peca')
    for f in bm.faces:
        if lay is not None and f[lay] != 0: continue
        c = f.calc_center_median(); h = corpo.find_nearest(c)
        if h[0] is None: continue
        out.append((f, f.normal.dot((c - h[0]).normalized())))
    sinal = 1 if sum(1 for f, d in out if d > 0) > len(out) / 2 else -1
    return [f for f, d in out if d * sinal < -0.2]


def desvirar(bm, voltas=6):
    """Faces dobradas (normal contra a das vizinhas) junto da borda: os vértices de dentro vão para a média dos vizinhos."""
    corpo = corpo_bvh(); n0 = None
    global VIRADAS
    for _ in range(voltas):
        ruins = faces_viradas(bm, corpo); VIRADAS = [tuple(round(c, 3) for c in f.calc_center_median()) for f in ruins]
        if n0 is None: n0 = len(ruins)
        if not ruins: break
        vs = {v for f in ruins for v in f.verts}
        for v in vs:
            viz = [e.other_vert(v).co for e in v.link_edges]
            if v.is_boundary:
                bv = [e.other_vert(v).co for e in v.link_edges if e.is_boundary]
                v.co = v.co.lerp(sum(bv, Vector()) / len(bv), 0.5)
            else:
                v.co = sum(viz, Vector()) / len(viz)
    return n0, len(faces_viradas(bm, corpo))


def bvh_bm(bm):
    bm.normal_update(); return BVHTree.FromBMesh(bm)


def copia_bm(bm):
    me = bpy.data.meshes.new('_tmp'); bm.to_mesh(me); b2 = bmesh.new(); b2.from_mesh(me); bpy.data.meshes.remove(me); return b2


def juntar(bms):
    me = bpy.data.meshes.new('_tmpj'); out = bmesh.new()
    for b in bms:
        b.to_mesh(me); out.from_mesh(me)
    bpy.data.meshes.remove(me); return out


def retag(bm, mapa):
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for f in bm.faces: f[lay] = mapa.get(f[lay], f[lay])


# ------------------------------------------------------------------ conjunto 4: regata dupla
# medidas tiradas das fotos (4/2, 4/3, 4/7): gola careca de ribana 1 cm; regata de baixo com alça de ~4,5 cm; regata de cima
# com decote raso (2,5 cm abaixo da gola no meio da frente) subindo até 12,5 cm do meio no ombro e cava caída no ponto do
# ombro (alça de cima ~4 cm); fenda de pele entre as duas no ombro; barra reta canelada acima do umbigo.
REG = dict(camiseta.BASICA, ref='A4_Ref_babylook_0_roupa', z_barra_ref=0.912, manga=0.35, min_lt1=0.004, min_corpo=0.005,
           alisar=6, alt_gola=0.010, esp_gola=0.0026, pique=0.0, folga_pescoco=0.005)
REG_INT = dict(REG, z_barra=0.952,
               x_braco=0.150, x_lado=0.130, cava=dict(yc=0.035, zc=1.115, ry=0.082, rz=0.098, xs_bot=0.090, xs_top=0.088, z_t0=1.05, z_t1=1.12))
REG_EXT = dict(REG, z_barra=0.945, folga_ext=0.0040, x_braco=0.172, x_lado=0.134,
               cava=dict(yc=0.035, zc=1.105, ry=0.078, rz=0.090, xs_bot=0.095, xs_top=0.168, z_t0=1.035, z_t1=1.095),
               decote=dict(xa=0.088, sobe=0.026, z0f=1.120, z0c=1.134, x_fenda=0.101, fenda=0.030, z_fenda=1.098, z_topo=1.170))


def g_cava(C):
    def g(p):
        ax = abs(p.x)
        xs = C['xs_bot'] + (C['xs_top'] - C['xs_bot']) * suave((p.z - C['z_t0']) / (C['z_t1'] - C['z_t0']))
        ov = ((p.y - C['yc']) / C['ry']) ** 2 + ((p.z - C['zc']) / C['rz']) ** 2
        # tira se (ax > xs) e (dentro do oval): G = max(xs - ax, ov - 1) em unidades de ~3 cm
        return smax((xs - ax) / 0.03, (np.sqrt(ov) - 1.0) * C['rz'] / 0.03)
    return g


def g_decote(D):
    """Decote da regata de cima (fotos 4/2, 4/3, 4/7): canoa rasa ~2,5 cm abaixo da gola careca, subindo até a alça da regata
    de baixo, e no ombro uma FENDA em V (pele aparecendo) entre a alça de baixo e a alça larga de cima, que cai no ponto do
    ombro. Frente e costas iguais (costas um pouco mais altas)."""
    def g(p):
        ax = abs(p.x); w = suave((p.y - 0.00) / 0.06)          # 0 frente .. 1 costas
        z0 = D['z0f'] + (D['z0c'] - D['z0f']) * w; z1 = z0 + D['sobe']
        X = 0.0 if p.z <= z0 else D['xa'] * min(1.0, (p.z - z0) / (z1 - z0)) ** 0.5
        if p.z > z1: X = D['xa'] + (p.z - z1) * 2.0
        g_canoa = (ax - X) / 0.03
        larg = D['fenda'] * suave((p.z - D['z_fenda']) / (D['z_topo'] - D['z_fenda'])) * (1 - suave((p.y - 0.03) / 0.03))
        g_fenda = (abs(ax - D['x_fenda']) - larg / 2) / 0.03 if larg > 1e-5 else 1.0
        return smin(g_canoa, g_fenda, k=0.12)
    return g


def g_axila(p, x_lado, z_max=1.06):
    """Pano entre o braço e o tronco abaixo da cava (resto da manga da guia): sai tudo além do lado do tronco."""
    return smax((x_lado - abs(p.x)) / 0.03, (p.z - z_max) / 0.03)


def casca_regata(P):
    bm = camisa.base(P)
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    return bm


def regata_pre(P=REG_INT):
    """Casca da regata de baixo com a gola careca, antes das cavas (a de cima nasce desta, por fora)."""
    bm = casca_regata(P)
    camiseta.gola_careca(bm, P)                           # gola careca de ribana (tag 9)
    camiseta.alisar_ombro(bm, P)
    return bm


def regata_int(bm, P=REG_INT):
    sup = bvh_bm(bm)
    Gc = g_cava(P['cava']); G = lambda p: smin(Gc(p), (P['x_braco'] - abs(p.x)) / 0.03, g_axila(p, P['x_lado']))
    refinar(bm, G, perto=0.6, voltas=2)
    cortar(bm, G)
    alisar_borda(bm, sup, voltas=3, filtro=lambda l: min(abs(v.co.x) for v in l) > 0.05)
    relaxar_perto_borda(bm, sup, voltas=6)
    return bm


def regata_ext(pre, P=REG_EXT):
    """Regata de cima = cópia da de baixo (sem a gola) 'folga_ext' por fora dela, pela normal: nunca se cruzam."""
    bm = copia_bm(pre)
    lay = bm.faces.layers.int.get('peca')
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f[lay] == 9], context='FACES')
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    bm.normal_update(); corpo = corpo_bvh()
    novo = {}
    for v in bm.verts:
        n = v.normal.copy(); h = corpo.find_nearest(v.co)
        if h[0] is not None and n.dot(v.co - h[0]) < 0: n = -n
        novo[v] = v.co + n * P['folga_ext']
    for v, c in novo.items(): v.co = c
    sup = bvh_bm(bm)
    Gc, Gd = g_cava(P['cava']), g_decote(P['decote'])
    G = lambda p: smin(Gc(p), Gd(p), (P['x_braco'] - abs(p.x)) / 0.03, g_axila(p, P['x_lado']))
    refinar(bm, G, perto=0.6, voltas=2)
    cortar(bm, G)
    alisar_borda(bm, sup, voltas=3, filtro=lambda l: sum(v.co.z for v in l) / len(l) > 0.98)
    relaxar_perto_borda(bm, sup, voltas=6)
    print('  faces viradas:', desvirar(bm))
    return bm


def bainhas(bm, P, tag_barra=10):
    """Barra de baixo (reta) e bainha dobrada nas cavas/decote (borda com espessura)."""
    lay = bm.faces.layers.int.get('peca')
    for l in lacos_borda(bm):
        if any(f[lay] == 9 for v in l for f in v.link_faces): continue      # gola de ribana (já tem dobra)
        z = sum(v.co.z for v in l) / len(l)
        if z < 0.99 and max(v.co.z for v in l) < P['z_barra'] + 0.02:
            for _ in range(8):
                cs = [v.co.copy() for v in l]; n = len(l)
                for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
            for v in l: v.co.z = P['z_barra']
            camisa.barra_horizontal(bm, l, esp=0.0024, fundo=0.016, tag=tag_barra)
        else:
            bainha_lisa(bm, l, comp=0.008, esp=0.0022)


def bainha_lisa(bm, laco, comp=0.008, esp=0.0022, tag=10, corpo=None):
    """Dobra da borda para dentro (espessura), robusta: normal = para fora do corpo (pele mais perto), tangente alisada ao
    longo do laço e direção para o lado do pano (vizinhos de dentro). Sem espinho em borda irregular."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    corpo = corpo or corpo_bvh(); n = len(laco)
    fechado = any(e.other_vert(laco[0]) == laco[-1] for e in laco[0].link_edges)
    N = []
    for v in laco:
        h = corpo.find_nearest(v.co); d = (v.co - h[0]) if h[0] is not None else Vector((v.co.x, v.co.y - 0.03, 0))
        N.append(d.normalized())
    for _ in range(4): N = [(N[i - 1] + N[i] * 2 + N[(i + 1) % n]).normalized() for i in range(n)]
    D = []
    for i, v in enumerate(laco):
        a, b = laco[(i - 2) % n].co, laco[(i + 2) % n].co
        if not fechado: a, b = laco[max(0, i - 2)].co, laco[min(n - 1, i + 2)].co
        t = (b - a); t = (t - N[i] * t.dot(N[i])).normalized()
        d = N[i].cross(t)
        dentro = [e.other_vert(v).co for e in v.link_edges if not e.is_boundary]
        ref = (sum(dentro, Vector()) / len(dentro) - v.co) if dentro else -N[i]
        if d.dot(ref) < 0: d = -d
        D.append(d)
    for _ in range(3): D = [(D[i - 1] + D[i] * 2 + D[(i + 1) % n]).normalized() for i in range(n)]
    pos = [v.co + D[i] * comp - N[i] * esp for i, v in enumerate(laco)]
    for _ in range(6):                                    # fileira de dentro lisa (sem dente de serra)
        pos = [pos[i] if (not fechado and i in (0, n - 1)) else (pos[i - 1] + pos[i] * 2 + pos[(i + 1) % n]) / 4 for i in range(n)]
    novos = [bm.verts.new(p) for p in pos]
    for i in range(n if fechado else n - 1):
        j = (i + 1) % n
        try: f = bm.faces.new((laco[j], laco[i], novos[i], novos[j])); f[lay] = tag
        except ValueError: pass
        e = bm.edges.get((laco[i], laco[j]))
        if e: e.smooth = False
    return novos


# ------------------------------------------------------------------ texturas (configs próprias para texturas.fazer)
def cfgs_texturas():
    import texturas as tx
    MA = tx.RAIZ + "/Roupas/Meninas/arte/"
    def regata(cor, arte):
        return dict(tecido='cotton_jersey', tile=0.05, var=0.25, forca_trama=0.45, rugas=0.30,
                    cores={0: cor, 1: cor, 9: cor, 10: cor}, rug={0: 0.82, 1: 0.84, 9: 0.84, 10: 0.84},
                    linha=cor, pesponto=0.0, sem_pesponto=[0, 1, 9, 10],
                    canelado=dict(passo=0.0030, tags=(0, 1, 9, 10), forca=0.75),
                    estampas=[dict(arq=MA + arte, caixa=(-0.090, 0.090, 0.975, 1.115), tags=(0,))])
    def calca(cor, linha):
        return dict(tecido='terlenka', tile=0.10, var=0.18, forca_trama=0.30, rugas=0.45, rugas_escala=18.0,
                    cores={0: cor, 3: cor, 4: cor, 5: cor, 6: cor, 10: cor, 7: tx.lin('#161616'), 8: tx.lin('#1C1C1C')},
                    rug={0: 0.30, 3: 0.34, 4: 0.30, 5: 0.30, 6: 0.30, 10: 0.32, 7: 0.45, 8: 0.70},
                    metal={0: 0.55, 4: 0.55, 5: 0.55, 6: 0.55, 10: 0.5, 3: 0.5},
                    linha=linha, pesponto=0.0, sem_pesponto=[7, 8], canelado=dict(passo=0.0045, tags=(3,), forca=0.25))
    VM = tx.lin('#E3232C'); BR = tx.lin('#F3F1EC'); DEN = tx.lin('#6C8BB4')
    top5 = dict(tecido='stretch_poplin', tile=0.30, var=0.30, forca_trama=0.5, rugas=0.35,
                cores={0: BR, 2: BR, 10: BR, 11: BR, 8: VM}, rug={0: 0.80, 2: 0.80, 10: 0.80, 11: 0.88, 8: 0.62},
                linha=tx.lin('#9AA9BC'), pesponto=0.5, sem_pesponto=[8, 11],
                sublim=dict(dir=MA, frente='A5_top_sublim.png', costas='A5_top_sublim_costas.png', caixa=(-0.15, 0.15, 0.93, 1.10), tags=(0, 2, 10), x_manga=5.0),
                canelado=dict(passo=0.0016, tags=(11,), forca=0.9))
    saia5 = dict(tecido='denim_fabric_03', tile=0.10, var=0.55, forca_trama=0.9, rugas=0.6,
                 cores={0: DEN, 3: DEN, 5: DEN, 10: DEN, 20: DEN, 21: DEN, 7: tx.lin('#B8BBBF')},
                 rug={0: 0.88, 3: 0.88, 7: 0.30}, metal={7: 1.0}, linha=tx.lin('#C99A55'), pesponto=1.0, sem_pesponto=[7],
                 canelado=dict(passo=0.0050, tags=(3,), forca=0.5))
    malha = lambda c: dict(tecido='knitted_fleece', tile=0.05, var=0.3, forca_trama=0.7, rugas=0.4, cores={0: c, 10: c},
                           rug={0: 0.90, 10: 0.90}, linha=c, pesponto=0.0, sem_pesponto=[0, 10])
    cinto = dict(tecido='stretch_poplin', tile=0.20, var=0.3, forca_trama=0.5, rugas=0.3, cores={0: VM}, rug={0: 0.70},
                 linha=tx.lin('#B5141C'), pesponto=0.6)
    def nylon(cor, cordao):
        return dict(tecido='terlenka', tile=0.10, var=0.25, forca_trama=0.4, rugas=0.5, rugas_escala=18.0,
                    cores={0: cor, 3: cor, 5: cor, 6: cor, 10: cor, 7: tx.lin('#202020'), 8: cordao},
                    rug={0: 0.62, 3: 0.75, 5: 0.62, 6: 0.62, 10: 0.64, 7: 0.45, 8: 0.80},
                    linha=cor, pesponto=0.7, sem_pesponto=[7, 8], canelado=dict(passo=0.0045, tags=(3,), forca=0.3))
    C7 = dict(CARGO7_VERMELHA=nylon(tx.lin('#B3182A'), tx.lin('#ECEAE4')), CARGO7_PRETA=nylon(tx.lin('#1C1D20'), tx.lin('#ECEAE4')),
              CARGO7_CINZA=nylon(tx.lin('#6E7278'), tx.lin('#ECEAE4')))
    lenco = dict(tecido='stretch_poplin', tile=0.20, var=0.3, forca_trama=0.5, rugas=0.4, cores={0: BR, 10: BR}, rug={0: 0.85, 10: 0.85},
                 linha=tx.lin('#5A0E12'), pesponto=0.4,
                 sublim=dict(dir=MA, frente='A5_lenco_xadrez.png', costas='A5_lenco_xadrez.png', caixa=(-0.13, 0.13, 1.20, 1.52), tags=(0, 10), x_manga=5.0))
    return dict(**C7, LENCO5=lenco, TOP5=top5, SAIA5=saia5, LUVA_PRETA=malha(tx.lin('#151515')), LUVA_BRANCA=malha(tx.lin('#EDEDEA')),
                POLAINA=malha(tx.lin('#7E1420')), CINTO5=cinto,
                CALCA_PINK=calca(tx.lin('#E2186F'), tx.lin('#B80F55')), CALCA_AZUL=calca(tx.lin('#1597CC'), tx.lin('#0C6F99')),
                REG_PRETA=regata(tx.lin('#141414'), 'A4_regata_preta.png'),
                REG_BRANCA=regata(tx.lin('#ECECE8'), 'A4_regata_branca.png'))


def regata_final(nome='A4_Regata_Preta', col='A4_Regata'):
    pre = regata_pre()
    be = regata_ext(pre); bainhas(be, REG_EXT)
    bi = regata_int(pre); bainhas(bi, REG_INT)
    retag(bi, {0: 1})                                      # pano da regata de baixo = 1 (sem estampa)
    bm = juntar([bi, be])
    return camisa.objeto(nome, bm, col, (0.05, 0.05, 0.05, 1))



# ------------------------------------------------------------------ conjunto 4: calça cargo larga metalizada
# Fotos 4/2, 4/9: cós de elástico franzido (~3,5 cm) na cintura, quadril folgado, pernas MUITO largas e retas até o chão
# (cada perna ~22 cm de largura de frente), bolso cargo com aba na lateral da coxa (z 0,43-0,58) com ponteira de cordão,
# prega horizontal no joelho (costura com o pano embolando por cima) e o pano todo amassado (paraquedas).
import calca, jeans, shorts
from calca import PERNA

CARGO = dict(z_cos=0.828, folga=0.006, z_coxa=0.56, z_barra=0.030, r_coxa=0.064, r_barra=0.056, vao_entre_pernas=0.004,
             cos=0.034,
             perna=dict(x_in=0.009, x_out=0.196, y_f=-0.064, y_c=0.124, z_cheia=0.60, z_ini=0.73),
             folga_quadril=0.026, folga_cintura=0.010,
             prega=dict(z=0.400, alto=0.007, fundo=0.004),
             rugas=dict(amp=0.0050, onda=0.062),
             bolso=dict(z0=0.425, z1=0.540, larg=0.118, aba_z1=0.582, y=0.030))


def _perna_alvo(P, lado, th, z):
    """Ponto da seção larga (superelipse da perna) no ângulo th (0 = lado de fora, pi = entreperna)."""
    G = P['perna']
    cx = (G['x_in'] + G['x_out']) / 2; a = (G['x_out'] - G['x_in']) / 2
    cy = (G['y_f'] + G['y_c']) / 2; b = (G['y_c'] - G['y_f']) / 2
    afina = 1.0 + 0.06 * suave((0.42 - z) / 0.38)                 # abre um pouco até a barra (foto 4/9)
    if P.get('punho'):                                              # item 7: barra franzida pelo cordão
        afina = 1.0 + 0.03 * suave((0.42 - z) / 0.25) - 0.20 * suave((0.13 - z) / 0.10)
    c, s = np.cos(th), np.sin(th)
    e = 2.6
    k = (abs(c) ** e + abs(s) ** e) ** (-1 / e)
    return Vector((lado * (cx + a * afina * c * k), cy + b * afina * s * k, z))


def cargo_base(P=CARGO):
    bm = calca.base(P)
    ed = [e for e in bm.edges if all(v.co.z < 0.76 for v in e.verts)]
    bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    G = P['perna']
    for v in bm.verts:
        z = v.co.z
        if z > G['z_ini']:
            t = suave((P['z_cos'] - z) / (P['z_cos'] - 0.74))
            f = P['folga_cintura'] + (P['folga_quadril'] - P['folga_cintura']) * t
            d = Vector((v.co.x, v.co.y - 0.03, 0)); r = d.length
            if r > 1e-6: v.co += d / r * f * 0.8
            continue
        lado = 1 if v.co.x > 0 else -1
        c0 = Vector((PERNA[lado][0], PERNA[lado][1], z))
        th = np.arctan2(v.co.y - c0.y, (v.co.x - c0.x) * lado)
        alvo = _perna_alvo(P, lado, th, z)
        w = suave((G['z_ini'] - z) / (G['z_ini'] - G['z_cheia']))
        if abs(v.co.x) < 0.002 and z > 0.55: alvo.x = 0.0
        base = v.co.copy()
        d = Vector((base.x, base.y - 0.03, 0)); r = d.length
        if r > 1e-6: base += d / r * P['folga_quadril'] * 0.8
        v.co = base.lerp(alvo, w)
    import bermuda
    bermuda.separar_pernas(bm, folga=0.006, z_sep=0.62)
    for _ in range(10):
        nv = {}
        for v in bm.verts:
            if v.is_boundary: continue
            nv[v] = v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5)
        for v, c in nv.items(): v.co = c
    jeans.achatar_virilha(bm, min_pele=0.008)
    return bm


def cargo_rugas(bm, P=CARGO, semente=4):
    """Pano de paraquedas amassado: dobras quase horizontais/diagonais pela perna (mais fortes no joelho e na barra),
    prega costurada no joelho com o pano estufando por cima e o franzido do cós."""
    rng = np.random.default_rng(semente)
    fases = rng.uniform(0, 2 * np.pi, 8)
    R, K = P['rugas'], P['prega']
    G = P['perna']
    cx = (G['x_in'] + G['x_out']) / 2; cy = (G['y_f'] + G['y_c']) / 2
    for v in bm.verts:
        z = v.co.z
        if z > 0.70 or z < z_barra_cargo(v.co, P) + 0.004: continue
        lado = 1 if v.co.x > 0 else -1
        c = Vector((lado * cx, cy, z)); d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r; th = np.arctan2(d.y, d.x * lado)
        # dobras irregulares: 3 famílias de vincos inclinados (comprimentos 5-11 cm) com máscaras de baixa frequência
        u = th * 0.095                                               # ~ m em volta da perna
        f1 = np.sin(2 * np.pi * (z + 0.45 * u * lado) / 0.105 + fases[0])
        f2 = np.sin(2 * np.pi * (z - 0.60 * u) / 0.072 + fases[1] + 0.8 * np.sin(2 * np.pi * u / 0.21))
        f3 = np.sin(2 * np.pi * (z + 0.15 * u) / 0.052 + fases[2])
        m1 = 0.5 + 0.5 * np.sin(2 * np.pi * (u / 0.30 + z / 0.41) + fases[3])
        m2 = 0.5 + 0.5 * np.sin(2 * np.pi * (u / 0.23 - z / 0.33) + fases[4])
        m3 = 0.5 + 0.5 * np.sin(2 * np.pi * (u / 0.17 + z / 0.27) + fases[5])
        onda = f1 * m1 + 0.8 * f2 * m2 + 0.45 * f3 * m3
        onda = np.sign(onda) * abs(onda) ** 0.8                      # cristas mais marcadas, vales largos
        forte = 0.6 + 0.4 * suave((0.62 - z) / 0.20) + 0.4 * np.exp(-((z - K['z'] - 0.03) / 0.07) ** 2) + 0.6 * suave((0.15 - z) / 0.12)
        dr = R['amp'] * onda * forte
        if P.get('punho'):                                           # franzido vertical do cordão da barra
            fr = suave((0.11 - z) / 0.07)
            dr = dr * (1 - fr) + fr * 0.0060 * np.sin(22 * th + 3 * np.sin(5 * th))
        dr *= suave((0.70 - z) / 0.10)
        dz = z - K['z']
        frente_k = 0.5 + 0.5 * max(0.0, -np.sin(th))                     # prega mais funda na frente (como na foto)
        dr += frente_k * (K['alto'] * np.exp(-((dz - 0.016) / 0.016) ** 2) - K['fundo'] * np.exp(-(dz / 0.004) ** 2))
        nv = v.co + d * dr
        if nv.x * lado < 0.006: nv.x = lado * 0.006
        v.co = nv
    for v in bm.verts:
        if v.co.z < P['z_cos'] - P['cos'] - 0.09: continue
        d = Vector((v.co.x, v.co.y - 0.03, 0)); r = d.length
        if r < 1e-6: continue
        a = np.arctan2(d.y, d.x)
        no_cos = suave((v.co.z - (P['z_cos'] - P['cos'] - 0.005)) / 0.006)
        amp = 0.0016 * no_cos + 0.0030 * (1 - no_cos) * suave((v.co.z - (P['z_cos'] - P['cos'] - 0.09)) / 0.07)
        v.co += d / r * amp * np.sin((64 if no_cos > 0.5 else 30) * a)


def afundar_dobra(bm, tag=10, folga=0.0016, P=None):
    """A dobra interna da barra (tag 'tag') nunca aparece por fora: onde o pano amassado afunda mais que a dobra, a dobra
    vai para 'folga' por dentro do pano (medido na superfície do pano, normal virada para fora do corpo)."""
    lay = bm.faces.layers.int.get('peca'); corpo = corpo_bvh()
    t = bmesh.new(); m = {}
    for f in bm.faces:
        if f[lay] == tag: continue
        vv = []
        for v in f.verts:
            if v not in m: m[v] = t.verts.new(v.co)
            vv.append(m[v])
        try: t.faces.new(vv)
        except ValueError: pass
    pano = BVHTree.FromBMesh(t); t.free()
    dobra = {v for f in bm.faces if f[lay] == tag for v in f.verts if all(g[lay] == tag for g in v.link_faces)}
    n = 0
    for v in dobra:
        h = pano.find_nearest(v.co)
        if h[0] is None: continue
        if P is not None and h[0].z < 0.6:                          # perna: 'fora' = radial a partir do eixo da perna larga
            G = P['perna']; lado = 1 if h[0].x > 0 else -1
            fora = Vector((h[0].x - lado * (G['x_in'] + G['x_out']) / 2, h[0].y - (G['y_f'] + G['y_c']) / 2, 0))
        else:
            c = corpo.find_nearest(h[0]); fora = h[0] - c[0]
        nn = h[1] if h[1].dot(fora) >= 0 else -h[1]
        d = (v.co - h[0]).dot(nn)
        if d > -folga: v.co = v.co - nn * (d + folga); n += 1           # só na direção da normal (a dobra não se embola)
    return n


def z_barra_cargo(co, P):
    """Barra apoiada no peito do pé/tênis: atrás encosta no chão, na frente sobe (o pé e o calçado passam por baixo)."""
    return P['z_barra'] + P.get('sobe_frente', 0.055) * suave((0.02 - co.y) / 0.08)


def cargo_montar(P=CARGO):
    import detalhes as dt
    bm = cargo_base(P)
    ed = [e for e in bm.edges if all(v.co.z < 0.66 for v in e.verts) and e.calc_length() > 0.012]
    bmesh.ops.subdivide_edges(bm, edges=ed, cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    if not P.get('sem_costura_joelho'):
        bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['prega']['z']), plane_no=(0, 0, 1))
        for f in bm.faces:
            if f.calc_center_median().z < P['prega']['z']: f[lay] = 4
    Gb = lambda p: (p.z - z_barra_cargo(p, P)) / 0.03
    refinar(bm, Gb, perto=0.4, voltas=1)
    cortar(bm, Gb)
    cargo_rugas(bm, P)
    corpo = corpo_bvh()
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.007: v.co = h[0] + h[1] * 0.007
    bmesh.ops.remove_doubles(bm, verts=[v for v in bm.verts if v.is_boundary and v.co.z < 0.3], dist=0.0015)
    for l in lacos_borda(bm):
        z = sum(v.co.z for v in l) / len(l)
        if z < 0.5:
            for _ in range(3):
                cs = [v.co.copy() for v in l]; n = len(l)
                for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
            for v in l: v.co.z = z_barra_cargo(v.co, P)
            camisa.barra_horizontal(bm, l, esp=0.0030, fundo=0.025, tag=10)
    print('  dobra da barra recolhida para dentro do pano:', afundar_dobra(bm, P=P))
    shorts.cos_elastico(bm, P, lay)
    B = P['bolso']
    so = jeans._so_tags(bm, {0, 4})
    for lado in (1, -1):
        def janela(z0, z1, larg, nu, nv):
            O = [[Vector((lado * 0.5, B['y'] - larg / 2 + larg * i / (nu - 1), z0 + (z1 - z0) * j / (nv - 1))) for j in range(nv)] for i in range(nu)]
            D = [[Vector((-lado, 0, 0))] * nv for _ in range(nu)]
            return O, D
        O, D = janela(B['z0'], B['aba_z1'] - 0.030, B['larg'], 16, 16)
        dt.grade(bm, so, O, D, eleva=0.010, tag=5)
        O, D = janela(B['aba_z1'] - 0.046, B['aba_z1'], B['larg'] + 0.008, 16, 7)
        dt.grade(bm, so, O, D, eleva=0.015, tag=6)
    if P.get('punho'):
        sup = dt.bvh(bm)
        def encosta(p, folga=0.0065):                                # cordão do cós: sai de 2 ilhoses e cai solto na frente
            h = sup.ray_cast(Vector((p.x, -0.5, p.z)), Vector((0, 1, 0)), 1.0)
            return Vector((p.x, h[0].y - folga, p.z)) if h[0] is not None else p
        z0 = P['z_cos'] - 0.020
        for lado in (1, -1):
            pts = [encosta(Vector((lado * (0.014 + 0.010 * np.sin(k / 6 * 1.4)), 0, z0 - 0.17 * k / 6))) for k in range(7)]
            for _ in range(3): pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, len(pts) - 1)] + [pts[-1]]
            dt.tubo(bm, pts, 0.0028, seg=8, tag=8)
            dt.tubo(bm, [pts[-1], pts[-1] + Vector((0, -0.0004, -0.018))], 0.0034, seg=8, tag=7)
        for lado in (1, -1):                                         # cordão + trava na barra, lado de fora
            zb = z_barra_cargo(Vector((0, 0.04, 0)), P) + 0.012
            h = sup.ray_cast(Vector((lado * 0.5, 0.040, zb)), Vector((-lado, 0, 0)), 1.0)
            if h[0] is None: continue
            p0 = h[0] + Vector((lado * 0.004, 0, 0))
            pts = [p0 + Vector((lado * 0.006 * np.sin(t * 2), -0.004 * t, -0.035 * t)) for t in np.linspace(0, 1, 8)]
            dt.tubo(bm, pts, 0.0017, seg=6, tag=8)
            dt.tubo(bm, [pts[-1] + Vector((0, 0, -0.002)), pts[-1] + Vector((0, 0, -0.019))], 0.0045, seg=10, tag=7)
        return bm
    # ponteira de cordão preta na frente de cada bolso (foto 4/2): cordão saindo da lateral do bolso e a trava pendurada
    sup = dt.bvh(bm)
    for lado in (1, -1):
        pts = []
        for k in range(9):
            t = k / 8; z = 0.515 - 0.050 * t; y = B['y'] - B['larg'] / 2 - 0.004 - 0.010 * np.sin(t * np.pi)
            h = sup.ray_cast(Vector((lado * 0.5, y, z)), Vector((-lado, 0, 0)), 1.0)
            if h[0] is None: continue
            n = h[1] if h[1].x * lado > 0 else -h[1]
            pts.append(h[0] + n * 0.0035)
        if len(pts) > 3:
            dt.tubo(bm, pts, 0.0016, seg=6, tag=8)
            fim = pts[-1]; d = (pts[-1] - pts[-2]).normalized()
            dt.tubo(bm, [fim + d * 0.002, fim + d * 0.020], 0.0042, seg=10, tag=7)
    return bm



# ------------------------------------------------------------------ conjunto 5: top xadrez faixa + alça de cordão
# Fotos 5/4, 5/7: faixa reta justa (borda de cima reta logo abaixo da axila, mais baixa nos lados), costura horizontal
# no busto, barra em bico no meio da frente, renda branca (~1 cm) na borda de cima e na de baixo, cordão vermelho saindo
# dos cantos de cima da frente e amarrado atrás do pescoço (laço). Texto branco serifado no peito.
TOP5 = dict(REG, z_barra=0.930, manga=0.35, x_lado=0.128,
            topo=dict(frente=1.088, lado=1.046, costas=1.062),
            baixo=dict(lado=0.978, bico=0.946, meia=0.105, costas=0.982),
            costura=1.052, renda=0.011)


def _z_topo(p, T):
    ax = abs(p.x); w = suave((p.y - 0.00) / 0.07)                    # 0 frente .. 1 costas
    zf = T['frente'] + (T['lado'] - T['frente']) * suave((ax - 0.055) / 0.065)
    zc = T['costas'] + (T['lado'] - T['costas']) * suave((ax - 0.07) / 0.06)
    return zf + (zc - zf) * w


def _z_baixo(p, B):
    ax = abs(p.x); w = suave((p.y + 0.01) / 0.06)
    bico = B['bico'] + (B['lado'] - B['bico']) * min(1.0, ax / B['meia'])
    return bico + (B['costas'] - bico) * w


def top5_montar(P=TOP5):
    bm = camisa.base(P)
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    sup = bvh_bm(bm)
    G = lambda p: smin((_z_topo(p, P['topo']) - p.z) / 0.03, (p.z - _z_baixo(p, P['baixo'])) / 0.03,
                       (P['x_lado'] - abs(p.x)) / 0.03, k=0.15)
    refinar(bm, G, perto=0.5, voltas=2)
    cortar(bm, G)
    alisar_borda(bm, sup, voltas=3)
    relaxar_perto_borda(bm, sup, voltas=6)
    # justo (faixa elástica): 4 mm da pele em toda a peça, liso
    corpo = corpo_bvh()
    for _ in range(3):
        for v in bm.verts:
            h = corpo.find_nearest(v.co)
            if h[0] is None: continue
            d = (v.co - h[0]).dot(h[1])
            alvo = 0.0045
            v.co = v.co + h[1] * (alvo - d) * (0.6 if not v.is_boundary else 0.4)
        nv = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5)
              for v in bm.verts if not v.is_boundary}
        for v, c in nv.items(): v.co = c
    # vão entre os seios (faixa reta passa por cima, não afunda no meio)
    for v in bm.verts:
        if abs(v.co.x) < 0.06 and v.co.y < 0.0 and v.co.z > 0.99:
            h = sup.ray_cast(Vector((v.co.x, -0.5, v.co.z)), Vector((0, 1, 0)), 1.0)
            ys = [u.co.y for u in bm.verts if abs(u.co.z - v.co.z) < 0.006 and 0.035 < abs(u.co.x) < 0.06 and u.co.y < 0]
            if ys:
                lim = min(ys) + 0.004 * (abs(v.co.x) / 0.06)
                if v.co.y > lim: v.co.y = v.co.y + (lim - v.co.y) * (1 - abs(v.co.x) / 0.06)
    # costura do busto (frente): painel de cima = tag 2 (mesmo xadrez; o pesponto marca)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['costura']), plane_no=(0, 0, 1))
    for f in bm.faces:
        c = f.calc_center_median()
        if c.z > P['costura'] and c.y < 0.03: f[lay] = 2
    lacos = lacos_borda(bm)
    for l in lacos:
        bainha_lisa(bm, l, comp=0.008, esp=0.0020, tag=10)
    for l in lacos:
        renda(bm, l, P['renda'], cima=sum(v.co.z for v in l) / len(l) > 1.02)
    cordao_halter(bm, P)
    return bm


def renda(bm, laco, larg, cima, tag=11):
    """Renda branca costurada na borda: tira saindo 'larg' para fora da borda (para cima na de cima, para baixo na de
    baixo), assentada 1 mm por fora do pano, com a beirada em ondinhas (festonê)."""
    import blusa
    lay = bm.faces.layers.int.get('peca'); corpo = corpo_bvh()
    pts = blusa.reamostrar([v.co.copy() for v in laco], 0.0012)     # 1,2 mm: o festonê sai redondo
    for _ in range(3): pts = [(pts[i - 1] + pts[i] * 2 + pts[(i + 1) % len(pts)]) / 4 for i in range(len(pts))]
    n = len(pts)
    S = [0.0]
    for i in range(1, n + 1): S.append(S[-1] + (pts[i % n] - pts[i - 1]).length)
    N = []
    for p in pts:
        h = corpo.find_nearest(p); N.append((p - h[0]).normalized() if h[0] is not None else Vector((p.x, p.y - 0.03, 0)).normalized())
    for _ in range(4): N = [(N[i - 1] + N[i] * 2 + N[(i + 1) % n]).normalized() for i in range(n)]
    up = Vector((0, 0, 1 if cima else -1))
    fileiras = []
    for k, f in enumerate((-0.004, 0.0, 0.45, 1.0)):
        row = []
        for i, p in enumerate(pts):
            d = (up - N[i] * up.dot(N[i])).normalized()
            fest = 1.0 if k < 3 else (0.70 + 0.30 * abs(np.sin(np.pi * S[i] / 0.0080)) ** 0.6)
            q = p + d * (larg * f * fest) + N[i] * (0.0012 + 0.0008 * max(0.0, f))
            row.append(bm.verts.new(q))
        fileiras.append(row)
    for a, b in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n):
            j = (i + 1) % n
            try: fc = bm.faces.new((a[i], a[j], b[j], b[i])); fc[lay] = tag
            except ValueError: pass


def cordao_halter(bm, P, raio=0.0026, tag=8):
    """Cordão vermelho: sai dos cantos de cima da frente, sobe pelo peito, contorna o pescoço e amarra atrás (laço)."""
    import detalhes as dt
    corpo = corpo_bvh()
    def assenta(p, folga):
        h = corpo.find_nearest(p); d = p - h[0]
        q = h[0] + d.normalized() * folga if d.length > 1e-6 else p
        c = Vector((0, 0.045, q.z)); r = Vector((q.x - c.x, q.y - c.y, 0))
        if r.length < 1e-6: return q
        r.normalize(); hh = corpo.ray_cast(c + r * 0.3, -r, 0.3)          # pele mais de fora nessa direção
        if hh[0] is not None and (q - c).dot(r) < (hh[0] - c).dot(r) + folga:
            q = Vector((hh[0].x, hh[0].y, q.z)) + r * folga
        return q
    zt = P['topo']['frente']
    for lado in (1, -1):
        guia = [Vector((lado * 0.074, -0.06, zt - 0.004)), Vector((lado * 0.072, -0.06, zt + 0.025)), Vector((lado * 0.068, -0.03, 1.135)),
                Vector((lado * 0.062, 0.0, 1.165)), Vector((lado * 0.055, 0.035, 1.185)), Vector((lado * 0.040, 0.075, 1.195)),
                Vector((lado * 0.012, 0.092, 1.197))]
        pts = []
        for a, b in zip(guia[:-1], guia[1:]):
            for t in np.linspace(0, 1, 6)[:-1]: pts.append(assenta(a.lerp(b, t), 0.0048))
        pts.append(assenta(guia[-1], 0.0048))
        for _ in range(4):
            pts = [pts[0]] + [(pts[i - 1] + pts[i] * 2 + pts[i + 1]) / 4 for i in range(1, len(pts) - 1)] + [pts[-1]]
            pts = [assenta(p, 0.0048) for p in pts]
        dt.tubo(bm, pts, raio, seg=8, tag=tag)
    # laço atrás do pescoço: nó + 2 alças + 2 pontas caindo
    no = assenta(Vector((0, 0.10, 1.196)), 0.0080)
    dt.tubo(bm, [no + Vector((-0.006, 0, 0)), no + Vector((0.006, 0, 0))], 0.0045, seg=10, tag=tag)
    for lado in (1, -1):
        alca = [no + Vector((lado * (0.004 + 0.030 * np.sin(t * np.pi / 2) if t < 1 else lado * 0.034), 0.006 * np.sin(t * np.pi),
                             0.012 * np.sin(t * np.pi * 2) )) for t in np.linspace(0, 2, 13)]
        alca = [assenta(no + Vector((lado * 0.032 * np.sin(np.pi * t), 0.010 * np.sin(np.pi * t), 0.013 * np.sin(2 * np.pi * t))), 0.0050) for t in np.linspace(0, 1, 15)]
        dt.tubo(bm, alca, raio, seg=8, tag=tag)
        ponta = [assenta(no + Vector((lado * (0.004 + 0.012 * t), 0.004, -0.11 * t)), 0.0050) for t in np.linspace(0, 1, 10)]
        dt.tubo(bm, ponta, raio, seg=8, tag=tag)


# ------------------------------------------------------------------ conjunto 5: saia jeans de 2 babados
SAIA5 = dict(z_cos=0.828, folga=0.005, z_coxa=0.56, z_barra=0.082, r_coxa=0.064, r_barra=0.056, vao_entre_pernas=0.004,
             cos=0.030, z_pala=0.738,
             babado1=dict(z0=0.742, z1=0.672, abre=0.050, ondas=14, amp=0.014, fase=0.3),
             babado2=dict(z0=0.702, z1=0.604, abre=0.080, ondas=16, amp=0.016, fase=1.4))
C_SAIA = (0.0, 0.028)


def _raio_em(bvh, z, a, c=C_SAIA):
    d = Vector((np.cos(a), np.sin(a), 0)); o = Vector((c[0], c[1], z))
    h = bvh.ray_cast(o + d * 0.4, -d, 0.4)
    return (h[0] - o).length if h[0] is not None else None


def saia5_montar(P=SAIA5):
    import detalhes as dt
    bm = calca.base(P)
    # pala (quadril) até z_pala: o resto da calça sai
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, P['z_pala']), plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
    corpo = corpo_bvh()
    for v in bm.verts:                                              # pala lisa, 6 mm da pele, sem marcar virilha
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.006: v.co = h[0] + h[1] * 0.006
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    for l in lacos_borda(bm):
        z = sum(v.co.z for v in l) / len(l)
        if z < 0.78:
            for _ in range(8):
                cs = [v.co.copy() for v in l]; n = len(l)
                for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
            for v in l: v.co.z = P['z_pala']
    shorts.cos_elastico(bm, P, lay)
    # bolsos da frente (boca curva) = tag 5 no próprio pano (o pesponto desenha a boca)
    for f in bm.faces:
        c = f.calc_center_median()
        if f[lay] == 0 and c.y < 0.0 and abs(c.x) > 0.050:
            topo = P['z_cos'] - P['cos']
            if c.z > topo - 0.055 + (abs(c.x) - 0.050) * 0.55: f[lay] = 5
    pala = bvh_bm(bm)
    # babados: anéis em volta do eixo da saia, abrindo e ondulando até a barra
    for k, B in enumerate((P['babado2'], P['babado1'])):
        NA, NZ = 220, 14
        base_r = []
        for i in range(NA):
            a = 2 * np.pi * i / NA; r = None
            for dz in (0.004, 0.008, 0.014, 0.022):
                r = _raio_em(pala, P['z_pala'] + dz, a)
                if r is not None: break
            base_r.append(np.nan if r is None else r)
        base_r = np.array(base_r); ok = ~np.isnan(base_r); idx = np.arange(NA)
        print('  babado', k, 'raios sem acerto:', int((~ok).sum()))
        base_r = np.interp(idx, np.r_[idx[ok] - NA, idx[ok], idx[ok] + NA], np.r_[base_r[ok], base_r[ok], base_r[ok]])
        for _ in range(6): base_r = (np.roll(base_r, 1) + 2 * base_r + np.roll(base_r, -1)) / 4
        aneis = []
        for j in range(NZ):
            t = j / (NZ - 1); z = B['z0'] + (B['z1'] - B['z0']) * t
            row = []
            for i in range(NA):
                a = 2 * np.pi * i / NA
                ab = B['abre'] * (t ** 1.15) * (0.85 + 0.15 * np.sin(a)) + 0.0012 + 0.003 * (1 - k)
                onda = B['amp'] * (t ** 1.3) * np.sin(B['ondas'] * a + B['fase'] + 0.6 * np.sin(3 * a))
                r = base_r[i] + ab + onda
                row.append(bm.verts.new(Vector((C_SAIA[0] + r * np.cos(a), C_SAIA[1] + r * np.sin(a), z - 0.004 * onda / max(1e-6, B['amp']) * t))))
            aneis.append(row)
        for a_, b_ in zip(aneis[:-1], aneis[1:]):
            for i in range(NA):
                j = (i + 1) % NA
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = 20 + k
        # barra do babado: dobra para dentro
        bainha_lisa(bm, aneis[-1], comp=0.010, esp=0.0022, tag=10)
    # botão de metal no cós
    dt.botao(bm, jeans._so_tags(bm, {3}), Vector((0.0, -0.5, P['z_cos'] - P['cos'] / 2)), Vector((0, 1, 0)), raio=0.0070, alto=0.0028, tag=7)
    return bm



# ------------------------------------------------------------------ acessórios
def _tubo_no_corpo(eixo, folga, ondas=None, NA=36, passo=0.004, alvo=None, tag=0, x_min=None):
    """Tubo de malha em volta de um eixo (polilinha) assentado na pele: raio por ângulo = pele + folga (+ ondas(s, a)).
    Devolve o bmesh e os dois laços das pontas."""
    corpo = alvo or corpo_bvh()
    import blusa
    pts = blusa.reamostrar(eixo, passo, fechado=False)
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    aneis = []; u = None; s = 0.0
    for i, p in enumerate(pts):
        a = pts[max(0, i - 1)]; c = pts[min(len(pts) - 1, i + 1)]; t = (c - a).normalized()
        u = Vector((0, 0, 1)).cross(t).normalized() if u is None else (u - t * u.dot(t)).normalized()
        w = t.cross(u)
        if i: s += (p - pts[i - 1]).length
        row = []
        for k in range(NA):
            ang = 2 * np.pi * k / NA; d = u * np.cos(ang) + w * np.sin(ang)
            h = corpo.ray_cast(p, d, 0.12)                           # de dentro para fora: a 1ª pele é a deste membro
            r = (h[0] - p).length if h[0] is not None else 0.03
            row.append([p, d, r, s, ang])
        aneis.append(row)
    # raio alisado (pele facetada e dedos) — nunca menor que a pele
    R = np.array([[c[2] for c in row] for row in aneis])
    Rs = R.copy()
    for _ in range(4):
        Rs = (np.roll(Rs, 1, 1) + 2 * Rs + np.roll(Rs, -1, 1)) / 4
        Rs[1:-1] = (Rs[:-2] + 2 * Rs[1:-1] + Rs[2:]) / 4
    Rs = np.maximum(Rs, R)
    vs = []
    for i, row in enumerate(aneis):
        vr = []
        for k, (p, d, r, s_, ang) in enumerate(row):
            extra = ondas(s_, ang) if ondas else 0.0
            if x_min is not None:                                     # lado de dentro (outra perna perto): mais rente
                dentro = max(0.0, -d.x * np.sign(p.x)); extra *= (1 - 0.85 * dentro)
            q = p + d * (Rs[i, k] + folga + max(-folga * 0.5, extra))
            if x_min is not None and q.x * np.sign(p.x) < x_min: q.x = np.sign(p.x) * x_min   # não passa do meio (outra perna)
            vr.append(bm.verts.new(q))
        vs.append(vr)
    for a, b in zip(vs[:-1], vs[1:]):
        for k in range(NA):
            f = bm.faces.new((a[k], a[(k + 1) % NA], b[(k + 1) % NA], b[k])); f[lay] = tag
    return bm, vs[0], vs[-1]


def luva_braco(lado=1):
    """Luva de braço sem dedos (fotos 4/2, 4/13): malha canelada do meio do antebraço/cotovelo até os nós dos dedos,
    franzida em ondas (embolada), polegar de fora. Lado +x e -x."""
    E = Vector((0.307 * lado, 0.071, 1.004)); W = Vector((0.481 * lado, 0.056, 0.903))
    A = E + (E - W).normalized() * 0.045
    H = W + (W - E).normalized() * 0.058 + Vector((0, -0.010, 0))
    def ondas(s, a):
        return 0.0032 * np.sin(2 * np.pi * s / 0.024 + 0.9 * np.sin(2 * a)) * (0.6 + 0.4 * np.sin(3 * a + s * 40)) + 0.0006 * np.cos(36 * a)
    bm, l0, l1 = _tubo_no_corpo([A, E, W, H], 0.0045, ondas=ondas, NA=108, passo=0.003)
    for l in (l0, l1): bainha_lisa(bm, l, comp=0.007, esp=0.0011, tag=10)
    return bm


def luvas():
    b1 = luva_braco(1); b2 = luva_braco(-1)
    return juntar([b1, b2])


def polaina(lado=1):
    """Polaina de tricô canelado vermelho (fotos 5/4): do peito do pé até abaixo do joelho, larga e embolada em
    3-4 dobras grandes, borda de baixo cobrindo o tornozelo."""
    eixo = [Vector((0.061 * lado, 0.036, 0.055)), Vector((0.064 * lado, 0.036, 0.20)), Vector((0.066 * lado, 0.030, 0.345))]
    def ondas(s, a):
        dobra = 0.0075 * max(0.0, np.sin(2 * np.pi * s / 0.068 + 0.7 * np.sin(a + lado))) ** 1.5
        return 0.008 + dobra + 0.003 * (1 - min(1.0, s / 0.06)) + 0.0011 * np.cos(30 * a)
    bm, l0, l1 = _tubo_no_corpo(eixo, 0.004, ondas=ondas, NA=120, passo=0.004, x_min=0.003)
    for l in (l0, l1): bainha_lisa(bm, l, comp=0.012, esp=0.0035, tag=10)
    return bm


def polainas():
    return juntar([polaina(1), polaina(-1)])


def cinto5(P=None):
    """Cinto/faixa vermelha comprida (foto 5/7): fita de 2,4 cm passada na cintura por cima do cós da saia, nó na frente
    à esquerda e a ponta longa caindo até a canela."""
    import detalhes as dt
    saia = bpy.data.objects.get('A5_Saia_Jeans') or bpy.data.objects.get('A5_teste_saia')
    me = saia.data; sup = BVHTree.FromPolygons([saia.matrix_world @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    bm = bmesh.new(); lay = bm.faces.layers.int.new('peca')
    zc, larg, esp = 0.806, 0.024, 0.0022
    NA = 160; cima, baixo, cima2, baixo2 = [], [], [], []
    for k in range(NA):
        a = 2 * np.pi * k / NA; d = Vector((np.cos(a), np.sin(a), 0)); o = Vector((0, 0.028, 0))
        for dz, lst, lst2 in ((larg / 2, cima, cima2), (-larg / 2, baixo, baixo2)):
            q = o + Vector((0, 0, zc + dz)); h = sup.ray_cast(q + d * 0.4, -d, 0.4)
            p = h[0] if h[0] is not None else q + d * 0.13
            lst.append(bm.verts.new(p + d * 0.0035)); lst2.append(bm.verts.new(p + d * (0.0035 + esp)))
    for A_, B_ in ((baixo, cima), (cima2, baixo2), (cima, cima2), (baixo2, baixo)):
        for k in range(NA):
            j = (k + 1) % NA
            f = bm.faces.new((A_[k], A_[j], B_[j], B_[k])); f[lay] = 0
    # nó na frente à esquerda (x -0.06) e ponta longa caindo
    a0 = np.radians(250); d0 = Vector((np.cos(a0), np.sin(a0), 0))
    h = sup.ray_cast(Vector((0, 0.028, zc)) + d0 * 0.4, -d0, 0.4)
    no = (h[0] if h[0] is not None else Vector((-0.05, -0.08, zc))) + d0 * 0.012
    r = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
    for v in r['verts']: v.co = no + Vector((v.co.x * 0.013, v.co.y * 0.008, v.co.z * 0.012))
    for f in {f for v in r['verts'] for f in v.link_faces}: f[lay] = 0
    # ponta curta saindo do nó para o lado
    curta = [no + Vector((0.010 + 0.035 * t, -0.004 - 0.004 * t, -0.006 - 0.045 * t * t)) for t in np.linspace(0, 1, 8)]
    dt.tubo(bm, curta, 0.0042, seg=8, tag=0)
    # ponta: fita chata caindo (estreita em cima, livre embaixo), um pouco à frente da saia e da perna
    pontas = []
    for k in range(40):
        t = k / 39; z = zc - 0.010 - 0.56 * t
        x = no.x - 0.004 - 0.015 * np.sin(t * 2.2)
        y = no.y - 0.004 - 0.02 * t - 0.05 * max(0.0, 0.9 - abs(t - 0.35) * 2) * 0.3
        c = Vector((x, y, z))
        # afasta da saia/babados e da perna (ray de frente)
        hh = sup.ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)), 1.0)
        if hh[0] is not None and c.y > hh[0].y - 0.006: c.y = hh[0].y - 0.006
        hb = corpo_bvh().ray_cast(Vector((x, -0.5, z)), Vector((0, 1, 0)), 1.0)
        if hb[0] is not None and c.y > hb[0].y - 0.008: c.y = hb[0].y - 0.008
        pontas.append(c)
    for _ in range(4): pontas = [pontas[0]] + [(pontas[i - 1] + pontas[i] * 2 + pontas[i + 1]) / 4 for i in range(1, len(pontas) - 1)] + [pontas[-1]]
    L, R_, L2, R2 = [], [], [], []
    for i, c in enumerate(pontas):
        t = (pontas[min(i + 1, len(pontas) - 1)] - pontas[max(i - 1, 0)]).normalized()
        lado_v = Vector((1, 0, 0)) - t * t.x; lado_v.normalize(); nrm = t.cross(lado_v).normalized()
        if nrm.y > 0: nrm = -nrm
        L.append(bm.verts.new(c - lado_v * larg / 2)); R_.append(bm.verts.new(c + lado_v * larg / 2))
        L2.append(bm.verts.new(c - lado_v * larg / 2 - nrm * esp)); R2.append(bm.verts.new(c + lado_v * larg / 2 - nrm * esp))
    for A_, B_ in ((L, R_), (R2, L2), (R_, R2), (L2, L)):
        for i in range(len(pontas) - 1):
            f = bm.faces.new((A_[i], A_[i + 1], B_[i + 1], B_[i])); f[lay] = 0
    f = bm.faces.new((L[-1], R_[-1], R2[-1], L2[-1])); f[lay] = 0
    f = bm.faces.new((L2[0], R2[0], R_[0], L[0])); f[lay] = 0
    return bm


# ------------------------------------------------------------------ item 7: calça cargo paraquedas (vermelho/preto/cinza)
# Fotos 7/1-7/6: nylon fosco, cós de elástico com cordão amarrado na frente, pernas bem largas caindo até o tênis, bolso
# cargo com aba na lateral da coxa, barra franzida por cordão com trava na lateral (embola em cima do tênis), sem a
# prega do joelho da calça metalizada.
CARGO7 = dict(CARGO, prega=dict(z=0.400, alto=0.0, fundo=0.0), sem_costura_joelho=True, punho=True,
              rugas=dict(amp=0.0036, onda=0.062), sobe_frente=0.050,
              perna=dict(x_in=0.009, x_out=0.190, y_f=-0.060, y_c=0.120, z_cheia=0.60, z_ini=0.73),
              bolso=dict(z0=0.430, z1=0.545, larg=0.122, aba_z1=0.590, y=0.034))


def lenco5():
    """Lenço de cabeça xadrez vermelho e preto (fotos 5/4, 5/13): cobre o alto da cabeça da testa até a nuca, por cima
    do cabelo (1,4 cm da pele), nó atrás embaixo com duas pontas caindo."""
    import detalhes as dt
    o = bpy.data.objects['Corpo_F_3_pele']; dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    bm = bmesh.new(); bm.from_mesh(me); o.evaluated_get(dg).to_mesh_clear()
    bm.transform(o.matrix_world)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=0.0005)    # costura de UV da cabeça (vértices duplicados abriam fresta)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4])
    plano0 = lambda p: (p.z - (1.418 - 0.50 * (p.y + 0.09))) / 0.03
    orelha = lambda p: smax((0.079 - abs(p.x)) / 0.03, (p.z - 1.392) / 0.03)       # orelhas ficam de fora
    plano = lambda p: smin(plano0(p), orelha(p), k=0.2)
    refinar(bm, plano, perto=0.5, voltas=1)
    cortar(bm, plano)
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    bm.normal_update()
    cab = Vector((0, 0.025, 1.36))
    for v in bm.verts:                                               # por cima do cabelo
        d = (v.co - cab).normalized(); n = v.normal if v.normal.dot(d) > 0 else -v.normal
        v.co = v.co + (n * 0.5 + d * 0.5).normalized() * 0.010
    for _ in range(14):
        nv = {}
        for v in bm.verts:
            viz = [e.other_vert(v).co for e in v.link_edges if (e.is_boundary or not v.is_boundary)]
            nv[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.5)
        for v, c in nv.items(): v.co = c
    corpo = corpo_bvh()
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.008: v.co = h[0] + h[1] * 0.008
    sup = bvh_bm(bm)
    alisar_borda(bm, sup, voltas=10)
    relaxar_perto_borda(bm, sup, voltas=4)
    for l in lacos_borda(bm): bainha_lisa(bm, l, comp=0.010, esp=0.0025, tag=10)
    # nó na nuca + 2 pontas
    no = Vector((0.0, 0.120, 1.318))
    h = sup.ray_cast(Vector((0, 0.5, 1.318)), Vector((0, -1, 0)), 1.0)
    if h[0] is not None: no = h[0] + Vector((0, 0.008, 0))
    r = bmesh.ops.create_uvsphere(bm, u_segments=16, v_segments=10, radius=1.0)
    for v in r['verts']: v.co = no + Vector((v.co.x * 0.016, v.co.y * 0.010, v.co.z * 0.012))
    for f in {f for v in r['verts'] for f in v.link_faces}: f[lay] = 0
    for lado in (1, -1):
        L, R_ = [], []
        for t in np.linspace(0, 1, 9):
            c = no + Vector((lado * (0.010 + 0.022 * t), 0.006 + 0.008 * t, -0.006 - 0.060 * t))
            w = 0.018 * (1 - 0.85 * t)
            L.append(bm.verts.new(c + Vector((-w / 2, 0, 0)))); R_.append(bm.verts.new(c + Vector((w / 2, 0, 0))))
        for i in range(8):
            f = bm.faces.new((L[i], L[i + 1], R_[i + 1], R_[i])); f[lay] = 0
    return bm
