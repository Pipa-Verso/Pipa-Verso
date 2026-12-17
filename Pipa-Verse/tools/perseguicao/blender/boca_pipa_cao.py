# Cão correndo com a PIPA NA BOCA e latindo (11/11/2026, perseguição de pipas). Mesmo galope de galope_cao.py (8 m/s).
# Boca: a abertura é a do latido do próprio kit (ação "Angry", quadro de boca mais aberta, ~24° no cur): cada osso da mandíbula
# (jaw, chin, dentes de baixo, língua, lábio de baixo) vai do repouso até essa pose, relativo à cabeça, pela fração k.
# Pipa: a vareta vertical da pipa realista APROVADA (62 cm) atravessada na boca, presa entre os pré-molares (atrás das presas,
# como cão carrega um graveto); a pipa sai para o lado esquerdo do cão, subindo e inclinada para trás, como uma asa (o vento
# de 8 m/s deita a vela no sentido da corrida). Ela anda junto com a MANDÍBULA (apoiada nos dentes de baixo / língua): no
# latido a boca abre um pouco e fecha de novo nela — nunca solta. Ciclo: 4 passadas (latido duplo "au-au" nas 2 primeiras).
# Uso: g = {"RACA_": "cur"}; exec(open(ARQ).read(), g); g["gerar_boca"]("cao_cur_pipa_boca_latindo")
import bpy, math
from mathutils import Vector, Matrix, Quaternion
B = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/blender/"
_g = {k: v for k, v in globals().items() if k.endswith("_") and not k.startswith("__")}; _g["__name__"] = "galope"
exec(compile(open(B + "galope_cao.py", encoding="utf-8").read(), B + "galope_cao.py", "exec"), _g)
G = _g; arm = G["arm"]; PB = G["PB"]; REST = G["REST"]; sc = bpy.context.scene; RACA = G["RACA"]
CAB = "DEF-spine.011"
MAND = [n for n in ("DEF-jaw_master", "DEF-jaw", "DEF-chin", "DEF-chin.001", "DEF-jaw.L", "DEF-jaw.L.001", "DEF-jaw.R", "DEF-jaw.R.001",
                    "DEF-chin.L", "DEF-chin.R", "DEF-teeth.B", "DEF-tongue", "DEF-tongue.001", "DEF-tongue.002",
                    "DEF-lip.B.L", "DEF-lip.B.L.001", "DEF-lip.B.R", "DEF-lip.B.R.001") if n in PB]

def _boca_aberta():
    """pose (relativa à cabeça) de cada osso da mandíbula no quadro de boca mais aberta do latido do kit"""
    acs = [a for a in bpy.data.actions if a.name.startswith(arm.name + "|") and any(t in a.name for t in globals().get("LATIDO_", ("Angry",)))]
    a = acs[0]; arm.animation_data.action = None; G["zerar"]()
    r0 = REST[CAB].inverted() @ REST["DEF-jaw"]
    arm.animation_data.action = a
    melhor = (0, None)
    f0, f1 = map(int, a.frame_range)
    for f in range(f0, f1 + 1):
        sc.frame_set(f); G["upd"]()
        r = PB[CAB].matrix.inverted() @ PB["DEF-jaw"].matrix
        ang = math.degrees(r0.to_quaternion().rotation_difference(r.to_quaternion()).angle)
        if ang > melhor[0]: melhor = (ang, f)
    sc.frame_set(melhor[1]); G["upd"]()
    rel = {n: PB[CAB].matrix.inverted() @ PB[n].matrix for n in MAND}
    arm.animation_data.action = None; G["zerar"]()
    return melhor, rel
(ANG_MAX, Q_KIT), REL_ABERTA = _boca_aberta()
REL_FECHADA = {n: REST[CAB].inverted() @ REST[n] for n in MAND}

def boca(k):
    """abre a boca na fração k (0 = fechada do repouso, 1 = latido do kit) — depois de posar a cabeça"""
    Mh = PB[CAB].matrix
    for n in MAND:
        a, b = REL_FECHADA[n], REL_ABERTA[n]
        q = a.to_quaternion().slerp(b.to_quaternion(), k); t = a.translation.lerp(b.translation, k)
        M = q.to_matrix().to_4x4(); M.translation = t
        PB[n].matrix = Mh @ M
    G["upd"]()

# ---- latido: fração da boca ao longo da ação (quadros a 120 q/s)
K_BASE = globals().get("K_BASE_", 0.30)        # boca entreaberta segurando a vareta (~7° no cur)
K_LATIDO = globals().get("K_LATIDO_", 0.75)    # abertura do latido (~18° no cur): a vareta continua nos dentes de baixo
CICLOS = globals().get("CICLOS_", 4)
def latidos():
    T = G["T"]; N = T * CICLOS
    # "au-au": dois latidos curtos por série, nas passadas 1 e 2; abre em 4 q (33 ms), segura 3, fecha em 8 (67 ms)
    inicios = [int(0.62 * T), int(0.62 * T) + 16, int(1.62 * T), int(1.62 * T) + 16]
    def k_de(f):
        k = K_BASE
        for i0 in inicios:
            d = f - i0
            if 0 <= d < 4: k = max(k, K_BASE + (K_LATIDO - K_BASE) * G["ss"](d / 4))
            elif 4 <= d < 7: k = max(k, K_LATIDO)
            elif 7 <= d < 15: k = max(k, K_LATIDO + (K_BASE - K_LATIDO) * G["ss"]((d - 7) / 8))
        return k
    return N, k_de, inicios

# ---- pipa
def pipa_obj():
    nome = "Pipa_boca_" + RACA
    ob = bpy.data.objects.get(nome)
    if ob is None:
        src = bpy.data.objects["Pipa_modelo"]
        ob = bpy.data.objects.new(nome, src.data); bpy.data.collections["Pipa_ref"].objects.link(ob)
    ob.hide_viewport = False; ob.hide_render = False; ob.rotation_mode = 'QUATERNION'
    return ob
# a pega (no referencial da MANDÍBULA): ponto da mordida entre os pré-molares, no meio da boca
def ponto_mordida():
    th, tb = REST["DEF-teeth.T"], REST["DEF-teeth.B"]
    a = (th.translation + (th @ Vector((0, G["COMP"]["DEF-teeth.T"], 0, 1))).to_3d()) / 2
    b = (tb.translation + (tb @ Vector((0, G["COMP"]["DEF-teeth.B"], 0, 1))).to_3d()) / 2
    return (a + b) / 2
PEGA_Z = globals().get("PEGA_Z_", 0.045)          # a vareta é mordida a 4,5 cm da ponta de baixo
def matriz_pipa_rest(subir=30.0, tras=25.0, rolar=-20.0, dy=0.0, dz=0.0):
    """pipa no repouso do cão: eixo da vareta vertical (Z da pipa) = lado esquerdo do cão (+X), subindo 'subir' graus e
    voltando 'tras' graus para trás; a vela gira 'rolar' graus em volta da vareta (bordo de ataque para a frente)."""
    P = ponto_mordida() + Vector((0, dy, dz))
    ez = Vector((1, 0, 0))
    ez = Quaternion(Vector((0, 0, 1)), math.radians(tras)) @ ez           # para trás (+Y)
    ez = (ez + Vector((0, 0, math.tan(math.radians(subir))))).normalized()
    ex = Vector((0, -1, 0)); ex = (ex - ez * ex.dot(ez)).normalized()       # horizontal da pipa ~ para a frente
    ex = Quaternion(ez, math.radians(rolar)) @ ex
    ey = ez.cross(ex).normalized()
    R = Matrix((ex, ey, ez)).transposed()
    M = R.to_4x4(); M.translation = P - R @ Vector((0, 0, PEGA_Z))
    return M
PIPA_BASE = None; JAW_BASE = None
def por_pipa(ob):
    """pipa presa na mandíbula: segue a mandíbula desde a pose em que a mordida foi medida (corpo em repouso, boca K_BASE)"""
    ob.matrix_world = arm.matrix_world @ PB["DEF-jaw"].matrix @ JAW_BASE.inverted() @ PIPA_BASE

# ---- pega pela PONTA DE BAIXO da pipa, entre os dentes da frente (incisivos/presa do lado esquerdo), a pipa subindo para o
# lado e para trás por cima do ombro esquerdo; a melhor direção é BUSCADA medindo a malha: nenhum ponto da pipa dentro do
# cão (cabeça, focinho, lábios) e a vareta encostada nos dentes de cima e de baixo (mordida).
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
def bvh_cao():
    dg = bpy.context.evaluated_depsgraph_get(); ev = G["MALHA"].evaluated_get(dg); me = ev.to_mesh()
    W = G["MALHA"].matrix_world; vs = [W @ v.co for v in me.vertices]; fs = [list(p.vertices) for p in me.polygons]
    ev.to_mesh_clear(); return BVHTree.FromPolygons(vs, fs), vs
PIPA_V = None
def _pipa_amostra():
    me = bpy.data.objects["Pipa_modelo"].data
    vs = [v.co.copy() for v in me.vertices]
    perto = [v for v in vs if v.z < 0.08]                 # a ponta (toda) + o resto amostrado
    longe = [v for i, v in enumerate(vs) if v.z >= 0.08 and i % 15 == 0]
    return perto + longe
def matriz_pega(P, az, el, rolar, pega):
    """P = ponto da mordida (espaço do esqueleto); vareta (Z da pipa) sai de P para az (0 = frente, 90 = esquerda, >90 = para
    trás) e el (graus acima da horizontal); a vela gira 'rolar' em volta da vareta; a ponta fica 'pega' metros DENTRO da boca"""
    a, e = math.radians(az), math.radians(el)
    ez = Vector((math.sin(a) * math.cos(e), -math.cos(a) * math.cos(e), math.sin(e))).normalized()
    ref = Vector((0, 0, 1)) if abs(ez.z) < 0.95 else Vector((0, -1, 0))
    ex = (ref - ez * ref.dot(ez)).normalized(); ex = Quaternion(ez, math.radians(rolar)) @ ex
    ey = ez.cross(ex).normalized()
    R = Matrix((ex, ey, ez)).transposed(); M = R.to_4x4(); M.translation = P - ez * pega
    return M
def medir_pega(M, bvh, P):
    """(penetração máx mm, folga mínima mm fora da boca, distância da vareta aos dentes cima/baixo mm)"""
    W = arm.matrix_world; pen = 0.0; folga = 9.0
    for v in PIPA_V:
        p = W @ (M @ v)
        loc, nrm, idx, d = bvh.find_nearest(p, 0.2)
        if loc is None: continue
        dentro_ = (p - loc).dot(nrm) < 0
        if dentro_: pen = max(pen, d)
        elif (p - (W @ P)).length > 0.035: folga = min(folga, d)
    return pen * 1000, folga * 1000
def buscar_pega(k=None, pontos=None):
    global PIPA_V
    PIPA_V = _pipa_amostra()
    arm.animation_data.action = None; G["zerar"](); boca(K_BASE if k is None else k)
    bvh, vs = bvh_cao()
    th, tb = REST["DEF-teeth.T"].translation, REST["DEF-teeth.B"].translation
    frente = (th + tb) / 2
    pontos = pontos or [("incisivos", frente + Vector((0, 0.012, 0))), ("presa_E", frente + Vector((0.022, 0.03, 0)))]
    melhor = None; tab = []
    for nome, P in pontos:
        for az in (70, 90, 110, 130):
            for el in (15, 30, 45, 60):
                for rolar in (0, 45, 90, 135):
                    M = matriz_pega(P, az, el, rolar, globals().get("PEGA_", 0.015))
                    pen, fol = medir_pega(M, bvh, P)
                    tab.append((round(pen, 1), round(fol, 1), nome, az, el, rolar))
                    chave = (pen > 0.5, -min(fol, 40), abs(el - 35))
                    if melhor is None or chave < melhor[0]: melhor = (chave, nome, P, az, el, rolar, pen, fol)
    tab.sort(key=lambda x: (x[0] > 0.5, -x[1]))
    return melhor, tab[:12]

def boca_P(k):
    """ponto da mordida na frente da boca entreaberta k: no meio do vão entre o lábio de cima e o de baixo (linha do meio)"""
    arm.animation_data.action = None; G["zerar"](); boca(k)
    bvh, vs = bvh_cao(); dom = G["_DOM"]; Winv = arm.matrix_world.inverted(); x0 = arm.matrix_world.translation.x
    up = [Winv @ vs[i] for i, n in enumerate(dom) if n.startswith("DEF-lip.T") and abs(vs[i].x - x0) < 0.012]
    lo = [Winv @ vs[i] for i, n in enumerate(dom) if (n.startswith("DEF-lip.B") or n.startswith("DEF-chin")) and abs(vs[i].x - x0) < 0.012]
    fy = min(v.y for v in up)
    zu = min(v.z for v in up if v.y < fy + 0.02); zl = max(v.z for v in lo if v.y < fy + 0.02)
    return Vector((0, fy + 0.012, (zu + zl) / 2)), (zu - zl), bvh
def contato_vareta(M, P, bvh):
    """distância (mm) da vareta, perto da mordida, à malha acima (dentes/lábio de cima) e abaixo (de baixo)"""
    W = arm.matrix_world; cima = baixo = 9.0
    for z in [i * 0.002 for i in range(0, 16)]:
        for dx in (-0.003, 0.003):
            c = W @ (M @ Vector((dx, 0.0, z)))
            for sgn in (1, -1):
                hit = bvh.ray_cast(c, Vector((0, 0, sgn)), 0.03)
                if hit[0] is not None:
                    d = (hit[0] - c).length - 0.003
                    if sgn > 0: cima = min(cima, d)
                    else: baixo = min(baixo, d)
    return cima * 1000, baixo * 1000
def busca_fina(k):
    global PIPA_V
    PIPA_V = _pipa_amostra()
    P0, gap, bvh = boca_P(k)
    melhor = None; tab = []
    for dzm in (-2, 0, 2):
        for dxm in (8, 12, 16):
            P = P0 + Vector((dxm / 1000, 0.006, dzm / 1000))
            for az in (60, 70, 80):
                for el in (5, 10, 15, 20):
                    for rolar in (80, 90, 100):
                        M = matriz_pega(P, az, el, rolar, globals().get("PEGA_", 0.008))
                        pen, fol = medir_pega(M, bvh, P)
                        if pen > 0.3: continue
                        ci, ba = contato_vareta(M, P, bvh)
                        custo = max(ci, 0) + max(ba, 0) - min(fol, 25) * 0.05
                        tab.append((round(custo, 2), round(pen, 2), round(fol, 1), round(ci, 1), round(ba, 1), dxm, dzm, az, el, rolar))
                        if melhor is None or custo < melhor[0]: melhor = (custo, P, az, el, rolar, pen, fol, ci, ba)
    tab.sort()
    return melhor, tab[:8], gap

def gerar_boca(nome, pega=None):
    """pega = (dx_mm, dz_mm, az, el, rolar) sobre o ponto entre os lábios da frente (medida em busca_fina)"""
    global PIPA_BASE, JAW_BASE, PIPA_V
    dxm, dzm, az, el, rolar = pega or globals().get("PEGA_PIPA_", (8, 0, 80, 15, 100))
    P0, gap, bvh = boca_P(K_BASE)
    P = P0 + Vector((dxm / 1000, 0.006, dzm / 1000))
    PIPA_BASE = matriz_pega(P, az, el, rolar, globals().get("PEGA_", 0.008))
    JAW_BASE = PB["DEF-jaw"].matrix.copy()
    PIPA_V = _pipa_amostra()
    pen0, fol0 = medir_pega(PIPA_BASE, bvh, P); ci0, ba0 = contato_vareta(PIPA_BASE, P, bvh)
    ob = pipa_obj()
    N, k_de, inicios = latidos()
    if ob.animation_data and ob.animation_data.action: ob.animation_data.action = None
    acao_obj = bpy.data.actions.get(nome + "_pipa")
    if acao_obj: bpy.data.actions.remove(acao_obj)
    def chave(f, fase, quadro):
        boca(k_de(f)); por_pipa(ob)
        ob.keyframe_insert("location", frame=quadro); ob.keyframe_insert("rotation_quaternion", frame=quadro)
    def cabeca(f, fase):
        # no latido a cabeça dá um tranco curto para a frente/cima (o corpo do latido) — sem mexer na pata
        e = 0.0
        for i0 in inicios:
            d = f - i0
            if 0 <= d < 15: e += -4.0 * math.sin(math.pi * d / 15)
        return e
    def chave_total(f, fase, quadro):
        chave(f, fase, quadro)
    r = G["gerar"](nome, ciclos=CICLOS, extra=(chave_total, cabeca))
    if ob.animation_data and ob.animation_data.action:
        a = ob.animation_data.action; a.name = nome + "_pipa"; a.use_fake_user = True
        a.use_frame_range = True; a.frame_start = 0; a.frame_end = N - 1; a.use_cyclic = True
    r["pega_repouso"] = {"penetracao_mm": round(pen0, 2), "folga_cabeca_mm": round(fol0, 1), "vareta_dente_cima_mm": round(ci0, 1), "vareta_dente_baixo_mm": round(ba0, 1), "vao_labios_mm": round(gap * 1000, 1)}
    r["latidos_quadros"] = inicios; r["boca_graus"] = {"base": round(K_BASE * ANG_MAX, 1), "latido": round(K_LATIDO * ANG_MAX, 1), "kit_max": round(ANG_MAX, 1), "quadro_kit": Q_KIT}
    return r

def _cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(40):
        hit = bvh.ray_cast(o, d, 5.0)
        if hit[0] is None: break
        n += 1; o = hit[0] + d * 1e-5
    return n
def dentro_raios(bvh, p):
    ds = (Vector((1, 0, 0)), Vector((-1, 0, 0)), Vector((0, 0, 1)), Vector((0.3, -1, 0.2)).normalized(), Vector((-0.2, 0.5, -1)).normalized())
    return sum(_cruz(bvh, p, d) % 2 for d in ds) >= 3
def conferir_boca(nome):
    """todos os quadros: pipa x cão (penetração em mm, malha inteira: cabeça, dentes, patas), pipa x chão (menor z),
    vareta x dentes de cima/baixo (mm), abertura da boca (graus)"""
    global PIPA_V
    PIPA_V = _pipa_amostra()
    ob = bpy.data.objects["Pipa_boca_" + RACA]
    a = bpy.data.actions[nome]; arm.animation_data.action = a
    f0, f1 = map(int, a.frame_range)
    me = bpy.data.objects["Pipa_modelo"].data; VS = [v.co.copy() for v in me.vertices][::7]
    pen = (0.0, -1); chao = (9.0, -1); cima = []; baixo = []; abre = []
    r0 = REST[CAB].inverted() @ REST["DEF-jaw"]
    for f in range(f0, f1 + 1):
        sc.frame_set(f); G["upd"]()
        bvh, vs = bvh_cao()
        M = arm.matrix_world.inverted() @ ob.matrix_world
        p_, _ = medir_pega(M, bvh, None) if False else (0, 0)
        W = arm.matrix_world
        for v in PIPA_V:
            p = W @ (M @ v)
            loc, nrm, idx, d = bvh.find_nearest(p, 0.02)
            if loc is None or (p - loc).dot(nrm) >= 0: continue
            if dentro_raios(bvh, p) and d > pen[0]: pen = (d, f)      # confirma por paridade de raios (5 direções)
        z = min((ob.matrix_world @ v).z for v in VS)
        if z < chao[0]: chao = (z, f)
        ci, ba = contato_vareta(M, None, bvh); cima.append(round(ci, 1)); baixo.append(round(ba, 1))
        r = PB[CAB].matrix.inverted() @ PB["DEF-jaw"].matrix
        abre.append(round(math.degrees(r0.to_quaternion().rotation_difference(r.to_quaternion()).angle), 1))
    return {"pipa_dentro_do_cao_mm": (round(pen[0] * 1000, 2), pen[1]), "pipa_menor_z_mm": (round(chao[0] * 1000, 1), chao[1]),
            "vareta_dente_cima_mm(min,max)": (min(cima), max(cima)), "vareta_dente_baixo_mm(min,max)": (min(baixo), max(baixo)),
            "boca_graus(min,max)": (min(abre), max(abre)), "boca_por_quadro": abre[::4], "cima_por_quadro": cima[::4]}
