# Laje Nova — prédios v2 (05/10/2026): contorno já recortado pela planta (nunca invade rua/calçada/escada/rampa/praça/pátio/beira),
# volumes escalonados, terraço, sacadas, cunhais, peitoris, ar-condicionado, telhado de quatro águas, loja com vitrine/toldo/placa.
# Um Empty "Predio_<nome>" por prédio; todas as peças são filhas dele. Janelas/portas/caixas = instâncias do 02_correcoes_0310.
import bpy, bmesh, math, random, sys
from mathutils import Vector, Matrix
D = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
import ln_base
from ln_geo import *
from ln_planta import *
from ln_base import M, srgb, limpar, pm

# ------------------------------------------------------------------ instâncias da Biblioteca_assets (malha compartilhada)
_BASE = {}
def base_lib(nome):
    if nome not in _BASE:
        o = bpy.data.objects[nome]
        bb = [o.matrix_world @ Vector(c) for c in o.bound_box]
        mn = Vector([min(v[i] for v in bb) for i in range(3)]); mx = Vector([max(v[i] for v in bb) for i in range(3)])
        _BASE[nome] = (o, Vector(((mn.x + mx.x) / 2, (mn.y + mx.y) / 2, mn.z)), mx - mn)
    return _BASE[nome]

def inst(nome_obj, lib, pos, yaw, col, pai=None, esc=(1, 1, 1)):
    o, c, _ = base_lib(lib)
    ob = bpy.data.objects.new(nome_obj, o.data)
    col.objects.link(ob)
    M4 = Matrix.Translation(Vector(pos)) @ Matrix.Rotation(yaw, 4, 'Z') @ Matrix.Diagonal((*esc, 1)) @ Matrix.Translation(-c) @ o.matrix_world
    if pai: ob.parent = pai
    ob.matrix_world = M4
    return ob

def dentro(p, poly):
    x, y = p; ins = False
    for i in range(len(poly)):
        x1, y1 = poly[i - 1]; x2, y2 = poly[i]
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1: ins = not ins
    return ins

def mat_parede(cor): return mat("LN_Parede_" + cor, srgb(cor), 0.9)
LONAS = ["c8402f", "2f8a4a", "e2b23a", "3a6fc8", "d9733a"]
NIVEIS_ACIMA = {Z_BAIXO: NIVEL_MEDIO, Z_MEDIO: NIVEL_ALTO, Z_ALTO: None}
# índices de material do corpo
PAR, FRI, LAJ, ROD, TER, SOL, EQP, FER, TEL, PLA = range(10)

def grade(bm, a, b, z0, h, m=FER, passo=0.13):
    """guarda-corpo de ferro: balaústres + corrimão + travessa baixa, de a até b (2D)"""
    a, b = Vector(a[:2]), Vector(b[:2]); L = (b - a).length
    if L < 0.2: return
    d = (b - a) / L; ang = math.atan2(d.y, d.x); k = 0.05
    while k < L:
        p = a + d * k; caixa(bm, p.x - 0.015, p.y - 0.015, z0, p.x + 0.015, p.y + 0.015, z0 + h, m); k += passo
    caixa_rot(bm, (a + b) / 2, L, 0.05, z0 + h - 0.04, z0 + h, ang, m)
    caixa_rot(bm, (a + b) / 2, L, 0.04, z0 + 0.08, z0 + 0.12, ang, m)

def telhado_4aguas(bm, X0, Y0, X1, Y1, z, beiral=0.45, incl=0.42, m=TEL):
    X0 -= beiral; Y0 -= beiral; X1 += beiral; Y1 += beiral
    w, d = X1 - X0, Y1 - Y0; h = incl * min(w, d) / 2
    if w >= d:
        r0 = (X0 + d / 2, (Y0 + Y1) / 2, z + h); r1 = (X1 - d / 2, (Y0 + Y1) / 2, z + h)
    else:
        r0 = ((X0 + X1) / 2, Y0 + w / 2, z + h); r1 = ((X0 + X1) / 2, Y1 - w / 2, z + h)
    c = [bm.verts.new(v) for v in ((X0, Y0, z), (X1, Y0, z), (X1, Y1, z), (X0, Y1, z))]
    R0, R1 = bm.verts.new(r0), bm.verts.new(r1)
    if w >= d:
        fs = [(c[0], c[1], R1, R0), (c[2], c[3], R0, R1), (c[1], c[2], R1), (c[3], c[0], R0)]
    else:
        fs = [(c[1], c[2], R1, R0), (c[3], c[0], R0, R1), (c[0], c[1], R0), (c[2], c[3], R1)]
    for f in fs: bm.faces.new(f).material_index = m
    bm.faces.new((c[3], c[2], c[1], c[0])).material_index = FRI
    return z + h

# ------------------------------------------------------------------ passagens (05/10, Eduardo: "como o jogador vai passar por aqui?")
def aberturas():
    """retângulos (centro, direção da passagem, meio-comprimento, meia-largura, cota) onde NÃO pode haver mureta/grade:
    pontas das pontes/passarelas e topo + pé de cada escada"""
    ab = []
    for nome, a, b, larg, z in PONTES:
        A, B = Vector(P(*a)), Vector(P(*b)); d = (B - A).normalized()
        ab += [(A, d, 1.2, larg / 2, z), (B, d, 1.2, larg / 2, z)]
    for nome, topo, dr, larg, zb, zt in ESCADAS:
        T = Vector(P(*topo)); d = Vector((dr[0], -dr[1])).normalized()
        lances = max(1, round((zt - zb) / 3.0)); comp = PATAMAR + DEGRAUS_LANCE * lances * PISO + (lances - 1) * PATAMAR
        ab += [(T, d, 1.2, larg / 2, zt), (T + d * comp, d, 1.2, larg / 2, zb)]
    return ab

def livres(pa, pb, z, abs_, folga=0.0):
    """trechos (t0, t1) em metros ao longo de pa→pb que não caem em nenhuma abertura na cota z"""
    pa, pb = Vector(pa[:2]), Vector(pb[:2]); L = (pb - pa).length
    if L < 1e-6: return []
    u = (pb - pa) / L; passo = 0.05; n = int(L / passo) + 1
    bloq = []
    for k in range(n + 1):
        q = pa + u * min(L, k * passo); dentro = False
        for c, d, hl, hw, zc in abs_:
            if abs(zc - z) > 1.0: continue
            r = q - c
            if abs(r.dot(d)) <= hl and abs(r.dot(Vector((-d.y, d.x)))) <= hw + folga: dentro = True; break
        bloq.append(dentro)
    out, ini = [], None
    for k, bq in enumerate(bloq):
        t = min(L, k * passo)
        if not bq and ini is None: ini = t
        if bq and ini is not None: out.append((ini, t)); ini = None
    if ini is not None: out.append((ini, L))
    return [(a, b) for a, b in out if b - a > 0.05]

def etapa_predios():
    col = limpar("LN_Predios")
    lista = predios_ajustados(); ABERT = aberturas()
    alt = {p[0]: p[5] + p[6] * PE_DIREITO for p in lista}
    rects = {p[0]: (p[1], p[2], p[3], p[4], p[5]) for p in lista}
    vazios = {}
    for nome, X0, Y0, X1, Y1, zb, nand, cor, frente, ex in lista:
        vazios[nome] = vazio("Predio_" + nome, ((X0 + X1) / 2, (Y0 + Y1) / 2, zb), col)
    bpy.context.view_layer.update()
    mats_base = [M("pilar"), mat("LN_Laje_telhado", srgb("9d9382")), M("muro"), mat("LN_Terracota", srgb("c46a42")),
                 mat("LN_Solar", srgb("23324f"), 0.3), M("concreto"), M("ferro"), mat("LN_Telha", srgb("b4532f"))]
    n_ab = 0
    def tapado(nome, p, z):
        """ponto diante da fachada dentro de outro prédio mais alto que z"""
        for o, (a0, b0, a1, b1, zb2) in rects.items():
            if o != nome and a0 < p.x < a1 and b0 < p.y < b1 and alt[o] > z and zb2 <= z: return True
        return False
    for nome, X0, Y0, X1, Y1, zb, nand, cor, frente, ex in lista:
        rnd = random.Random(sum(map(ord, nome)) * 7)
        e = vazios[nome]; e["andares"] = nand; e["cota_base"] = zb
        e["acesso_telhado"] = "publico" if "a" in ex else "privado"
        e["uso"] = "loja" if "l" in ex else "residencia"
        e["planta_m"] = [round(v, 2) for v in (X0, Y0, X1, Y1)]
        W, Dp = X1 - X0, Y1 - Y0; area_m = W * Dp
        quatro_aguas = ("h" in ex) or (nand <= 2 and area_m < 90 and "a" not in ex and "c" not in ex and rnd.random() < 0.55)
        recuo = (not quatro_aguas and nand >= 2 and min(W, Dp) >= 7 and "a" not in ex and rnd.random() < 0.6)
        H = nand * PE_DIREITO; zt = zb + H
        bm = bmesh.new()
        # --- volumes: base (andares 1..n-1 se recuado) + volume superior
        if recuo:
            frac = rnd.uniform(0.55, 0.7); lado_r = rnd.choice((0, 1))
            if frente in "NS":
                xa, xb = (X0, X0 + W * frac) if lado_r == 0 else (X1 - W * frac, X1); topo = (xa, Y0, xb, Y1)
            else:
                ya, yb = (Y0, Y0 + Dp * frac) if lado_r == 0 else (Y1 - Dp * frac, Y1); topo = (X0, ya, X1, yb)
            vols = [((X0, Y0, X1, Y1), zb, nand - 1), (topo, zb + (nand - 1) * PE_DIREITO, 1)]
        else:
            vols = [((X0, Y0, X1, Y1), zb, nand)]
        for (a0, b0, a1, b1), z0, nf in vols:
            z1 = z0 + nf * PE_DIREITO
            caixa(bm, a0, b0, (z0 - 0.6) if z0 == zb else z0, a1, b1, z1, PAR, mtop=LAJ)
            for k in range(1, nf + 1):                                   # cinta de laje
                z = z0 + k * PE_DIREITO; caixa(bm, a0 - 0.08, b0 - 0.08, z - 0.28, a1 + 0.08, b1 + 0.08, z, FRI)
            for (qx, qy) in ((a0, b0), (a1, b0), (a1, b1), (a0, b1)):        # cunhais nas quinas
                sx = 1 if qx == a0 else -1; sy = 1 if qy == b0 else -1
                caixa(bm, min(qx, qx + sx * 0.45) - 0.04, min(qy, qy + sy * 0.45) - 0.04, z0, max(qx, qx + sx * 0.45) + 0.04, max(qy, qy + sy * 0.45) + 0.04, z1 - 0.28, FRI)
        caixa(bm, X0 - 0.05, Y0 - 0.05, zb - 0.6, X1 + 0.05, Y1 + 0.05, zb + 0.5, ROD)  # rodapé de pedra
        # --- topo: platibanda (privado), mureta + grade (público), terraço do recuo, telhado de 4 águas
        topo_vols = vols[-1:]
        if quatro_aguas:
            telhado_4aguas(bm, X0, Y0, X1, Y1, zt)
        else:
            for (a0, b0, a1, b1), z0, nf in topo_vols:
                z1 = z0 + nf * PE_DIREITO; t = 0.22
                hp = 0.5 if "a" in ex else 0.85
                # mureta (t), capa (+6 cm) e grade de cada lado, interrompidas onde chega ponte ou escada; nas pontas
                # de cada abertura a mureta fecha com uma cabeceira (sem vão entre grade e passagem)
                lados_ = (((a0, b0), (a1, b0), Vector((0, 1))), ((a0, b1), (a1, b1), Vector((0, -1))),
                          ((a0, b0), (a0, b1), Vector((1, 0))), ((a1, b0), (a1, b1), Vector((-1, 0))))
                for pa_, pb_, dentro_ in lados_:
                    pa_, pb_ = Vector(pa_), Vector(pb_); Ll = (pb_ - pa_).length; u_ = (pb_ - pa_) / Ll
                    for t0, t1 in livres(pa_, pb_, z1, ABERT):
                        q0 = pa_ + u_ * t0; q1 = pa_ + u_ * t1; c_ = (q0 + q1) / 2 + dentro_ * (t / 2); ang_ = math.atan2(u_.y, u_.x)
                        ext0 = 0.06 if t0 < 0.01 else 0.0; ext1 = 0.06 if t1 > Ll - 0.01 else 0.0
                        caixa_rot(bm, c_, t1 - t0, t, z1, z1 + hp, ang_, FRI)
                        caixa_rot(bm, c_ + u_ * ((ext1 - ext0) / 2) - dentro_ * 0.015, t1 - t0 + ext0 + ext1, t + 0.09, z1 + hp, z1 + hp + 0.06, ang_, FRI)
                        if "a" in ex:                                         # telhado público: grade sobre a mureta (1,1 m total)
                            grade(bm, q0, q1, z1 + hp + 0.06, GUARDA - hp - 0.06)
                if "t" in ex: caixa(bm, a0 + t, b0 + t, z1, a1 - t, b1 - t, z1 + 0.03, TER)
            if recuo:                                                         # terraço do recuo: piso cerâmico + mureta + grade
                zr = zb + (nand - 1) * PE_DIREITO; (ta0, tb0, ta1, tb1) = vols[1][0]
                caixa(bm, X0 + 0.05, Y0 + 0.05, zr, X1 - 0.05, Y1 - 0.05, zr + 0.03, TER)
                cs = [(X0, Y0), (X1, Y0), (X1, Y1), (X0, Y1)]
                for i in range(4):
                    pa, pb = Vector(cs[i]), Vector(cs[(i + 1) % 4])
                    # trecho da borda fora do volume superior
                    ts = [pa.lerp(pb, j / 40) for j in range(41)]
                    livre = [q for q in ts if not (ta0 - 0.05 <= q.x <= ta1 + 0.05 and tb0 - 0.05 <= q.y <= tb1 + 0.05)]
                    if len(livre) < 2: continue
                    qa, qb = livre[0], livre[-1]
                    caixa_rot(bm, (qa + qb) / 2, (qb - qa).length, 0.2, zr, zr + 0.45, math.atan2(pb.y - pa.y, pb.x - pa.x), FRI)
                    grade(bm, qa, qb, zr + 0.45, GUARDA - 0.45)
        # equipamentos de telhado (só em laje plana)
        if not quatro_aguas:
            (a0, b0, a1, b1), z0, nf = topo_vols[0]; z1 = z0 + nf * PE_DIREITO
            for i in range(rnd.randint(1, 3)):
                cx = rnd.uniform(a0 + 1.0, a1 - 1.0); cy = rnd.uniform(b0 + 1.0, b1 - 1.0)
                caixa(bm, cx - 0.45, cy - 0.32, z1, cx + 0.45, cy + 0.32, z1 + 0.7, EQP)
                caixa(bm, cx - 0.4, cy - 0.33, z1 + 0.15, cx + 0.4, cy - 0.31, z1 + 0.6, FER)
            if rnd.random() < 0.5:
                ax_, ay_ = a0 + 0.8, b1 - 0.8; cilindro(bm, (ax_, ay_), 0.025, z1, z1 + 3.2, FER, 6)
                for k in range(3): caixa(bm, ax_ - 0.7 + k * 0.1, ay_ - 0.02, z1 + 2.6 + k * 0.2, ax_ + 0.7 - k * 0.1, ay_ + 0.02, z1 + 2.63 + k * 0.2, FER)
            if "s" in ex:
                for i in range(3):
                    c = Vector(((a0 + a1) / 2 - 2 + i * 2, (b0 + b1) / 2)); caixa_rot(bm, c, 1.0, 1.7, z1 + 0.3, z1 + 0.42, 0, SOL)
        # --- fachadas
        acima = NIVEIS_ACIMA.get(zb)
        for (a0, b0, a1, b1), z0, nf in vols:
            fach = {"S": (Vector(((a0 + a1) / 2, b0)), Vector((0, -1)), a1 - a0, Vector((1, 0))),
                    "N": (Vector(((a0 + a1) / 2, b1)), Vector((0, 1)), a1 - a0, Vector((-1, 0))),
                    "L": (Vector((a1, (b0 + b1) / 2)), Vector((1, 0)), b1 - b0, Vector((0, 1))),
                    "O": (Vector((a0, (b0 + b1) / 2)), Vector((-1, 0)), b1 - b0, Vector((0, -1)))}
            for lado, (c, n, L, d) in fach.items():
                if acima and dentro(c + n * 1.2, pm(acima)): continue
                yaw = math.atan2(n.y, n.x) + math.pi / 2
                k = max(1, int((L - 1.2) / 2.7)); passo = L / k
                for f in range(nf):
                    zf = z0 + f * PE_DIREITO; andar = round((zf - zb) / PE_DIREITO)
                    for i in range(k):
                        s = -L / 2 + passo * (i + 0.5); p = c + d * s
                        if tapado(nome, p + n * 1.0, zf + 1.5): continue
                        if andar == 0 and lado == frente and abs(s) < 1.7 and z0 == zb: continue
                        if andar == 0 and "l" in ex and lado == frente and z0 == zb:
                            inst(f"{nome}_Vitrine_{lado}{i}", "LIBM_AbGLB_porta_loja", (*(p + n * 0.02), zb), yaw, col, e); n_ab += 1; continue
                        if andar >= 1 and lado == frente and i % 2 == 0 and L >= 5:            # sacada
                            q0 = p - d * 0.95; q1 = p + d * 0.95; q2 = q1 + n * 0.95; q3 = q0 + n * 0.95
                            prisma(bm, [tuple(q0), tuple(q1), tuple(q2), tuple(q3)], zf - 0.12, zf + 0.02, FRI, FRI, base=True)
                            grade(bm, q3, q2, zf + 0.02, 1.05); grade(bm, q0 + n * 0.02, q3, zf + 0.02, 1.05); grade(bm, q1 + n * 0.02, q2, zf + 0.02, 1.05)
                            inst(f"{nome}_PortaSacada_{lado}{f}{i}", "LIB_Porta_sacada", (*(p + n * 0.03), zf + 0.02), yaw, col, e, (1.0, 1.0, 1.05)); n_ab += 1
                            continue
                        inst(f"{nome}_Janela_{lado}{f}{i}", "LIBM_AbGLB_janela_casa", (*(p + n * 0.02), zf + 0.95), yaw, col, e, (1.1, 1.1, 1.15)); n_ab += 1
                        caixa_rot(bm, p + n * 0.08, 1.45, 0.16, zf + 0.86, zf + 0.94, math.atan2(d.y, d.x), FRI)   # peitoril
                        if lado != frente and rnd.random() < 0.18:                                             # ar-condicionado
                            q = p + n * 0.2 + d * 0.9
                            caixa_rot(bm, q, 0.8, 0.3, zf + 0.25, zf + 0.8, math.atan2(d.y, d.x), EQP)
            if z0 == zb:
                c, n, L, d = fach[frente]; yaw = math.atan2(n.y, n.x) + math.pi / 2
                p = c + n * 0.02
                inst(f"{nome}_Porta", "LIBM_AbGLB_porta_predio" if "l" not in ex else "LIBM_AbGLB_porta_loja", (p.x, p.y, zb), yaw, col, e, (0.92, 1, 0.93))
                ang = math.atan2(d.y, d.x)
                caixa_rot(bm, c + n * 0.06 - d * 0.72, 0.16, 0.12, zb, zb + 2.42, ang, FRI); caixa_rot(bm, c + n * 0.06 + d * 0.72, 0.16, 0.12, zb, zb + 2.42, ang, FRI)
                caixa_rot(bm, c + n * 0.06, 1.6, 0.12, zb + 2.3, zb + 2.5, ang, FRI)
                e["porta"] = [round(v, 2) for v in (p.x, p.y, zb)]
                if "l" in ex:                                                  # toldo de lona com sanefa + placa da loja
                    lw = min(L - 1.0, 6.5); bt = bmesh.new()
                    a_0 = c + n * 0.05; a_1 = c + n * 1.5
                    bt.faces.new([bt.verts.new((*(a_0 - d * lw / 2), zb + 2.72)), bt.verts.new((*(a_0 + d * lw / 2), zb + 2.72)),   # 05/10: abaixo da laje da sacada (2,88)
                                  bt.verts.new((*(a_1 + d * lw / 2), zb + 2.45)), bt.verts.new((*(a_1 - d * lw / 2), zb + 2.45))])
                    nseg = max(2, int(lw / 0.32))
                    for j in range(nseg):
                        u0, u1 = -lw / 2 + lw * j / nseg, -lw / 2 + lw * (j + 1) / nseg
                        bt.faces.new([bt.verts.new((*(a_1 + d * u0), zb + 2.45)), bt.verts.new((*(a_1 + d * u1), zb + 2.45)),
                                      bt.verts.new((*(a_1 + d * ((u0 + u1) / 2)), zb + 2.17))])
                    cl = LONAS[sum(map(ord, nome)) % 5]
                    objeto(f"{nome}_Toldo", bt, [mat("LN_Lona_" + cl, srgb(cl), 0.7)], col, e).matrix_world = Matrix.Identity(4)
                    wp = min(L - 1.2, 5.0)
                    kk = max(1, int((L - 1.2) / 2.7)); pp_ = L / kk          # sacada do 1º andar logo acima? (mesma regra das fachadas)
                    sacada = nand >= 2 and L >= 5 and any(abs(-L / 2 + pp_ * (i_ + 0.5)) < wp / 2 + 0.95 for i_ in range(0, kk, 2))
                    if not sacada: caixa_rot(bm, c + n * 0.08, wp, 0.1, zb + 2.98, zb + 3.6, ang, PLA)   # 05/10: placa não atravessa sacada
        cp = LONAS[(sum(map(ord, nome)) + 2) % 5]
        corpo = objeto(f"{nome}_Corpo", bm, [mat_parede(cor)] + mats_base + [mat("LN_Placa_" + cp, srgb(cp), 0.6)], col, e)
        corpo.matrix_world = Matrix.Identity(4)
        # caixa d'água sobre base de concreto (diâmetro 0,9 + 0,1·H, 1,0–2,2 m), só em laje plana
        if ("c" in ex or "r" in ex) and not quatro_aguas:
            (a0, b0, a1, b1), z0, nf = topo_vols[0]; z1 = z0 + nf * PE_DIREITO
            dia = max(1.0, min(2.2, 0.9 + 0.1 * (H + 1)))
            p = (a1 - dia / 2 - 0.8, b1 - dia / 2 - 0.8, z1 + 0.4)
            bb = bmesh.new(); caixa(bb, p[0] - dia / 2 - 0.15, p[1] - dia / 2 - 0.15, z1, p[0] + dia / 2 + 0.15, p[1] + dia / 2 + 0.15, z1 + 0.4, 0)
            if "r" in ex: cilindro(bb, p[:2], dia / 2, z1 + 0.4, z1 + 0.4 + dia * 0.65, 1, 20)
            objeto(f"{nome}_BaseCaixa", bb, [M("concreto"), mat("LN_Caixa_vermelha", srgb("c0392b"), 0.5)], col, e).matrix_world = Matrix.Identity(4)
            if "r" not in ex: inst(f"{nome}_CaixaDagua", "LIB_CaixaDagua", p, rnd.uniform(0, 6.28), col, e, (dia / 2.19,) * 3)
    print("predios", len(lista), "aberturas", n_ab)

ETAPAS = {"predios": etapa_predios}
