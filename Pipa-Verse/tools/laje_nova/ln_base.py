# Laje Nova — gerador parte 1: terreno, ruas, escadas, rampa, pontes e guarda-corpos (05/10/2026).
# Roda dentro do Blender aberto (fila tools/laje_nova/fila). Cada etapa apaga e refaz só a sua coleção.
import bpy, bmesh, math, random, importlib, sys, os
from mathutils import Vector
D = os.path.dirname(os.path.abspath(__file__)) if "__file__" in globals() else r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova"
if D not in sys.path: sys.path.insert(0, D)
import ln_geo, ln_planta
importlib.reload(ln_geo); importlib.reload(ln_planta)
from ln_geo import *
from ln_planta import *

def srgb(h):
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c)

CORES = {"piso": "d9c3a0", "piso_escuro": "c4a982", "muro": "9c8b74", "muro_claro": "d8cdb6", "asfalto": "4a4a4e", "faixa": "ecebe6",
         "calcada": "cfc0a6", "meiofio": "b3a995", "degrau": "d6ccba", "laje_piso": "c9c1b2", "grama": "6f9a2e", "terra": "7d6a4f",
         "rocha": "8f8270", "ferro": "2b2d30", "telhado": "9d9382", "concreto": "d8d2c4", "pilar": "e6dcc6"}
def M(n): return mat("LN_" + n, srgb(CORES[n]))

def limpar(nome):
    c = bpy.data.collections.get(nome)
    if c:
        for o in list(c.all_objects): bpy.data.objects.remove(o, do_unlink=True)
        for ch in list(c.children): bpy.data.collections.remove(ch)
    return colecao(nome, colecao("Laje_Nova"))

def pm(lst): return [P(*p) for p in lst]

# ------------------------------------------------------------------ terreno
def etapa_terreno():
    col = limpar("LN_Terreno")
    bm = bmesh.new()
    prisma(bm, [(-170, -115), (170, -115), (170, 90), (-170, 90)], -1.0, Z_BAIXO, 0, 1, base=True)
    objeto("Chao_Nivel_Baixo", bm, [M("piso"), M("muro")], col)
    bm = bmesh.new(); prisma(bm, pm(NIVEL_MEDIO), -1.0, Z_MEDIO, 0, 1, base=True)
    objeto("Patamar_Medio", bm, [M("piso"), M("muro")], col)
    bm = bmesh.new(); prisma(bm, [tuple(v) for v in NIVEL_ALTO_REBAIXO_M] if NIVEL_ALTO_REBAIXO_M else pm(NIVEL_ALTO), -1.0, Z_ALTO, 0, 1, base=True)
    objeto("Patamar_Alto", bm, [M("piso"), M("muro")], col)
    bm = bmesh.new(); prisma(bm, pm(LAJE), Z_ALTO - 0.5, Z_LAJE, 0, 1)
    objeto("Laje_Principal_Base", bm, [M("laje_piso"), M("muro_claro")], col)
    # morro atrás (norte): encosta rochosa com mata, começa em Y=72 m
    bm = bmesh.new(); rnd = random.Random(7)
    nx, ny = 66, 24; X0, X1, Y0, Y1 = -125, 125, 72, 130
    vs = []
    for j in range(ny + 1):
        for i in range(nx + 1):
            x = X0 + (X1 - X0) * i / nx; y = Y0 + (Y1 - Y0) * j / ny; t = (y - Y0) / (Y1 - Y0)
            z = Z_ALTO + (2 + 26 * t ** 1.2) * min(1, j / 2) + 2.5 * math.sin(x * 0.11) * math.cos(y * 0.13) * t + rnd.uniform(-0.6, 0.6) * (j > 0)
            if j == 0: z = Z_ALTO - 0.05
            vs.append(bm.verts.new((x, y, z)))
    for j in range(ny):
        for i in range(nx):
            a = j * (nx + 1) + i
            bm.faces.new((vs[a], vs[a + 1], vs[a + nx + 2], vs[a + nx + 1])).material_index = 0 if (i + j) % 5 else 1
    objeto("Morro_Norte", bm, [M("grama"), M("rocha")], col)
    # praça baixa (piso elevado 2 degraus) e canteiro
    x0, y0, x1, y1 = PRACA
    bm = bmesh.new()
    a, b = P(x0, y0), P(x1, y1)
    caixa(bm, a[0], b[1], 0, b[0], a[1], 2 * ESPELHO, 0)
    caixa(bm, a[0] + 6, b[1] - PISO, 0, b[0] - 6, b[1], ESPELHO, 1)       # degrau de acesso pela rua baixa
    objeto("Praca_Piso", bm, [M("piso_escuro"), M("degrau")], col)
    c, r = PRACA_CANTEIRO; bm = bmesh.new()
    cilindro(bm, P(*c), r * S, 2 * ESPELHO, 2 * ESPELHO + 0.45, 0, 32)
    cilindro(bm, P(*c), r * S - 0.35, 2 * ESPELHO + 0.45, 2 * ESPELHO + 0.5, 1, 32)
    objeto("Praca_Canteiro", bm, [M("muro_claro"), M("terra")], col)
    bm = bmesh.new(); prisma(bm, pm(PATIO), Z_MEDIO, Z_MEDIO + 0.03, 0, 0)
    objeto("Patio_Festival_Piso", bm, [M("piso_escuro")], col)
    print("terreno ok")

# ------------------------------------------------------------------ escadas (medidas da demo)
def parede_inclinada(bm, a, b, za, zb, z0, n, esp, m):
    """muro de espessura esp ao longo de a->b (2D), topo de za a zb, base z0, deslocado por n"""
    a = Vector(a); b = Vector(b); n = Vector(n)
    pts = [a, b, b + n * esp, a + n * esp]; tops = [za, zb, zb, za]
    vt = [bm.verts.new((p.x, p.y, t)) for p, t in zip(pts, tops)]
    vb = [bm.verts.new((p.x, p.y, z0)) for p in pts]
    fs = [vt, vb[::-1]] + [(vb[i], vb[(i + 1) % 4], vt[(i + 1) % 4], vt[i]) for i in range(4)]
    for f in fs:
        try: bm.faces.new(f).material_index = m
        except ValueError: pass

def escada(nome, topo_px, dir_px, larg, zb, zt, col, patamar_topo=PATAMAR):
    T = Vector(P(*topo_px)); d = Vector((dir_px[0], -dir_px[1])).normalized(); n = Vector((-d.y, d.x))
    lances = max(1, round((zt - zb) / 3.0)); nd = DEGRAUS_LANCE * lances; esp = (zt - zb) / nd
    bm = bmesh.new(); s = 0.0; z = zt; perfil = []
    # patamar do topo
    caixa_rot(bm, T + d * (patamar_topo / 2), patamar_topo, larg, zb, zt, math.atan2(d.y, d.x), 0); perfil.append((0, zt)); s = patamar_topo
    perfil.append((s, zt))   # 05/10: a mureta fica a 1,1 m também sobre o patamar do topo (antes descia direto e sobrava 0,3 m)
    for l in range(lances):
        for k in range(DEGRAUS_LANCE):
            z -= esp
            caixa_rot(bm, T + d * (s + PISO / 2), PISO, larg, zb, z, math.atan2(d.y, d.x), 0); s += PISO
        perfil.append((s, z))
        if l < lances - 1:
            caixa_rot(bm, T + d * (s + PATAMAR / 2), PATAMAR, larg, zb, z, math.atan2(d.y, d.x), 0); s += PATAMAR; perfil.append((s, z))
    # muretas laterais inclinadas (guarda 1,1 m sobre o bocel), 0,3 m de espessura, por fora da largura.
    # 05/10: se o topo da escada fica DENTRO do tabuleiro de uma ponte (Circuito B), a mureta só começa na borda
    # da ponte — senão vira obstáculo no meio da passarela.
    s0 = 0.0
    for _pn, _a, _b, _lp, _zp in PONTES:
        if abs(_zp - zt) > 0.3: continue
        _A, _B = Vector(P(*_a)), Vector(P(*_b)); _d = (_B - _A).normalized(); _n = Vector((-_d.y, _d.x))
        _s = (T - _A).dot(_d); _lat = (T - _A).dot(_n); dn = d.dot(_n)
        if abs(dn) > 0.5 and abs(_lat) < _lp / 2 - 0.05 and 0 <= _s <= (_B - _A).length:
            s0 = max(s0, (_lp / 2 - _lat * (1 if dn > 0 else -1)) / abs(dn))
    for lado in (-1, 1):
        base = T + n * lado * (larg / 2)
        ant = (0.0, zt)
        for (sx, zx) in perfil[1:]:
            if sx <= s0: ant = (sx, zx); continue
            if ant[0] < s0:                                          # começa no meio do trecho, na borda da ponte
                t = (s0 - ant[0]) / (sx - ant[0]); ant = (s0, ant[1] + (zx - ant[1]) * t)
            parede_inclinada(bm, base + d * ant[0], base + d * sx, ant[1] + GUARDA, zx + GUARDA, zb, n * lado, 0.3, 1); ant = (sx, zx)
    ob_s0 = s0
    ob = objeto(nome, bm, [M("degrau"), M("muro_claro")], col)
    ob["espelho"] = round(esp, 4); ob["piso"] = PISO; ob["degraus"] = nd; ob["largura"] = larg; ob["base"] = zb; ob["topo"] = zt
    ob["comprimento"] = round(s, 2); ob["mureta_desde"] = round(ob_s0, 2)
    return ob, T + d * s

def etapa_escadas():
    col = limpar("LN_Escadas")
    for nome, topo, dr, larg, zb, zt in ESCADAS:
        ob, fim = escada(nome, topo, dr, larg, zb, zt, col, PATAMAR)
        print(nome, "degraus", ob["degraus"], "espelho", ob["espelho"], "comp", ob["comprimento"], "pé em", tuple(round(v, 1) for v in fim))
    etapa_pontes()
    print("escadas ok")

# ------------------------------------------------------------------ pontes do circuito de telhados
def etapa_pontes():
    """tabuleiro 0,3 m + guarda-corpo dos dois lados. 05/10 (Eduardo: "uma grade na frente da escada não faz o
    menor sentido" e depois "tem um buraco na lateral onde deveria ter uma grade"): onde uma escada chega pela
    lateral da ponte, o guarda-corpo daquele lado abre EXATAMENTE na largura livre da escada (entre as muretas) e
    cada trecho de grade entra 0,15 m dentro da mureta da escada — sem fresta entre grade e mureta."""
    colp = limpar("LN_Pontes")
    for nome, a, b, larg, z in PONTES:
        A, B = Vector(P(*a)), Vector(P(*b)); d = (B - A).normalized(); n = Vector((-d.y, d.x)); L = (B - A).length
        bm = bmesh.new()
        vaos = {-1: [], 1: []}
        for en, topo, dr, le, zb, zt in ESCADAS:
            if abs(zt - z) > 0.3: continue
            T = Vector(P(*topo)); sT = (T - A).dot(d); lat = (T - A).dot(n)
            de = Vector((dr[0], -dr[1])).normalized(); dn = de.dot(n)
            if abs(dn) < 0.5 or abs(lat) > larg / 2 + 0.6 or not (-0.5 < sT < L + 0.5): continue   # não sai pela lateral
            lado = 1 if dn > 0 else -1
            vaos[lado].append((sT - le / 2, sT + le / 2)); print(nome, "lado", lado, "abre para", en, "de %.2f a %.2f m" % vaos[lado][-1])
        # o tabuleiro cobre todo o topo da escada (com as muretas) mesmo se ele passar da ponta da ponte
        todos = [v for l_ in vaos.values() for v in l_]
        s_ini = min([0.0] + [v0 - 0.3 for v0, v1 in todos]); s_fim = max([L] + [v1 + 0.3 for v0, v1 in todos])
        A0 = A + d * s_ini; L0 = s_fim - s_ini
        caixa_rot(bm, A0 + d * (L0 / 2), L0, larg, z - 0.3, z, math.atan2(d.y, d.x), 0)
        # ponta que não encosta em telhado na mesma cota leva guarda-corpo atravessado (antes: queda livre)
        dg_ = bpy.context.evaluated_depsgraph_get()
        for s_p, sent in ((s_ini, -1), (s_fim, 1)):
            q = A + d * (s_p + sent * 0.4)
            ok, loc, *_r = bpy.context.scene.ray_cast(dg_, Vector((q.x, q.y, z + 2.0)), Vector((0, 0, -1)), distance=2.6)
            if ok and abs(loc.z - z) < 0.45: continue
            c = A + d * (s_p - sent * 0.075); m0 = c - n * (larg / 2 + 0.15); m1 = c + n * (larg / 2 + 0.15)
            parede_inclinada(bm, m0, m1, z + 0.3, z + 0.3, z, d * sent, 0.15, 1)
            for k in range(int((larg + 0.3) / 0.25) + 1):
                p = m0 + n * k * 0.25 - d * sent * 0.0
                caixa(bm, p.x - 0.02, p.y - 0.02, z + 0.3, p.x + 0.02, p.y + 0.02, z + GUARDA, 2)
            caixa_rot(bm, (m0 + m1) / 2, larg + 0.3, 0.08, z + GUARDA - 0.06, z + GUARDA, math.atan2(n.y, n.x), 2)
            print(nome, "ponta", "inicial" if sent < 0 else "final", "sem telhado: guarda-corpo atravessado")
        for lado in (-1, 1):
            trechos, ini = [], s_ini
            for v0, v1 in sorted(vaos[lado]):
                if v0 > ini: trechos.append((ini, v0 + 0.15))       # grade entra 0,15 m na mureta da escada
                ini = max(ini, v1 - 0.15)
            if ini < s_fim: trechos.append((ini, s_fim))
            for t0, t1 in trechos:
                t0, t1 = max(s_ini, t0), min(s_fim, t1)
                if t1 - t0 < 0.1: continue
                p0 = A + d * t0; p1 = A + d * t1
                parede_inclinada(bm, p0 + n * lado * larg / 2, p1 + n * lado * larg / 2, z + 0.3, z + 0.3, z, n * lado, 0.15, 1)
                for k in range(int((t1 - t0) / 0.25) + 1):
                    p = p0 + d * k * 0.25 + n * lado * (larg / 2 + 0.075)
                    caixa(bm, p.x - 0.02, p.y - 0.02, z + 0.3, p.x + 0.02, p.y + 0.02, z + GUARDA, 2)
                q0 = p0 + n * lado * (larg / 2 + 0.075); q1 = p1 + n * lado * (larg / 2 + 0.075)
                caixa_rot(bm, (q0 + q1) / 2, t1 - t0, 0.08, z + GUARDA - 0.06, z + GUARDA, math.atan2(d.y, d.x), 2)
        objeto(nome, bm, [M("concreto"), M("muro_claro"), M("ferro")], colp)
    print("pontes ok")

# ------------------------------------------------------------------ guarda-corpos no topo dos muros
VAOS = [((590, 288), 3.6), ((665, 588), 3.0), ((1068, 607), 3.0), ((178, 280), 2.3), ((466, 186), 2.0), ((497, 105), 2.0),
        ((985, 284), 7.0), ((1010, 270), 6.0)]

def balaustrada(bm, pts, z, mbase, mfer):
    """mureta 0,3 x 0,25 + pilares a cada ~3 m + balaústres de ferro a cada 0,22 m + corrimão a 1,1 m"""
    acum = 3.0; resto = 0.11
    for i in range(len(pts) - 1):
        a, b = Vector(pts[i]), Vector(pts[i + 1]); L = (b - a).length
        if L < 0.05: continue
        d = (b - a) / L; ang = math.atan2(d.y, d.x); c = (a + b) / 2
        caixa_rot(bm, c, L + 0.02, 0.3, z - 0.05, z + 0.25, ang, mbase)
        caixa_rot(bm, c, L + 0.02, 0.12, z + GUARDA - 0.07, z + GUARDA, ang, mbase)
        k = resto
        while k < L:
            p = a + d * k; caixa(bm, p.x - 0.025, p.y - 0.025, z + 0.25, p.x + 0.025, p.y + 0.025, z + GUARDA - 0.07, mfer); k += 0.22
        resto = k - L
        if acum >= 3.0:
            caixa(bm, a.x - 0.2, a.y - 0.2, z - 0.05, a.x + 0.2, a.y + 0.2, z + GUARDA + 0.1, mbase); acum = 0.0
        acum += L
    p = Vector(pts[-1]); caixa(bm, p.x - 0.2, p.y - 0.2, z - 0.05, p.x + 0.2, p.y + 0.2, z + GUARDA + 0.1, mbase)

def contorno_dentro(pts_px, ids, z, recuo=0.25, em_metros=False):
    m = [tuple(v) for v in pts_px] if em_metros else pm(pts_px); A = area(m); s = 1 if A > 0 else -1
    if ids is None:   # todas as arestas menos as da borda do mapa
        ids = [i for i in range(len(m)) if not (abs(m[i][0]) > 115 and abs(m[(i + 1) % len(m)][0]) > 115) and not (m[i][1] > 100 and m[(i + 1) % len(m)][1] > 100)]
    out = []
    for i in ids:
        a, b = Vector(m[i]), Vector(m[(i + 1) % len(m)]); d = (b - a).normalized(); n = Vector((-d.y, d.x)) * s
        L = (b - a).length; k = 0.0
        while k <= L:
            out.append(a + d * k + n * recuo); k += 0.5
        out.append(None)
    return out

def _chao(dg, x, y):
    """primeiro objeto de chão sob (x, y), atravessando árvores, prédios, postes, lonas e vasos"""
    o = Vector((x, y, 300))
    for _ in range(40):
        ok, loc, n, i, ob, mw = bpy.context.scene.ray_cast(dg, o, Vector((0, 0, -1)))
        if not ok: return None
        nm = ob.name
        if nm in ("Asfalto", "Sinalizacao", "Bueiros") or nm.startswith(("Escada", "Rampa_", "Ponte", "Passarela")): return "via"
        if nm.startswith(("Calcadas", "Patamar", "Chao_", "Praca_", "Patio_", "Laje_Principal", "Morro")): return "chao"
        o = loc - Vector((0, 0, 0.01))
    return None

def _sobre_asfalto(p):
    dg = bpy.context.evaluated_depsgraph_get()
    return _chao(dg, p.x, p.y) in ("via",)

def cortar_vaos(seq):
    vaos = [(Vector(P(*c)), r) for c, r in VAOS]
    seq = [None if (p is not None and _sobre_asfalto(p)) else p for p in seq]
    import ln_ruas
    vaos += [(Vector(q[:2]), RAMPA_LARG / 2 + 0.7) for q in ln_ruas.todas_linhas()["Rampa_S"][0][::2] if q[2] > Z_ALTO - 0.7]
    trechos, cur = [], []
    for p in seq:
        if p is None or any((p - c).length < r for c, r in vaos):
            if len(cur) > 1: trechos.append(cur)
            cur = []
        else:
            cur.append(p)
    if len(cur) > 1: trechos.append(cur)
    return trechos

def etapa_guardas():
    col = limpar("LN_Guarda_corpos")
    bm = bmesh.new()
    for t in cortar_vaos(contorno_dentro(NIVEL_ALTO_REBAIXO_M or NIVEL_ALTO, None, Z_ALTO, em_metros=bool(NIVEL_ALTO_REBAIXO_M))): balaustrada(bm, t, Z_ALTO, 0, 1)
    for t in cortar_vaos(contorno_dentro(NIVEL_MEDIO, GUARDA_MEDIO, Z_MEDIO)): balaustrada(bm, t, Z_MEDIO, 0, 1)
    for t in cortar_vaos(contorno_dentro(LAJE, range(len(LAJE)), Z_LAJE)): balaustrada(bm, t, Z_LAJE, 0, 1)
    objeto("Guarda_corpos", bm, [M("pilar"), M("ferro")], col)
    print("guardas ok")

ETAPAS = {"pontes": etapa_pontes, "terreno": etapa_terreno, "escadas": etapa_escadas, "guardas": etapa_guardas}
