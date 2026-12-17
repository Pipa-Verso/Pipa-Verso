# 30/10/2026 — CONJUNTO 1 do AliExpress (agasalho retrô anos 80 infantil feminino): jaqueta corta-vento de zíper com gola
# alta de pé, punhos e barra de elástico franzidos, blocos de cor em diagonal (pala do ombro + faixa raglan, bolsos-faca
# inclinados com vivo de contraste) + calça jogger com faixas diagonais nas pernas e punho de elástico no tornozelo.
# Método das peças aprovadas: jaqueta = moletom.base (LT2 + molde "retro windbreaker" do catálogo) como o bomber/M5;
# calça = calca.base (LT1 + molde "chill joggers") + virilha lisa (jogo infantil). Os blocos de cor NÃO são faces
# marcadas (borda serrilhada): cada vértice guarda distâncias assinadas (atributos a1_*) e a tinta corta no zero — a linha
# sai reta e lisa na resolução da textura. Medidas em metros, frente = −Y. Não edita módulos compartilhados.
import bpy, bmesh, numpy as np
from mathutils import Vector
import camisa, moletom, calca, jeans, camiseta
import detalhes as dt
from camisa import lacos_borda, corpo_bvh, eixo_braco, braco
from calca import PERNA

REF_JAQ = 'A1_Ref_windbreaker_0_roupa'
REF_CALCA = 'A1_Ref_joggers_limpa'      # molde sem os cordões nem o forro (puxavam a frente da virilha)

JAQ = dict(moletom.BOMBER, ref=REF_JAQ, z_ref=0.815, z_barra=0.770, folga=0.005, folga_barra=0.012, folga_punho=0.007,
           alt_gola=0.050, folga_pescoco=0.013, esp_gola=0.0042, pique=0.0, min_lt1=0.008,
           z_gola_frente=1.140, z_gola_lados=1.166, z_gola_costas=1.164,
           barra=0.038, punho=0.034)

# ---------------------------------------------------------------- jaqueta


def _franzido(bm, sel, eixo_fn, n_ondas, amp):
    """Elástico franzido: ondas radiais (pregas) em volta do eixo — sel(v) -> peso 0..1; eixo_fn(p) -> (c, d, ang)."""
    for v in bm.verts:
        w = sel(v)
        if w <= 0: continue
        c, d, a = eixo_fn(np.array(v.co))
        if d is None: continue
        v.co = Vector(np.array(v.co) + d * amp * w * np.sin(a * n_ondas))


def barra_reta(bm, P, n_ang=180):
    """O elástico da barra vira parede reta (mesmo raio em toda a altura, por ângulo): o maior entre a pele + folga_barra e a
    LB1 + 6 mm, medido na faixa toda — a bainha que sobe por dentro nunca aparece por fora. Acima dele o pano desce
    afunilando (o franzido)."""
    corpo = corpo_bvh(); lb1 = camisa.bvh_de('LB1_guide'); zb = P['z_barra']; zt = zb + P['barra']; tr = 0.035
    C = Vector((0.0, 0.025, 0.0))
    R = np.zeros(n_ang)
    for k in range(n_ang):
        a = 2 * np.pi * k / n_ang; d = Vector((np.cos(a), np.sin(a), 0)); m = 0.0
        for z in np.linspace(zb, zt, 6):
            c = Vector((C.x, C.y, z))
            for alvo, f in ((corpo, P['folga_barra']), (lb1, P.get('fora_lb1', 0.006))):
                h = alvo.ray_cast(c + d * 0.4, -d, 0.45)
                if h[0] is not None: m = max(m, (h[0] - c).dot(d) + f)
        R[k] = m
    for _ in range(4): R = (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4
    for v in bm.verts:
        if v.co.z > zt + tr or braco(np.array(v.co)) is not None: continue
        d = Vector((v.co.x - C.x, v.co.y - C.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r; a = np.arctan2(d.y, d.x) % (2 * np.pi); fk = a / (2 * np.pi) * n_ang; k = int(fk) % n_ang; g = fk - int(fk)
        rr = R[k] * (1 - g) + R[(k + 1) % n_ang] * g
        c = Vector((C.x, C.y, v.co.z))
        if v.co.z <= zt: v.co = c + d * rr; continue
        w = min(1.0, (zt + tr - v.co.z) / tr); w = w * w * (3 - 2 * w)
        if r > rr: v.co = c + d * (r + (rr - r) * w)
        else: v.co = c + d * rr if w > 0.5 else v.co


def punho_reto(bm, P, n_ang=72):
    """Punho de elástico como tubo reto em volta do braço (mesmo raio por ângulo em todo o punho: a pele + folga mais larga
    medida nele) — a bainha de dentro nunca vaza; acima do punho nada fica mais fino que ele."""
    corpo = corpo_bvh(); sf = P['manga_fim']; s0 = sf - P['punho']
    for lado in (1, -1):
        S, ax, L = eixo_braco(lado); e1, e2 = camisa._base_braco(ax)
        R = np.zeros(n_ang)
        for k in range(n_ang):
            a = 2 * np.pi * k / n_ang; d = e1 * np.cos(a) + e2 * np.sin(a)
            for s_ in np.linspace(s0, sf, 5):
                c = S + ax * s_; h = corpo.ray_cast(Vector(c + d * 0.09), Vector(-d), 0.10)
                if h[0] is not None: R[k] = max(R[k], (np.array(h[0]) - c) @ d + P['folga_punho'])
        R[R == 0] = R[R > 0].mean()
        for _ in range(3): R = (np.roll(R, 1) + 2 * R + np.roll(R, -1)) / 4
        for v in bm.verts:
            p = np.array(v.co)
            if p[0] * lado < 0.17: continue
            s_ = (p - S) @ ax
            if s_ < s0 - 0.03 or s_ > sf + 0.003: continue
            c = S + ax * s_; d = p - c; r = np.linalg.norm(d)
            if r < 1e-6 or r > 0.12: continue
            d /= r; a = np.arctan2(d @ e2, d @ e1) % (2 * np.pi); fk = a / (2 * np.pi) * n_ang; k = int(fk) % n_ang; g = fk - int(fk)
            rr = R[k] * (1 - g) + R[(k + 1) % n_ang] * g
            if s_ >= s0 or r < rr: v.co = Vector(c + d * rr)


def tapar_furos(bm, lados=8):
    """Furinhos de 3-8 arestas (sobra da axila do molde depois de tirar arestas com 3 faces): fecha e triangula."""
    for l in lacos_borda(bm):                             # fenda fina (2-3 mm): costura os dois lados
        if len(l) < 10: bmesh.ops.remove_doubles(bm, verts=l, dist=0.005)
    novas = bmesh.ops.holes_fill(bm, edges=[e for e in bm.edges if e.is_boundary], sides=lados)['faces']
    if novas: bmesh.ops.triangulate(bm, faces=novas)
    return len(novas)


def alisar_axila(bm, P, voltas=60):
    """Axila sem pontas: a quina da axila do corpo é côncava e o pano não consegue segui-la sem dobrar — o pano faz PONTE
    sobre ela. Laplaciano sem a trava do corpo numa bola de 4,5 cm em volta da axila (na quina côncava a média dos vizinhos
    fica para fora da pele) e conferência no fim: nada a menos de 3 mm da pele."""
    corpo = corpo_bvh()
    def peso(c):
        best = 0.0
        for lado in (1, -1):
            dx = abs(c.x) - 0.155; dz = c.z - 0.985; dy = max(0.0, abs(c.y - 0.045) - 0.04)
            d = (dx * dx + dz * dz + dy * dy) ** 0.5
            best = max(best, max(0.0, 1 - d / 0.045))
        return best * best * (3 - 2 * best)
    # 1) remendo: faces em volta dos vértices dobrados (folha virada herdada do molde) saem e o buraco é fechado de novo
    for _ in range(3):
        bm.normal_update(); ruins = set()
        for v in bm.verts:
            if peso(v.co) <= 0 or len(v.link_faces) < 2: continue
            m = sum((f.normal for f in v.link_faces), Vector()).normalized()
            if min(f.normal.dot(m) for f in v.link_faces) < 0.3: ruins.add(v)
        if not ruins: break
        anel = set(ruins)
        for v in ruins:
            for e in v.link_edges: anel.add(e.other_vert(v))
        fs = list({f for v in anel for f in v.link_faces})
        bmesh.ops.delete(bm, geom=fs, context='FACES_ONLY')
        bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
        novas = []
        for l in lacos_borda(bm):
            if len(l) > 80 or not all(0.10 < abs(v.co.x) < 0.22 and 0.92 < v.co.z < 1.07 for v in l): continue
            ed = [e for v in l for e in v.link_edges if e.is_boundary]
            novas += bmesh.ops.holes_fill(bm, edges=list(set(ed)), sides=0)['faces']
        if novas: bmesh.ops.triangulate(bm, faces=novas, quad_method='BEAUTY', ngon_method='BEAUTY')
        print('  axila: remendo', len(ruins), 'dobrados,', len(novas), 'buracos fechados')
    vs = [(v, peso(v.co)) for v in bm.verts if not v.is_boundary and peso(v.co) > 0]
    print('  axila:', len(vs), 'vértices alisados')
    for _ in range(voltas):
        novos = [(v, v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.6 * w)) for v, w in vs]
        for v, c in novos: v.co = c
    n = 0
    for v, w in vs:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.003: v.co = h[0] + h[1] * 0.003; n += 1
    print('  axila: empurrados para fora da pele', n)


def por_fora_lb1(bm, folga, z1=0.835, z2=0.870):
    """Regra do Genies: peça de cima por fora da LB1 na altura do cós da calça (o cós fica 3 mm por dentro dela);
    acima de z1 o empurrão some até z2 (sem vinco na barriga)."""
    lb1 = camisa.bvh_de('LB1_guide'); bm.normal_update()
    def peso(z):
        if z <= z1: return 1.0
        t = min(1.0, (z - z1) / (z2 - z1)); return 1 - t * t * (3 - 2 * t)
    mov = [v for v in bm.verts if 0.60 < v.co.z < z2]
    def empurra(v, c):
        h = lb1.find_nearest(c)
        if h[0] is not None:
            d = (c - h[0]).dot(h[1])
            if d < folga: c = c + h[1] * (folga - d) * peso(c.z)
        return c
    for v in mov: v.co = empurra(v, v.co.copy())
    for _ in range(6):                                   # transição sem degrau
        novos = {v: v.co.lerp(sum((e.other_vert(v).co for e in v.link_edges), Vector()) / len(v.link_edges), 0.5)
                 for v in mov if not v.is_boundary}
        for v, c in novos.items():
            c.z = v.co.z; v.co = empurra(v, c)


def gola_alta(bm, P, tag=9):
    """Gola alta de pé (corta-vento): faixa de altura constante 'alt_gola' subindo da costura do decote na direção do
    pescoço, abrindo 'abre_gola' para fora no alto; borda de cima redonda (dobra) e o lado de dentro descendo até a costura."""
    lay = bm.faces.layers.int.get('peca') or bm.faces.layers.int.new('peca')
    laco, corpo = camiseta.decote(bm, P)
    n = len(laco); A = [camiseta._ang(v.co) for v in laco]
    up = Vector(camisa.CIMA_PESCOCO).normalized()
    base = [v.co.copy() for v in laco]
    for _ in range(6):                                   # costura lisa (sem dente) antes de subir a gola
        base = [(base[i - 1] + base[i] * 2 + base[(i + 1) % n]) / 4 for i in range(n)]
    for v, b in zip(laco, base): v.co = b
    H = P['alt_gola']; ab = P.get('abre_gola', 0.004); esp = P['esp_gola']
    D = [Vector((np.cos(a), np.sin(a), 0.0)) for a in A]
    def pt(i, t, dentro=0.0, sobe=0.0):
        return base[i] + up * (H * t + sobe) + D[i] * (ab * t * t - dentro)
    fil = [laco]
    for t in (0.25, 0.5, 0.75, 1.0):
        fil.append([bm.verts.new(pt(i, t)) for i in range(n)])
    for phi in (np.pi / 3, 2 * np.pi / 3, np.pi):
        fil.append([bm.verts.new(pt(i, 1.0, esp / 2 * (1 - np.cos(phi)), esp / 2 * np.sin(phi))) for i in range(n)])
    for t in (0.66, 0.33, 0.06):
        fil.append([bm.verts.new(pt(i, t, esp)) for i in range(n)])
    for a_, b_ in zip(fil[:-1], fil[1:]):
        for i in range(n):
            j = (i + 1) % n
            try:
                f = bm.faces.new((a_[i], a_[j], b_[j], b_[i])); f[lay] = tag
            except ValueError:
                pass
    for i in range(n):
        e = bm.edges.get((laco[i], laco[(i + 1) % n]))
        if e: e.smooth = False
    # nada encosta no pescoço: lado de dentro a >= 5 mm da pele
    for row in fil[1:]:
        for v in row:
            h = corpo.find_nearest(v.co)
            if h[0] is not None and (v.co - h[0]).dot(h[1]) < 0.005: v.co = h[0] + h[1] * 0.005
    return fil


def jaqueta(P=JAQ):
    bm = moletom.base(P)
    camisa.endireitar_boca(bm, P, trecho=0.05)          # = moletom._comum, com o franzido da barra mais curto (4 cm)
    bm.faces.layers.int.new('peca')
    moletom.franzir_punho(bm, P); moletom.franzir_barra(bm, P, comp=P.get('franzir', 0.040))
    moletom._limpar(bm); tapar_furos(bm); moletom._pele(bm, P)
    por_fora_lb1(bm, P.get('fora_lb1', 0.006))
    barra_reta(bm, P)
    punho_reto(bm, P)
    gola_alta(bm, P)
    moletom._acabar(bm, P)
    camiseta.alisar_ombro(bm, P, z0=1.0, voltas=P.get('alisar_ombro', 80))
    alisar_axila(bm, P)                                  # depois do alisar_ombro (a trava de 9 mm dele dobrava a axila)
    lay = bm.faces.layers.int.get('peca'); zb = P['z_barra']
    # bolsos-faca inclinados (vivo 1,8 x 11 cm): topo mais perto do zíper, como na foto
    for lado in ((1, -1) if P.get('bolsos', True) else ()):
        xc, zc, L, W, incl = 0.088, zb + 0.130, 0.100, 0.018, 0.16
        O, D = dt.frente(lado * xc - W / 2, lado * xc + W / 2, zc - L / 2, zc + L / 2, 4, 16)
        for col in O:
            for o in col: o.x -= lado * incl * (o.z - zc)
        dt.grade(bm, moletom._so_tags(bm, {0}), O, D, eleva=0.0016, tag=4)
    z1 = max(v.co.z for f in bm.faces if f[lay] == 9 for v in f.verts if abs(v.co.x) < 0.02 and v.co.y < camisa.C_PESCOCO.y) - 0.004
    moletom._ziper(bm, P, zb - 0.002, z1, {0, 9, 12})
    # cursor do zíper no alto da gola: corpo + puxador
    dent = moletom._so_tags(bm, {7})
    h = dent.ray_cast(Vector((0, -0.4, z1 - 0.010)), Vector((0, 1, 0)), 1.0)
    if h[0] is not None:
        p0 = h[0] + Vector((0, -0.0022, 0))
        antes = set(bm.verts)
        dt.tubo(bm, [p0 + Vector((0, 0, 0.004)), p0 + Vector((0, -0.0003, -0.010))], 0.0048, seg=12, tag=8)   # corpo do cursor
        corpo_c = [v for v in bm.verts if v not in antes]
        for v in corpo_c: v.co.y = p0.y + (v.co.y - p0.y) * 0.45                                         # achatado
        antes = set(bm.verts)
        dt.tubo(bm, [p0 + Vector((0, -0.0030, -0.006)), p0 + Vector((0, -0.0042, -0.026))], 0.0034, seg=12, tag=8)  # puxador
        for v in [v for v in bm.verts if v not in antes]: v.co.y = p0.y - 0.0036 + (v.co.y - (p0.y - 0.0036)) * 0.35
    moletom._limpar(bm); tapar_furos(bm)
    return bm


# ---------------------------------------------------------------- atributos de cor (distâncias assinadas)
# raglan: reta no plano (|x|, z) — do pé da gola até a cava; positivo = lado do ombro
RAG_A = (0.050, 1.150)      # perto da gola
RAG_B = (0.175, 1.000)      # chega na manga


def attr(o, nome, vals):
    a = o.data.attributes.get(nome) or o.data.attributes.new(nome, 'FLOAT', 'POINT')
    a.data.foreach_set('value', np.asarray(vals, dtype=np.float32))


def atributos_jaqueta(o):
    me = o.data; P = np.array([v.co[:] for v in me.vertices])
    ax_ = np.abs(P[:, 0]); z = P[:, 2]
    a = np.array(RAG_A); b = np.array(RAG_B); t = (b - a) / np.linalg.norm(b - a); n = np.array([t[1], -t[0]])
    if n[0] < 0: n = -n                       # normal para fora/cima (lado do ombro)
    rag = (ax_ - a[0]) * n[0] + (z - a[1]) * n[1]
    attr(o, 'a1_rag', rag)
    # manga: coordenada ao longo do braço (s) a partir do ombro e raio até o eixo (r)
    S, axv, L = eixo_braco(1)
    Pm = np.c_[ax_, P[:, 1], z]
    s = (Pm - S) @ axv; r = np.linalg.norm(Pm - (S + np.outer(s, axv)), axis=1)
    attr(o, 'a1_s', s); attr(o, 'a1_r', r)


# ---------------------------------------------------------------- material: tinta por atributo injetada no material de assar
def _no_cor(m):
    """Socket que entra na cor antes da variação do fio (cor_out do texturas.material_assar)."""
    nt = m.node_tree
    for n in nt.nodes:
        if n.type == 'MIX' and n.data_type == 'RGBA' and n.blend_type == 'MULTIPLY' and n.inputs[0].default_value == 1.0:
            lk = n.inputs[6].links
            if lk: return n, lk[0].from_socket
    raise RuntimeError('cor_var não achado')


def eh(A, tag, *ks):
    r = A._val(0.0)
    for k in ks:
        no = A.nt.nodes.new('ShaderNodeMath'); no.operation = 'COMPARE'; A.l(tag, no.inputs[0])
        no.inputs[1].default_value = float(k); no.inputs[2].default_value = 0.1
        r = A.math('MAXIMUM', r, no.outputs[0])
    return r



def atributos_calca(o):
    me = o.data; P = np.array([v.co[:] for v in me.vertices])
    ax_ = np.abs(P[:, 0]); z = P[:, 2]
    attr(o, 'a1_u', z - CALCA_INCL * (ax_ - 0.061))           # altura "inclinada": faixas = fatias de a1_u
    # distância (pelo contorno) até a costura lateral de fora da perna
    lado = np.where(P[:, 0] >= 0, 1.0, -1.0)
    dx = (P[:, 0] - lado * 0.061) * lado; dy = P[:, 1] - 0.030
    ang = np.arctan2(dy, dx); r = np.hypot(dx, dy)
    attr(o, 'a1_lado', np.abs(ang) * r)


# ---------------------------------------------------------------- calça jogger
CALCA_INCL = 0.60          # faixas: sobem 0,6 m por metro para o lado de fora da perna (V apontando para o gancho)
CALCA = dict(z_cos=0.832, folga=0.007, z_coxa=0.56, z_barra=0.096, r_coxa=0.068, r_barra=0.058, vao_entre_pernas=0.004,
             ref=REF_CALCA, cos=0.034, punho=0.036, folga_punho=0.010, trans_punho=0.085)


def punho_tornozelo(bm, P):
    """Elástico do tornozelo: os últimos 'punho' da perna viram um tubo reto (pele + folga, medido no meio do punho, mesmo
    raio em toda a altura — a bainha de dentro fica sempre por dentro); acima, o pano desce afunilando em 'trans'."""
    corpo = corpo_bvh(); zb = P['z_barra']; comp = P['punho']; tr = P.get('trans_punho', 0.065)
    cache = {}
    def r_alvo(lado, d):
        k = (lado, round(np.arctan2(d.y, d.x), 2))
        if k not in cache:
            c = Vector((PERNA[lado][0], 0.034, zb + comp * 0.5))
            h = corpo.ray_cast(c + d * 0.07, -d, 0.08)          # de perto: de longe o raio de dentro batia na outra perna
            cache[k] = ((h[0] - c).dot(d) if h[0] is not None else 0.035) + P['folga_punho']
        return cache[k]
    for v in bm.verts:
        z = v.co.z
        if z > zb + comp + tr: continue
        lado = 1 if v.co.x > 0 else -1; c = Vector((PERNA[lado][0], 0.034, z))
        d = Vector((v.co.x - c.x, v.co.y - c.y, 0)); r = d.length
        if r < 1e-6: continue
        d /= r; alvo = r_alvo(lado, d)
        if z <= zb + comp: v.co = c + d * alvo; continue
        w = min(1.0, max(0.0, (zb + comp + tr - z) / tr)); w = w * w * (3 - 2 * w)
        if r > alvo: v.co = c + d * (r + (alvo - r) * w)
    corpo_min(bm, 0.004)


def corpo_min(bm, folga):
    corpo = corpo_bvh(); bm.normal_update()
    for v in bm.verts:
        h = corpo.find_nearest(v.co)
        if h[0] is not None and (v.co - h[0]).dot(h[1]) < folga: v.co = h[0] + h[1] * folga


def calca_jogger(P=CALCA):
    import shorts
    import bermuda
    bm = calca.base(P)
    # 30/10 (pesos/poses): a perna larga passava do meio e as duas se sobrepunham por dentro (abas no passo, coxa
    # serrilhada) — cada perna fica do seu lado, com o vão de 2 x 'folga_pernas' entre elas (como as bermudas/shorts)
    bermuda.separar_pernas(bm, folga=P.get('folga_pernas', 0.005), z_sep=0.64)
    print('  volume da virilha antes', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    jeans.achatar_virilha(bm)
    print('  volume da virilha depois', round(jeans.volume_virilha(bm) * 1000, 1), 'mm')
    punho_tornozelo(bm, P)
    bermuda.separar_pernas(bm, folga=P.get('folga_pernas', 0.005), z_sep=0.64)
    lay = bm.faces.layers.int.new('peca')
    shorts.cos_elastico(bm, P, lay)
    for l in lacos_borda(bm):                             # barra do tornozelo: borda nivelada, lisa, dobrada para dentro
        if sum(v.co.z for v in l) / len(l) > 0.5: continue
        for _ in range(8):
            cs = [v.co.copy() for v in l]; n = len(l)
            for i in range(n): l[i].co = (cs[i - 1] + cs[i] * 2 + cs[(i + 1) % n]) / 4
        for v in l: v.co.z = P['z_barra']
        camisa.barra_horizontal(bm, l, esp=0.0035, fundo=0.014, tag=11)
    zt = P['z_barra'] + P['punho']                        # punho de elástico = tag 11 (cor própria nas variações)
    for f in bm.faces:
        if f[lay] == 0 and f.calc_center_median().z < zt: f[lay] = 11
    return bm


# ---------------------------------------------------------------- cores (sRGB medidas nas fotos)
def _lin(h):
    import texturas as tx
    return tx.lin(h)


VAR = {
    'rosa':  dict(corpo='#F2558F', pala='#5CC6EE', faixa_larg=0.004, pala_larg=0.044, faixa='#F2558F', manga='#F2558F', elastico='#5CC6EE', bolso='#5CC6EE',
                  calca='#F2558F', perna1='#5CC6EE', perna2='#F2558F', lateral=None, punho_calca='#F2558F'),
    'roxo':  dict(corpo='#4B1B60', pala='#F5B12E', faixa='#E8487C', manga='#4B1B60', elastico='#E8487C', bolso='#E8487C',
                  calca='#4B1B60', perna1='#E8487C', perna2='#F5B12E', lateral='dupla', cor_lateral='#F5B12E', punho_calca='#F5B12E'),
    'azul':  dict(corpo='#1E5BB0', pala='#16AFAE', faixa='#F6D93C', manga='#F6D93C', elastico='#16AFAE', bolso='#F6D93C',
                  calca='#1E5BB0', perna1='#16AFAE', perna2='#F6D93C', lateral='simples', cor_lateral='#F6D93C', punho_calca='#F6D93C'),
}
FAIXA_RAG_PADRAO = 0.020   # largura da faixa raglan (m)
S_MANGA, R_MANGA = 0.030, 0.100
U_DIR = 0.512              # topo do grupo de 3 faixas na perna direita (-X), em a1_u
U_ESQ = 0.489              # topo da faixa única na perna esquerda (+X)
H_FAIXA = 0.065            # altura (vertical) de cada faixa


def _xyz(A):
    s = A.n('ShaderNodeSeparateXYZ'); A.l(A.n('ShaderNodeTexCoord').outputs['Object'], s.inputs[0]); return s.outputs


def _faixa(A, v, a, b):
    return A.math('MULTIPLY', A.math('GREATER_THAN', v, a), A.math('LESS_THAN', v, b))


def _rampa(A, v, a, b):
    """0 em a, 1 em b (suave)."""
    r = A.n('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'); r.inputs['From Min'].default_value = a; r.inputs['From Max'].default_value = b
    A.l(v, r.inputs['Value']); return r.outputs['Result']


def _manga(A, at):
    return A.math('MULTIPLY', A.math('GREATER_THAN', at('a1_s'), S_MANGA), A.math('LESS_THAN', at('a1_r'), R_MANGA))


def regioes_jaqueta(V, P=JAQ):
    L = _lin
    zt = P['z_barra'] + P['barra']; sp = P['manga_fim'] - P['punho']
    def tronco(A, at, tag): return A.math('MULTIPLY', eh(A, tag, 0), A.math('SUBTRACT', 1.0, _manga(A, at)))
    def elastico(A, at, tag):
        X = _xyz(A)
        barra = A.math('MULTIPLY', A.math('LESS_THAN', X['Z'], zt), A.math('GREATER_THAN', at('a1_r'), 0.12))
        punho = A.math('MULTIPLY', A.math('GREATER_THAN', at('a1_s'), sp), A.math('LESS_THAN', at('a1_r'), 0.12))
        return A.math('MULTIPLY', eh(A, tag, 0, 10, 11, 12), A.math('MAXIMUM', barra, punho))
    larg = V.get('pala_larg') or 9.0; FAIXA_RAG = V.get('faixa_larg', FAIXA_RAG_PADRAO)
    R = []
    if V['manga'] != V['corpo']:
        R.append((lambda A, at, tag: A.math('MULTIPLY', _manga(A, at), eh(A, tag, 0)), L(V['manga'])))
    R.append((lambda A, at, tag: A.math('MULTIPLY', tronco(A, at, tag), _faixa(A, at('a1_rag'), 0.0, FAIXA_RAG)), L(V['faixa'])))
    R.append((lambda A, at, tag: A.math('MULTIPLY', tronco(A, at, tag), _faixa(A, at('a1_rag'), FAIXA_RAG, FAIXA_RAG + larg)), L(V['pala'])))
    R.append((elastico, L(V['elastico'])))
    R.append((lambda A, at, tag: eh(A, tag, 4), L(V['bolso'])))
    R.append((lambda A, at, tag: eh(A, tag, 1, 7), L('#F1F1EF')))
    R.append((lambda A, at, tag: eh(A, tag, 8), L('#C9CBCE')))
    return R


def franzidos_jaqueta(P=JAQ, n_barra=62, n_punho=16, amp=1.0):
    """Relevo das pregas do elástico (barra e punhos), sumindo 3 cm acima do elástico."""
    zt = P['z_barra'] + P['barra']; sp = P['manga_fim'] - P['punho']
    S, axv, L = eixo_braco(1); e1, e2 = camisa._base_braco(axv)
    def f(A, at, tag):
        X = _xyz(A)
        h_b = A.math('MULTIPLY', _onda(A, A.math('SUBTRACT', X['Y'], 0.025), X['X'], 6),
                     A.math('MULTIPLY', A.math('SUBTRACT', 1.0, _rampa(A, X['Z'], zt, zt + 0.03)), _rampa(A, at('a1_r'), 0.15, 0.18)))
        # ângulo em volta do braço (x espelhado)
        px = A.n('ShaderNodeCombineXYZ'); A.l(A.math('ABSOLUTE', X['X']), px.inputs['X']); A.l(X['Y'], px.inputs['Y']); A.l(X['Z'], px.inputs['Z'])
        rel = A.n('ShaderNodeVectorMath', operation='SUBTRACT'); A.l(px.outputs[0], rel.inputs[0]); rel.inputs[1].default_value = tuple(float(c) for c in S)
        d1 = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(rel.outputs[0], d1.inputs[0]); d1.inputs[1].default_value = tuple(float(c) for c in e1)
        d2 = A.n('ShaderNodeVectorMath', operation='DOT_PRODUCT'); A.l(rel.outputs[0], d2.inputs[0]); d2.inputs[1].default_value = tuple(float(c) for c in e2)
        h_p = A.math('MULTIPLY', _onda(A, d2.outputs['Value'], d1.outputs['Value'], 4),
                     A.math('MULTIPLY', _rampa(A, at('a1_s'), sp - 0.03, sp), A.math('SUBTRACT', 1.0, _rampa(A, at('a1_r'), 0.09, 0.12))))
        return A.math('MULTIPLY', A.math('ADD', h_b, h_p), amp)
    return [f]


def regioes_calca(V, P=CALCA):
    L = _lin
    R = []
    zt = P['z_barra'] + P['punho']
    def perna(A, neg):
        return A.math('LESS_THAN' if neg else 'GREATER_THAN', _xyz(A)['X'], 0.0)
    def faixa(A, at, tag, neg, u0, u1):
        return A.math('MULTIPLY', A.math('MULTIPLY', perna(A, neg), eh(A, tag, 0)), _faixa(A, at('a1_u'), u0, u1))
    def fx(neg, u0, u1): return lambda A, at, tag: faixa(A, at, tag, neg, u0, u1)
    h = H_FAIXA
    for k, cor in ((0, V['perna1']), (1, V['perna2']), (2, V['perna1'])):
        if cor == V['calca']: continue
        R.append((fx(True, U_DIR - h * (k + 1), U_DIR - h * k), L(cor)))
    R.append((fx(False, U_ESQ - h, U_ESQ), L(V['perna1'])))
    if V['lateral']:
        tiras = [(0.0, 0.014)] if V['lateral'] == 'simples' else [(0.0, 0.0065), (0.0125, 0.019)]
        for a, b in tiras:
            def lat(a=a, b=b):
                return lambda A, at, tag: A.math('MULTIPLY', eh(A, tag, 0, 3), _faixa(A, at('a1_lado'), a - 0.0001, b))
            R.append((lat(), L(V['cor_lateral'])))
    R.append((lambda A, at, tag: A.math('MULTIPLY', eh(A, tag, 0, 11), A.math('LESS_THAN', _xyz(A)['Z'], zt)), L(V['punho_calca'])))
    return R


def franzidos_calca(P=CALCA, n_cos=64, n_punho=16, amp=1.0):
    zt = P['z_barra'] + P['punho']; zc = P['z_cos'] - P['cos']
    def f(A, at, tag):
        X = _xyz(A)
        h_c = A.math('MULTIPLY', _onda(A, A.math('SUBTRACT', X['Y'], 0.03), X['X'], 6), _rampa(A, X['Z'], zc - 0.02, zc))
        ax = A.math('SUBTRACT', A.math('ABSOLUTE', X['X']), 0.061)
        h_p = A.math('MULTIPLY', _onda(A, A.math('SUBTRACT', X['Y'], 0.034), ax, 4), A.math('SUBTRACT', 1.0, _rampa(A, X['Z'], zt, zt + 0.03)))
        return A.math('MULTIPLY', A.math('ADD', h_c, h_p), amp)
    return [f]


def _onda(A, y, x, k):
    """Pregas do elástico: sen(2^k · ângulo) em volta do eixo, sem atan2 (a emenda do ângulo em ±180° riscava o relevo):
    z = (x + iy)/|z| elevado ao quadrado k vezes. Amplitude varia com ruído (elástico franzido não é sanfona)."""
    r = A.math('SQRT', A.math('ADD', A.math('MULTIPLY', x, x), A.math('MULTIPLY', y, y)))
    re = A.math('DIVIDE', x, A.math('MAXIMUM', r, 1e-6)); im = A.math('DIVIDE', y, A.math('MAXIMUM', r, 1e-6))
    for _ in range(k):
        re, im = A.math('SUBTRACT', A.math('MULTIPLY', re, re), A.math('MULTIPLY', im, im)), A.math('MULTIPLY', A.math('MULTIPLY', re, im), 2.0)
    nz = A.n('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 9.0; nz.inputs['Detail'].default_value = 2.0
    A.l(A.n('ShaderNodeTexCoord').outputs['Object'], nz.inputs['Vector'])
    return A.math('MULTIPLY', im, A.math('MULTIPLY_ADD', nz.outputs['Fac'], 0.9, 0.55))


def _aplicar(A, regioes, franzidos, cor, bump, at, tag):
    for cond, c in regioes: cor = A.mix(cond(A, at, tag), cor, c(A, at, tag) if callable(c) else c)
    if bump is not None and franzidos:
        lk = bump.inputs['Height'].links; alt = lk[0].from_socket if lk else A._val(0.0)
        for f in franzidos: alt = A.math('ADD', alt, f(A, at, tag))
        A.l(alt, bump.inputs['Height'])
    return cor


def previa(o, regioes, base, franzidos=()):
    """Material de prévia (viewport) com as mesmas regiões e pregas — conferir antes de assar."""
    import texturas as tx
    m = bpy.data.materials.get('prev_' + o.name) or bpy.data.materials.new('prev_' + o.name); m.use_nodes = True
    nt = m.node_tree; nt.nodes.clear(); A = tx.N(nt)
    out = A.n('ShaderNodeOutputMaterial'); b = A.n('ShaderNodeBsdfPrincipled'); A.l(b.outputs[0], out.inputs[0])
    b.inputs['Roughness'].default_value = 0.45
    bump = A.n('ShaderNodeBump'); bump.inputs['Distance'].default_value = 0.0016; A.l(bump.outputs[0], b.inputs['Normal'])
    tag = A.n('ShaderNodeAttribute', attribute_name='peca', attribute_type='GEOMETRY').outputs['Fac']
    cache = {}
    def at(nm):
        if nm not in cache: cache[nm] = A.n('ShaderNodeAttribute', attribute_name=nm, attribute_type='GEOMETRY').outputs['Fac']
        return cache[nm]
    cor = _aplicar(A, regioes, franzidos, A.mix(0.0, base, base), bump, at, tag)
    A.l(cor, b.inputs['Base Color'])
    o.data.materials.clear(); o.data.materials.append(m)


def faces_sobrepostas(o, N=768):
    """Faces cujo UV (map1) cai em cima de outra face (ilha dobrada do smart_project): rasteriza e conta."""
    me = o.data; uv = me.uv_layers['map1'].data
    dono = np.full((N, N), -1, np.int64); ruins = set()
    for p in me.polygons:
        pts = np.array([uv[li].uv[:] for li in p.loop_indices]) * N
        for k in range(1, len(pts) - 1):
            a, b, c = pts[0], pts[k], pts[k + 1]
            lo = np.floor(np.minimum(np.minimum(a, b), c)).astype(int); hi = np.ceil(np.maximum(np.maximum(a, b), c)).astype(int)
            x0, y0 = max(lo[0], 0), max(lo[1], 0); x1, y1 = min(hi[0], N - 1), min(hi[1], N - 1)
            if x1 < x0 or y1 < y0: continue
            d = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(d) < 1e-12: continue
            X, Y = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            l1 = ((b[1] - c[1]) * (X - c[0]) + (c[0] - b[0]) * (Y - c[1])) / d
            l2 = ((c[1] - a[1]) * (X - c[0]) + (a[0] - c[0]) * (Y - c[1])) / d
            m = (l1 > 0.02) & (l2 > 0.02) & (1 - l1 - l2 > 0.02)
            if not m.any(): continue
            reg = dono[y0:y1 + 1, x0:x1 + 1]
            outros = reg[m & (reg >= 0) & (reg != p.index)]
            if outros.size:
                ruins.add(p.index); ruins.update(int(i) for i in np.unique(outros))
            reg[m] = p.index
    return ruins


def uv_sem_sobreposicao(o, voltas=3):
    """Ilhas dobradas viram ilhas novas (smart_project só nas faces sobrepostas) e tudo é empacotado de novo."""
    import math
    for _ in range(voltas):
        ruins = faces_sobrepostas(o)
        print('  uv: faces sobrepostas', len(ruins))
        if not ruins: return
        me = o.data
        for p in me.polygons: p.select = p.index in ruins
        for w in bpy.context.window_manager.windows:
            for a in w.screen.areas:
                if a.type == 'VIEW_3D':
                    with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0],
                                                   active_object=o, object=o, selected_objects=[o], selected_editable_objects=[o]):
                        bpy.ops.object.mode_set(mode='EDIT')
                        bpy.ops.mesh.select_more()
                        bpy.ops.uv.smart_project(angle_limit=math.radians(40), island_margin=0.004, area_weight=0.0, correct_aspect=True, scale_to_bounds=False)
                        bpy.ops.mesh.select_all(action='SELECT')
                        bpy.ops.uv.pack_islands(rotate=True, margin=0.004)
                        bpy.ops.object.mode_set(mode='OBJECT')
                    break
            break


def area_uv(o):
    """Soma das áreas das faces no UV map1 (0..1). Layout bom ~0,5; UV esmagado num canto (face degenerada fazendo o
    empacotador encolher tudo) fica perto de 0."""
    me = o.data; uv = me.uv_layers['map1'].data; tot = 0.0
    for p in me.polygons:
        pts = [uv[li].uv for li in p.loop_indices]
        a = 0.0
        for i in range(len(pts)):
            x0, y0 = pts[i]; x1, y1 = pts[(i + 1) % len(pts)]; a += x0 * y1 - x1 * y0
        if a == a: tot += abs(a) / 2
    return tot


def preparar_uv(o):
    import texturas as tx
    for k in range(4):
        tx.uv_map1(o); uv_sem_sobreposicao(o)
        a = area_uv(o); print('  uv: área ocupada', round(a, 3))
        if a > 0.25: return
        # face de área zero (degenerada) estraga o empacotamento: some com ela e tenta de novo
        bm = bmesh.new(); bm.from_mesh(o.data)
        bmesh.ops.dissolve_degenerate(bm, edges=bm.edges[:], dist=0.00005); bm.to_mesh(o.data); bm.free()
    raise RuntimeError('UV esmagado em ' + o.name)


def fazer(nome, cfg, regioes, franzidos=(), uv=True):
    """Como texturas.fazer, mas antes de assar pinta as regiões (atributos a1_*) e soma o relevo das pregas do elástico."""
    import texturas as tx
    o = bpy.data.objects[nome]
    for c in o.users_collection:
        lc = bpy.context.view_layer.layer_collection.children.get(c.name)
        if lc: lc.hide_viewport = False; lc.exclude = False
    o.hide_viewport = False; o.hide_render = False; o.hide_set(False)
    if uv: preparar_uv(o)                 # variação de cor: mesmo UV da peça base (a cópia já vem com ele)
    tx.atributo_borda(o)
    m, final, rug, met = tx.material_assar(o, cfg)
    A = tx.N(m.node_tree)
    cv, cor = _no_cor(m)
    tag = [n for n in m.node_tree.nodes if n.type == 'ATTRIBUTE' and n.attribute_name == 'peca'][0].outputs['Fac']
    bump = [n for n in m.node_tree.nodes if n.type == 'BUMP'][0]
    cache = {}
    def at(nm):
        if nm not in cache: cache[nm] = A.n('ShaderNodeAttribute', attribute_name=nm, attribute_type='GEOMETRY').outputs['Fac']
        return cache[nm]
    cor = _aplicar(A, regioes, franzidos, cor, bump, at, tag)
    m.node_tree.links.new(cor, cv.inputs[6])
    s = tx.assar(o, m, final, rug, met, cfg)
    alb, nor, ms = tx.gravar(o, s, cfg)
    tx.material_final(o, alb, nor, ms)
    print(nome, 'ok', len(o.data.polygons), 'faces')


# ---------------------------------------------------------------- tecido (tactel/nylon: poliéster liso de brilho suave)
def cfg_jaqueta(V):
    c = _lin(V['corpo'])
    return dict(tecido='terlenka', tile=0.10, var=0.18, forca_trama=0.30, rugas=0.9, rugas_escala=18.0,
                cores={0: c, 4: _lin(V['bolso']), 9: c, 10: c, 11: c, 12: c, 1: _lin('#F1F1EF'), 7: _lin('#F1F1EF'), 8: _lin('#C9CBCE')},
                rug={0: 0.40, 4: 0.40, 9: 0.40, 10: 0.40, 11: 0.50, 12: 0.50, 1: 0.65, 7: 0.45, 8: 0.30}, metal={8: 0.6},
                linha=c, pesponto=0.35, sem_pesponto=[1, 7, 8, 11, 12], mascara_r=[1, 4, 7], mascara_g=[8])


def cfg_calca(V):
    c = _lin(V['calca'])
    return dict(tecido='terlenka', tile=0.10, var=0.18, forca_trama=0.30, rugas=0.9, rugas_escala=18.0,
                cores={0: c, 3: c, 10: c, 11: c}, rug={0: 0.40, 3: 0.50, 11: 0.50},
                linha=c, pesponto=0.35, sem_pesponto=[3, 11])


def copia(src_nome, nome):
    src = bpy.data.objects[src_nome]
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o, do_unlink=True)
    o = src.copy(); o.data = src.data.copy(); o.name = nome; o.data.name = nome
    for c in src.users_collection: c.objects.link(o)
    return o


def assar_peca(nome, var, tipo, uv=True):
    V = VAR[var]
    if tipo == 'jaqueta':
        fazer(nome, cfg_jaqueta(V), regioes_jaqueta(V), franzidos_jaqueta(), uv=uv)
    else:
        fazer(nome, cfg_calca(V), regioes_calca(V), franzidos_calca(), uv=uv)
