# 29/10/2026 — camisa de time de quebrada (molde Jotaz): manga raglan curta e larga, gola careca de ribana com pique em V
# na frente, punho de ribana de contraste, barra reta com bainha. Mesmo método das fardas (camisa.py): casca na LT2 +
# camisa do Genies, por fora da LB1.
import bmesh, numpy as np
from mathutils import Vector
import camisa
from camisa import raio_pescoco, corpo_bvh, lacos_borda, bvh_de, C_PESCOCO

JOTAZ = dict(manga=0.74, z_barra=0.640, min_lt1=0.006, manga_reta=True, min_corpo=0.007,
             z_gola_frente=1.148, z_gola_lados=1.172, z_gola_costas=1.170, folga_pescoco=0.006,
             alt_gola=0.014, esp_gola=0.0028, pique=0.0075, pique_ang=6.5)


def _ang(co):
    return np.arctan2(co.y - C_PESCOCO.y, co.x) % (2 * np.pi)


def decote(bm, P):
    """Decote redondo na linha da gola (fora do pescoço), arrastando o ombro junto — igual ao passo 1/2 da gola social."""
    corpo = corpo_bvh()
    laco = max((l for l in lacos_borda(bm) if l[0].co.z > 1.1), key=len)
    laco.sort(key=lambda v: _ang(v.co))
    alvo = {}
    for v in laco:
        a = _ang(v.co); p, d = raio_pescoco(corpo, a, camisa.z_base(P, a)); alvo[v] = p + d * P['folga_pescoco']
    dist = {v: 0 for v in laco}; fila = list(laco)
    while fila:
        v = fila.pop(0)
        if dist[v] >= 11: continue
        for e in v.link_edges:
            w = e.other_vert(v)
            if w not in dist: dist[w] = dist[v] + 1; fila.append(w)
    desl = {v: alvo[v] - v.co for v in laco}
    for v, k in dist.items():
        if k == 0: continue
        prox = sorted(laco, key=lambda b: (b.co - v.co).length)[:6]
        ws = [1.0 / ((b.co - v.co).length ** 2 + 1e-5) for b in prox]
        dd = sum((desl[b] * w for b, w in zip(prox, ws)), Vector()) / sum(ws)
        v.co = v.co + dd * (1 - k / 12) ** 2
    for v in laco: v.co = alvo[v]
    lt1 = bvh_de('LT1_guide')
    for _ in range(30):
        novos = {}
        for v, k in dist.items():
            if k == 0: continue
            viz = [e.other_vert(v).co for e in v.link_edges]
            novos[v] = v.co * 0.5 + sum(viz, Vector()) / len(viz) * 0.5
        for v, c in novos.items():
            h = lt1.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < P['min_lt1']: c = h[0] + h[1] * P['min_lt1']
            v.co = c
    return laco, corpo


def gola_careca(bm, P, tag=9):
    """Gola careca de ribana: faixa de 'alt_gola' subindo junto ao pescoço, borda de cima redonda (dobra da ribana) e o
    lado de dentro descendo até a costura; na frente a borda de cima afunda num V ('pique') como no molde."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    laco, corpo = decote(bm, P)
    n = len(laco); A = [_ang(v.co) for v in laco]
    frente = 1.5 * np.pi; meia = np.radians(P['pique_ang'])
    def topo(a):
        da = abs((a - frente + np.pi) % (2 * np.pi) - np.pi)
        return P['alt_gola'] - P['pique'] * max(0.0, 1 - da / meia) ** 1.2
    esp = P['esp_gola']
    def ponto(a, z, f):
        p, d = raio_pescoco(corpo, a, z); return p + d * f
    fileiras = [laco]
    zb = [camisa.z_base(P, a) for a in A]
    for t in (0.33, 0.66, 1.0):                                   # lado de fora subindo
        fileiras.append([bm.verts.new(ponto(A[i], zb[i] + topo(A[i]) * t, P['folga_pescoco'])) for i in range(n)])
    for phi in (np.pi / 3, 2 * np.pi / 3, np.pi):                 # dobra redonda em cima
        fileiras.append([bm.verts.new(ponto(A[i], zb[i] + topo(A[i]) + esp / 2 * np.sin(phi),
                                            P['folga_pescoco'] - esp / 2 * (1 - np.cos(phi)))) for i in range(n)])
    for t in (0.5, 0.05):                                         # lado de dentro descendo
        fileiras.append([bm.verts.new(ponto(A[i], zb[i] + topo(A[i]) * t, P['folga_pescoco'] - esp)) for i in range(n)])
    novas = []
    for a_, b_ in zip(fileiras[:-1], fileiras[1:]):
        for i in range(n):
            j = (i + 1) % n
            try: f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag; novas.append(f)
            except ValueError: pass
    for i in range(n):                                            # costura da gola no corpo: quina
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False
    return novas


def alisar_ombro(bm, P, z0=0.95, voltas=30):
    """Linha do ombro sem pontas: Laplaciano só no tecido (tag 0) acima de z0, nunca a menos de min_lt1 da LT1."""
    lay = bm.faces.layers.int.get('peca'); lt1 = corpo_bvh()      # limite = o corpo (a LT1 tem calombo no ombro)
    presos = set(v for f in bm.faces if f[lay] != 0 for v in f.verts)
    vs = [v for v in bm.verts if v.co.z > z0 and not v.is_boundary and v not in presos]
    for _ in range(voltas):
        novos = {}
        for v in vs:
            viz = [e.other_vert(v).co for e in v.link_edges]
            w = min(1.0, (v.co.z - z0) / 0.03)
            novos[v] = v.co.lerp(sum(viz, Vector()) / len(viz), 0.5 * w)
        for v, c in novos.items():
            h = lt1.find_nearest(c)
            if h[0] is not None and (c - h[0]).dot(h[1]) < P['min_corpo']: c = h[0] + h[1] * P['min_corpo']
            v.co = c


def montar(P=JOTAZ):
    bm = camisa.base(P)
    camisa.endireitar_boca(bm, P, trecho=0.065)
    lay = bm.faces.layers.int.new('peca')
    gola_careca(bm, P)
    alisar_ombro(bm, P)
    for l in lacos_borda(bm):
        z = sum(v.co.z for v in l) / len(l)
        if z < 0.9: camisa.barra_horizontal(bm, l, esp=0.0025, fundo=0.018)
    camisa.barra_manga(bm, P, esp=0.0030, fundo=0.020, punho=0.020, fora=0.0012)   # punho de ribana (tag 11)
    return bm


# ---- 29/10: camiseta básica slim (Quebrada Store: Ermec, Lacoste, Jordan, Puma) e polo de piquet
BASICA = dict(JOTAZ, manga=0.62, manga_reta=False, pique=0.0, alt_gola=0.012, z_barra=0.648,
              z_gola_frente=1.146, z_gola_lados=1.174, z_gola_costas=1.172)
POLO = dict(camisa.POLICIAL, manga=0.62, manga_reta=False, z_barra=0.648, min_lt1=0.006, min_corpo=0.007,
            folga_aba=0.004, pe_gola=0.020, folga_pescoco=0.006, aba_gola=0.034, abre_aba=0.003,
            z_gola_costas=1.178, z_gola_lados=1.184, z_gola_frente=1.140, alisar_aba=8)


def montar_basica(P=BASICA):
    bm = camisa.base(P)
    camisa.endireitar_boca(bm, P, trecho=0.045)
    lay = bm.faces.layers.int.new('peca')
    gola_careca(bm, P)
    alisar_ombro(bm, P)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) < 0.9: camisa.barra_horizontal(bm, l, esp=0.0022, fundo=0.020)
    camisa.barra_manga(bm, P, esp=0.0022, fundo=0.020, punho=0.0025, fora=0.0004)   # bainha simples (tag 11 = barra)
    return bm


def montar_polo(P=POLO):
    import detalhes as dt
    bm = camisa.base(P)
    camisa.endireitar_boca(bm, P, trecho=0.045)
    lay = bm.faces.layers.int.new('peca')
    camisa.gola(bm, P)
    alisar_ombro(bm, P, z0=0.95)
    for l in lacos_borda(bm):
        if sum(v.co.z for v in l) / len(l) < 0.9: camisa.barra_horizontal(bm, l, esp=0.0025, fundo=0.020)
    camisa.barra_manga(bm, P, esp=0.0030, fundo=0.020, punho=0.018, fora=0.0012)    # punho de ribana
    # carcela de 2 botões (3,4 cm) do pé da gola até 1,00 m, só no tecido; a gola passa por cima
    def so_tags(tags):
        t = bmesh.new(); m = {}
        for f in bm.faces:
            if f[lay] not in tags: continue
            vv = []
            for v in f.verts:
                if v not in m: m[v] = t.verts.new(v.co)
                vv.append(m[v])
            try: t.faces.new(vv)
            except ValueError: pass
        r = dt.bvh(t); t.free(); return r
    alvo = so_tags({0})
    O, D = dt.frente(-0.017, 0.017, 1.000, 1.136, 4, 14)
    dt.grade(bm, alvo, O, D, eleva=0.0011, tag=1)
    vista = so_tags({1})
    for v in set(v for f in bm.faces if f[lay] == 9 for v in f.verts):
        ax_ = abs(v.co.x)
        if ax_ > 0.040: continue
        h = vista.ray_cast(Vector((max(-0.016, min(0.016, v.co.x)), v.co.y - 0.05, v.co.z)), Vector((0, 1, 0)), 0.1)
        if h[0] is None or abs(h[0].y - v.co.y) > 0.02: continue
        w = 1.0 if ax_ < 0.016 else 1 - ((ax_ - 0.016) / 0.024) ** 2
        if v.co.y > h[0].y - 0.0015: v.co.y += (h[0].y - 0.0015 - v.co.y) * w
    for z in (1.112, 1.052):
        dt.botao(bm, alvo, Vector((0.0, -0.5, z)), Vector((0, 1, 0)), raio=0.0055, alto=0.0024, tag=7)
    return bm
