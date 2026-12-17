# t06 (26/11/2026): poses NOVAS de segurar na loja (Reelo Pipas), para o Eduardo aprovar.
#  - segurar_rolinho: a mão esquerda por cima do rolinho (eixo atravessado), dedos envolvendo o cilindro de 60 mm, polegar oposto
#    (por baixo/atrás); o braço direito solto ao lado do corpo.
#  - segurar_carretel_novo: o carretel de 22 cm na frente do peito; a mão esquerda por baixo, com a palma na face da aba esquerda e
#    os dedos envolvendo a borda de baixo; a mão direita conduzindo, com a palma na face da aba direita, em cima.
# Mesmo corpo da pose aprovada segurar_carretel (respiração, joelhos destravados, cabeça olhando a peça). Dedos fecham até a malha
# da peça (BVH, com folga medida na malha da mão). Conferências: Biomecanica, torção da pele (≤36°), mão×peça (≤ 8 mm, 0 dentro),
# antebraço/mão × tronco/coxas (0 dentro), resto do corpo × peça.
import bpy, math, json
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
PASTA_FBX = RAIZ + r"\tools\pedidos_2026-11-26b\modelos\novo\Resources\Pipa"
FONTE = RAIZ + r"\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
F, L, U, EIXO = g["F"], g["L"], g["U"], g["EIXO"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]
exec(open(RAIZ + r"\tools\animacao\biomecanica.py", encoding="utf-8").read(), globals())
bio = Biomecanica(G)
sc = bpy.context.scene; M = bpy.data.objects["Default"]
CICLO = 60
# valores finais (26/11, conferidos): rolinho deitado na palma virada para cima (pedido do Eduardo), dedos subindo pelo lado; carretel com a palma
# por baixo da borda da aba esquerda (pegada de beirada de prato) e a direita conduzindo na face da aba direita
PADRAO = {"R_MODO": "cima", "R_TH": 35, "R_ALTURA": 0.22, "R_AFASTA": 0.22, "R_LADO": 0.06, "C_MODO": "borda", "C_G": 55, "C_PH": 55, "C_AFASTA": 0.34, "C_ALTURA": 0.10}
_PAR_FORA = globals().get("PAR", {}) or {}
PAR = dict(PADRAO); PAR.update(_PAR_FORA)
def par(k, v): return PAR.get(k, v)

A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
OMBRO_Z = (P("LeftArm").z + P("RightArm").z) * 0.5
HIP0 = P("Hips")
TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind"); TWF = (0.25, 0.5, 0.75)
def R3(b): return (G.matrix_world @ G.pose.bones[b].matrix).to_3x3().normalized()
REST = {b.name: b.matrix_local.to_3x3().normalized() for b in G.data.bones}
def torcao(a, b):
    q = ((REST[a].inverted() @ REST[b]).inverted() @ R3(a).inverted() @ R3(b)).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
CADEIA = {l: [(l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
              (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "HandBind")] for l in ("Left", "Right")}
def repartir_giro(l):
    for b in TWB: G.pose.bones[l + b].matrix_basis.identity()
    upd()
    fa = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    pred = R3(l + "ForeArm") @ (REST[l + "ForeArm"].inverted() @ REST[l + "Hand"])
    q = (R3(l + "Hand") @ pred.inverted()).to_quaternion()
    if q.w < 0: q.negate()
    t = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(fa), q.w)
    for b, fr in zip(TWB, TWF): rotW(l + b, Quaternion(fa, t * fr))
    return math.degrees(t)

# ---------------------------------------------------------------- malha
GR = {gg.index: gg.name for gg in M.vertex_groups}
dono = {v.index: GR[max(v.groups, key=lambda x: x.weight).group] for v in M.data.vertices if v.groups}
def de(l, parte): return [i for i, n in dono.items() if n.startswith(l + "Hand" + parte)]
DEDOS = ("Index", "Middle", "Ring", "Pinky", "Thumb")
VDEDO = {l: {d: de(l, d) for d in DEDOS} for l in ("Left", "Right")}
SEG = {l: {d: {k: [i for i, n in dono.items() if any(n.startswith(f"{l}Hand{d}{j}") for j in range(k, 4))] for k in (1, 2, 3)} for d in DEDOS} for l in ("Left", "Right")}
VMAO = {l: [i for i, n in dono.items() if n.startswith(l + "Hand")] for l in ("Left", "Right")}
VPALMA = {l: [i for i in VMAO[l] if not any(dono[i].startswith(l + "Hand" + d) for d in DEDOS)] for l in ("Left", "Right")}
CORPO_N = ("HipsBind", "SpineBind", "Spine1Bind", "Spine2Bind", "LeftUpLeg", "RightUpLeg")
VMEMBRO = [i for i, n in dono.items() if n.startswith(("LeftForeArm", "RightForeArm", "LeftHand", "RightHand"))]
DIRS = [Vector((0.31, 0.52, 0.79)).normalized(), Vector((-0.7, 0.2, -0.68)).normalized(), Vector((0.1, -0.95, 0.3)).normalized()]
def cruz(bvh, p, d):
    n = 0; o = p.copy()
    for _ in range(60):
        h = bvh.ray_cast(o, d, 2.0)
        if h[0] is None: break
        n += 1; o = h[0] + d * 1e-5
    return n
def dentro(bvh, p): return all(cruz(bvh, p, d) % 2 == 1 for d in DIRS)
def malha():
    dg = bpy.context.evaluated_depsgraph_get(); me = M.evaluated_get(dg).to_mesh(); W = M.matrix_world
    vw = [W @ v.co for v in me.vertices]; pol = [tuple(p.vertices) for p in me.polygons]
    M.evaluated_get(dg).to_mesh_clear(); return vw, pol
def sdist(bvh, p, raio=0.06):
    r = bvh.find_nearest(p, raio)
    if r[0] is None: return 9.0
    return -r[3] if (r[3] < 0.02 and dentro(bvh, p)) else r[3]
def menor(bvh, vw, idx):
    m = 9.0
    for i in idx: m = min(m, sdist(bvh, vw[i]))
    return m

# ---------------------------------------------------------------- peças
def peca(nome, obj_nome):
    ob = bpy.data.objects.get(obj_nome)
    if ob is not None: return ob
    antes = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=PASTA_FBX + "\\" + nome + ".fbx")
    novos = [o for o in bpy.data.objects if o not in antes]; m0 = [o for o in novos if o.type == 'MESH'][0]
    me = m0.data.copy(); me.name = obj_nome
    for o in novos: bpy.data.objects.remove(o, do_unlink=True)
    if nome.startswith("Rolinho"):
        xs = [v.co.x for v in me.vertices]; ys = [v.co.y for v in me.vertices]; zs = [v.co.z for v in me.vertices]
        c = Vector(((min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2, (min(zs) + max(zs)) / 2))
        for v in me.vertices: v.co -= c
    ob = bpy.data.objects.new(obj_nome, me); sc.collection.objects.link(ob); ob.rotation_mode = 'QUATERNION'
    return ob
def bvh_peca(ob, Mp):
    return BVHTree.FromPolygons([Mp @ v.co for v in ob.data.vertices], [tuple(p.vertices) for p in ob.data.polygons])

# ---------------------------------------------------------------- corpo (o da pose aprovada segurar_carretel)
CABECA = par("CABECA", 14.0)
def corpo(fr):
    fase = 2 * math.pi * fr / CICLO; resp = math.sin(fase)
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = HIP0 - U * 0.012 + U * 0.003 * resp; setW("Hips", Mh)
    rotW("Spine1", Quaternion(EIXO, math.radians(-1.5 - 0.6 * resp)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-1.5)))
    rotW("Neck", Quaternion(EIXO, math.radians(-CABECA * 0.6)))
    rotW("Head", Quaternion(EIXO, math.radians(-CABECA * 0.4)))
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05
        ik2(l + "UpLeg", l + "Leg", l + "Foot", A0[l], polo)
        Mf = Wm(l + "Foot"); Rn = RF[l].to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    return resp

def mao_em(l, Rm, no, polo):
    """punho para que o nó do dedo médio fique em 'no' com a mão no quadro Rm (IK de 2 ossos + quadro da mão + giro na pele)"""
    alvo = no - Rm @ OFF[l]
    ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
    Mh = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
    return repartir_giro(l), (P(l + "Hand") - alvo).length

def zerar_dedos(l, aberto=(0, 8, 10, 6)):
    for d in DEDOS:
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
            pb.rotation_euler = (0, 0, 0) if d == "Thumb" else (math.radians(aberto[k]), 0, 0)
    upd()

def fechar_dedos(l, bvh, folga, lim=(0, 95, 100, 80), so=None):
    """cada falange fecha (flexão em X) até a malha DAQUELE dedo chegar a 'folga' da peça; para antes de entrar"""
    for d in ("Index", "Middle", "Ring", "Pinky"):
        if so and d not in so: continue
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'
            ang = math.degrees(pb.rotation_euler.x)
            passo = par("PASSO", 1.0)   # 1° por vez: a ponta anda ~1 mm, não pula a aba de 7 mm
            while ang < lim[k]:
                pb.rotation_euler = (math.radians(ang + passo), 0, 0); upd()
                vw, _ = malha(); m = menor(bvh, vw, SEG[l][d][k])   # só as falanges que esta junta move
                if m < folga: pb.rotation_euler = (math.radians(ang), 0, 0); upd(); break
                ang += passo

def polegar(l, bvh, folga, faixa1=range(-50, 61, 10), faixa2=range(0, 51, 10), oposto=None, faixaz=(0,)):
    """polegar: o ângulo (base e meio) com a malha do polegar mais perto da peça sem passar da folga"""
    t1, t2, t3 = (G.pose.bones[f"{l}HandThumb{k}"] for k in (1, 2, 3))
    for pb in (t1, t2, t3): pb.rotation_mode = 'XYZ'
    melhor = None
    for az in faixaz:
        for a1 in faixa1:
            for a2 in faixa2:
                t1.rotation_euler = (math.radians(a1), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
                vw, _ = malha(); m = menor(bvh, vw, VDEDO[l]["Thumb"])
                if m < folga: continue
                if oposto is None: nota = m
                else:
                    if m > 0.008: continue
                    ponta = G.matrix_world @ G.pose.bones[f"{l}HandThumb3"].tail
                    nota = (ponta - oposto[0]).dot(oposto[1])       # menor = ponta mais do lado oposto aos dedos
                if melhor is None or nota < melhor[0]: melhor = (nota, a1, a2, az)
    a1, a2, az = (melhor[1], melhor[2], melhor[3]) if melhor else (0, 0, 0)
    t1.rotation_euler = (math.radians(a1), 0, math.radians(az)); t2.rotation_euler = (math.radians(a2), 0, 0); t3.rotation_euler = (math.radians(a2 * 0.7), 0, 0); upd()
    return melhor

def encostar_palma(l, Rm, no, polo, bvh, normal, alvo_mm=3.0, it=6):
    """anda a mão ao longo de 'normal' (da peça para fora) até a malha da palma ficar a alvo_mm da peça"""
    for _ in range(it):
        mao_em(l, Rm, no, polo); vw, _ = malha(); d = menor(bvh, vw, VPALMA[l])
        if d > 1.0: break
        if abs(d * 1000 - alvo_mm) < 0.5: break
        no = no - normal * (d - alvo_mm / 1000.0)
    return no

# ---------------------------------------------------------------- as duas poses
def basis(X, Y): Z = X.cross(Y).normalized(); return Matrix((X, Y, Z)).transposed()
DEDOS_GUARD = {}
def pose_rolinho(fr, ob):
    resp = corpo(fr)
    C = HIP0 + F * par("R_AFASTA", 0.27) + L * par("R_LADO", 0.07) + U * (OMBRO_Z - HIP0.z - par("R_ALTURA", 0.17)) + U * 0.004 * resp
    Mp = Matrix.Translation(C) @ basis(L, U).to_4x4()
    # mão esquerda por cima: dedos para a frente e para baixo em volta do tubo; palma para baixo, no rolinho
    a = math.radians(par("R_ANG", 15.0))
    y_t = (F * math.cos(a) + U * math.sin(a)).normalized(); p_t = (F * math.cos(a - math.pi / 2) + U * math.sin(a - math.pi / 2)).normalized()
    if par("R_MODO", "cima") == "cima":
        # 26/11 (Eduardo: "virar a mão com os dedos pra cima"): palma para CIMA, o rolinho deitado na palma, eixo virado th graus da
        # linha dos ombros para a frente (de frente aparecem o lado e o furo do tubo); dedos sobem envolvendo o lado de fora,
        # polegar do lado de dentro
        th = math.radians(par("R_TH", 35.0))
        A = (L * math.cos(th) + F * math.sin(th)).normalized()
        Mp = Matrix.Translation(C) @ basis(A, U).to_4x4()
        y_t = (A.cross(U)).normalized()
        if y_t.dot(F) < 0: y_t = -y_t                       # dedos para a frente (e para a direita), por baixo e subindo pelo lado
        p_t = U
    bvh = bvh_peca(ob, Mp)
    Rm = quadro_mao("Left", y_t, p_t)
    polo = P("LeftArm") - U * 0.35 + L * 0.35 - F * 0.10
    no0 = C - p_t * (0.030 + 0.021) + y_t * par("R_NO_Y", 0.010)
    if "Left" not in DEDOS_GUARD:
        zerar_dedos("Left")
        no = encostar_palma("Left", Rm, no0, polo, bvh, -p_t)
        DEDOS_GUARD["no_rol"] = no - C
        fechar_dedos("Left", bvh, par("FOLGA", 0.0025))
        DEDOS_GUARD["polegar"] = polegar("Left", bvh, par("FOLGA", 0.0025), oposto=(C, y_t), faixa1=range(-40, 61, 10), faixa2=range(0, 61, 10), faixaz=range(-40, 41, 20))
        DEDOS_GUARD["Left"] = {pb.name: tuple(pb.rotation_euler) for pb in G.pose.bones if pb.name.startswith("LeftHand") and pb.name[8:-1] in DEDOS}
    no = C + DEDOS_GUARD["no_rol"]
    giroE, erroE = mao_em("Left", Rm, no, polo)
    for n, e in DEDOS_GUARD["Left"].items(): pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
    # braço direito solto ao lado do corpo, cotovelo levemente dobrado, a mão no próprio giro do antebraço
    sh = P("RightArm"); l1 = (P("RightForeArm") - sh).length; l2 = (P("RightHand") - P("RightForeArm")).length
    alvo = sh - U * (l1 + l2) * 0.93 - L * par("SOLTO_FORA", 0.06) + F * 0.06
    ik2("RightArm", "RightForeArm", "RightHand", alvo, sh - U * 0.3 - F * 0.3 - L * 0.1)
    G.pose.bones["RightHand"].matrix_basis.identity(); upd()
    zerar_dedos("Right", (0, 15, 20, 12)); repartir_giro("Right")
    upd()
    return Mp, (giroE, erroE)

def pose_carretel(fr, ob):
    resp = corpo(fr)
    C = HIP0 + F * par("C_AFASTA", 0.30) + U * (OMBRO_Z - HIP0.z - par("C_ALTURA", 0.13)) + U * 0.004 * resp
    Mp = Matrix.Translation(C) @ basis(L, U).to_4x4()
    bvh = bvh_peca(ob, Mp)
    FACE = 0.0785
    # esquerda: palma na face de fora da aba esquerda (palma para o centro, −L), dedos para baixo e um pouco à frente, envolvendo a borda
    th = math.radians(par("C_TH", 25.0))
    y_e = (-U * math.cos(th) + F * math.sin(th)).normalized(); p_e = -L
    no_e0 = C + L * (FACE + 0.025) + y_e * par("C_NO_R", 0.060)
    normal_e = L
    if par("C_MODO", "baixo") == "baixo":
        # 26/11 (coordenador): palma POR BAIXO da aba esquerda, dedos para a frente envolvendo a borda de baixo, polegar na face de fora
        b = math.radians(par("C_B", 10.0))
        y_e = (F * math.cos(b) + U * math.sin(b)).normalized(); p_e = (-F * math.sin(b) + U * math.cos(b)).normalized()
        phi = math.radians(par("C_PHI", 25.0))          # nó dos dedos um pouco atrás do ponto mais baixo
        radial = (-U * math.cos(phi) - F * math.sin(phi)).normalized()
        no_e0 = C + L * par("C_AX", 0.060) + radial * par("C_RR", 0.130)
        normal_e = -U
    if par("C_MODO", "baixo") == "borda":
        # palma para cima por baixo da borda da aba esquerda; dedos para dentro (−L, um pouco à frente) passando por baixo da borda e
        # subindo pela face de dentro da aba; polegar na face de fora (pegada de beirada de prato)
        gg = math.radians(par("C_G", 30.0))
        y_e = (-L * math.cos(gg) + F * math.sin(gg)).normalized(); p_e = U
        no_e0 = C + L * par("C_AX", 0.088) - U * par("C_RR", 0.124) + F * par("C_FR", 0.0)
        normal_e = -U
    Re = quadro_mao("Left", y_e, p_e)
    polo_e = P("LeftArm") - U * 0.35 + L * 0.40 - F * 0.15
    # direita: palma na face de fora da aba direita (palma +L), em cima e à frente, dedos para cima e para a frente
    ph = math.radians(par("C_PH", 35.0))
    y_d = (U * math.cos(ph) + F * math.sin(ph)).normalized(); p_d = L
    Rd = quadro_mao("Right", y_d, p_d)
    no_d0 = C - L * (FACE + 0.025) + y_d * par("C_NO_RD", 0.020) - F * 0.01
    polo_d = P("RightArm") - U * 0.35 - L * 0.40 - F * 0.15
    if "Cl" not in DEDOS_GUARD:
        zerar_dedos("Left", (0, 0, 0, 0)); zerar_dedos("Right", (0, 0, 0, 0))
        no_e = encostar_palma("Left", Re, no_e0, polo_e, bvh, normal_e)
        no_d = encostar_palma("Right", Rd, no_d0, polo_d, bvh, -L)
        DEDOS_GUARD["no_e"] = no_e - C; DEDOS_GUARD["no_d"] = no_d - C
        mao_em("Left", Re, no_e, polo_e); mao_em("Right", Rd, no_d, polo_d)
        fechar_dedos("Left", bvh, par("FOLGA", 0.0025))
        polegar("Left", bvh, par("FOLGA", 0.0025))
        fechar_dedos("Right", bvh, par("FOLGA", 0.0025), lim=(0, 20, 20, 15))
        polegar("Right", bvh, par("FOLGA", 0.0025), faixa2=range(0, 31, 10))
        DEDOS_GUARD["Cl"] = {pb.name: tuple(pb.rotation_euler) for pb in G.pose.bones if pb.name[:-1].endswith(DEDOS) and "Hand" in pb.name}
    gE = mao_em("Left", Re, C + DEDOS_GUARD["no_e"], polo_e)
    gD = mao_em("Right", Rd, C + DEDOS_GUARD["no_d"], polo_d)
    for n, e in DEDOS_GUARD["Cl"].items(): pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
    upd()
    return Mp, (gE, gD)

# ---------------------------------------------------------------- gravar + conferir
def gravar(nome, fpose, ob):
    DEDOS_GUARD.clear()
    old = bpy.data.actions.get(nome)
    if old: bpy.data.actions.remove(old)
    acao = bpy.data.actions.new(nome); acao.use_fake_user = True; G.animation_data.action = acao
    oa = bpy.data.actions.get(nome + "_peca")
    if oa: bpy.data.actions.remove(oa)
    if ob.animation_data is None: ob.animation_data_create()
    ob.animation_data.action = bpy.data.actions.new(nome + "_peca"); ob.animation_data.action.use_fake_user = True
    MPS = {}; INFO = None
    for i in range(CICLO + 1):
        Mp, info = fpose(i, ob); INFO = INFO or info
        for pb in G.pose.bones:
            if pb.name.endswith("Bind") and not any(pb.name.endswith(t) for t in TWB): continue
            pb.keyframe_insert("location", frame=i)
            pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
        ob.matrix_world = Mp; MPS[i] = Mp.copy()
        ob.keyframe_insert("location", frame=i); ob.keyframe_insert("rotation_quaternion", frame=i)
    return acao, MPS, INFO

def conferir(acao, ob, MPS):
    G.animation_data.action = None
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); pior, fora = bio.conferir_acao(acao.name)
    G.animation_data.action = acao
    TOR = {}; mao = {"Left": [9, 0], "Right": [9, 0]}; dedos = {}; m_corpo = [9, 0]; corpo_peca = [9, 0]; quem = set()
    for f in range(0, CICLO + 1, 3):
        sc.frame_set(f); upd()
        for l in ("Left", "Right"):
            for a, b in CADEIA[l]:
                v = abs(torcao(a, b)); kk = b.replace(l, l[0] + "_"); TOR[kk] = max(TOR.get(kk, 0), round(v, 1))
        vw, pol = malha(); bvh = bvh_peca(ob, MPS[f])
        for l in ("Left", "Right"):
            for d in DEDOS + ("palma",):
                idx = VPALMA[l] if d == "palma" else VDEDO[l][d]
                for i in idx:
                    r = bvh.find_nearest(vw[i], 0.06)
                    if r[0] is None: continue
                    ins = r[3] < 0.02 and dentro(bvh, vw[i]); dd = -r[3] if ins else r[3]
                    k = f"{l[0]}_{d}"; dedos[k] = min(dedos.get(k, 9), dd)
                    mao[l][0] = min(mao[l][0], dd); mao[l][1] += ins
        tri = [p for p in pol if all(dono.get(x, "").startswith(CORPO_N) for x in p)]
        bt = BVHTree.FromPolygons(vw, tri)
        for i in VMEMBRO:
            r = bt.find_nearest(vw[i], 0.03)
            if r[0] is None: continue
            ins = dentro(bt, vw[i]); m_corpo[0] = min(m_corpo[0], -r[3] if ins else r[3]); m_corpo[1] += ins
            if ins: quem.add(dono[i])
        for i, n in dono.items():
            if n.startswith(("LeftHand", "RightHand")): continue
            r = bvh.find_nearest(vw[i], 0.05)
            if r[0] is None: continue
            ins = r[3] < 0.02 and dentro(bvh, vw[i]); corpo_peca[0] = min(corpo_peca[0], -r[3] if ins else r[3]); corpo_peca[1] += ins
    mm = lambda x: round(x * 1000, 1) if x < 5 else ">30"
    return {"bio": Biomecanica.resumo(pior, fora), "bracos": {k: v for k, v in sorted(pior.items()) if any(s in k for s in ("cotovelo", "punho", "ombro"))},
            "torcao_max": TOR, "mao_menor_mm": {k: mm(v[0]) for k, v in mao.items()}, "mao_dentro": {k: v[1] for k, v in mao.items()},
            "por_dedo_mm": {k: mm(v) for k, v in sorted(dedos.items())},
            "membro_x_corpo_menor_mm": mm(m_corpo[0]), "membro_dentro_corpo": m_corpo[1], "membro_dentro_quem": sorted(quem),
            "corpo_x_peca_menor_mm": mm(corpo_peca[0]), "corpo_dentro_peca": corpo_peca[1]}

if not globals().get("SO_BIBLIOTECA"):
    car = bpy.data.objects.get("carretel_manivela")
    if car: car.hide_set(True); car.hide_render = True
    QUAIS = globals().get("QUAIS", ("rolinho", "carretel"))
    RES = {}
    obr = peca("Rolinho_Linha_Nivel1", "APROVAR_rolinho"); obc = peca("Carretel_Novo", "APROVAR_carretel_novo")
    if "rolinho" in QUAIS:
        acao, MPS, info = gravar("segurar_rolinho", pose_rolinho, obr)
        RES["rolinho"] = conferir(acao, obr, MPS); RES["rolinho"]["giro_antebraco_e_erroIK"] = [round(info[0], 1), round(info[1] * 1000, 1)]
    if "carretel" in QUAIS:
        acao, MPS, info = gravar("segurar_carretel_novo", pose_carretel, obc)
        RES["carretel"] = conferir(acao, obc, MPS); RES["carretel"]["giro_antebraco_E_D"] = [round(info[0][0], 1), round(info[1][0], 1)]
    json.dump(RES, open(RAIZ + r"\tools\pedidos_2026-11-26b\t06_rolinhos\blender\t06_pose_nova_conferencia.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    result = RES
