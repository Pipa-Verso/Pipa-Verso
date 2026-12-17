# Reações do NPC aos golpes (05/10/2026, tarefa 5; escolha do Eduardo: "cambaleia, e cai no 3º golpe", depois levanta).
# Mesmo método das aprovadas: cada quadro calculado (splines no tempo + IK), pés no chão pela malha, corpo sólido
# (giro do cotovelo até nenhum braço entrar no corpo). Os NPCs usam o mesmo esqueleto Genies do jogador.
# REACAO = "cambalear" (por enquanto; "cair" e "levantar" depois, uma por vez com aprovação).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\fontes_fixas\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
ss = g["ss"]; lerp = g["lerp"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
REACAO = globals().get("REACAO", "flinch")
# 16/10: cópia do reacoes.py (cambalear APROVADA) só para o FLINCH; o cambalear aprovado não é regenerado por aqui
if REACAO != "flinch": raise SystemExit("flinch.py só gera o flinch (cambalear aprovada: reacoes_cambalear_aprovada_fonte.py)")
if not bpy.data.filepath.endswith("golpes_genies_TODAS_GTA4_2026-10-16.blend"): raise SystemExit("só no golpes_genies_TODAS_GTA4_2026-10-16.blend")
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L
def lado(l): return 1.0 if l == "Left" else -1.0

def spline(knots, t):
    if t <= knots[0][0]: return knots[0][1] * 1.0
    if t >= knots[-1][0]: return knots[-1][1] * 1.0
    i = max(k for k in range(len(knots) - 1) if knots[k][0] <= t)
    (t0, v0), (t1, v1) = knots[i], knots[i + 1]
    def tang(k):
        if k == 0 or k == len(knots) - 1: return v0 * 0.0
        (ta, va), (tb, vb) = knots[k - 1], knots[k + 1]
        return (vb - va) / (tb - ta)
    m0, m1 = tang(i), tang(i + 1); h = t1 - t0; x = (t - t0) / h
    return v0 * (2 * x ** 3 - 3 * x ** 2 + 1) + m0 * ((x ** 3 - 2 * x ** 2 + x) * h) + v1 * (-2 * x ** 3 + 3 * x ** 2) + m1 * ((x ** 3 - x ** 2) * h)

def suave(knots, t):
    """entre poses: cada trecho com início e fim parados (nunca passa do ponto e volta)"""
    if t <= knots[0][0]: return knots[0][1]
    for (t0, v0), (t1, v1) in zip(knots, knots[1:]):
        if t <= t1: return v0 + (v1 - v0) * ss((t - t0) / (t1 - t0))
    return knots[-1][1]

def _ang0():
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd(); c = (P("LeftFoot") - P("LeftLeg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    return math.degrees(math.atan2(c.cross(F).dot(EIXO), c.dot(F)))
ANG_S0 = _ang0()
def tz_de(l, p):
    c = (P(l + "Foot") - P(l + "Leg")); c = c - EIXO * c.dot(EIXO); c.normalize()
    pe = Quaternion(EIXO, math.radians(-p)) @ F
    return math.degrees(math.atan2(c.cross(pe).dot(EIXO), c.dot(pe))) - ANG_S0

# ---------------------------------------------------------------- de pé, relaxado (começo e fim)
LAT_PE = 0.085                     # tornozelos na largura do quadril (quadril a 0,061 do centro)
HZ0 = 0.725                        # joelhos levemente soltos (perna esticada = 0,744)
BRACO = 0.385                      # ombro→punho com o cotovelo levemente dobrado (braço inteiro = 0,41)

ROSTO = [(0, 0.0), (1, 0.0)]
if REACAO == "flinch":
    # FLINCH DE QUEM LEVA ESBARRÃO (plateia da briga, LUT-24: 0,2-0,9 s virando o rosto). Referência: missbrian_3/cower_flinch do GTA IV
    # (36 q, 1,17 s): agacha rápido (pelve -11 cm, joelhos 22->65° até q9), mãos sobem protegendo o rosto (cotovelos 50->110°, ombros
    # 9->50°), tronco 12° p/ frente, corpo gira 13° p/ a direita; volta q9-35. Aqui: mesma ação q0-9, volta comprimida q9-26 (0,9 s no
    # total), pelve desce 7 cm (x0,81 e calcanhar), e o rosto vira p/ o lado oposto (30°) com o queixo recolhido.
    N = 27
    QF = [(0, 0.0), (3, -0.008), (6, -0.025), (9, -0.04), (12, -0.04), (19, -0.015), (26, 0.0)]
    HZ = [(0, HZ0), (3, HZ0 - 0.006), (5, HZ0 - 0.028), (9, HZ0 - 0.068), (11, HZ0 - 0.07), (18, HZ0 - 0.033), (26, HZ0)]
    INC = [(0, 0.0), (3, 2.0), (5, 6.0), (9, 12.0), (11, 12.0), (18, 5.0), (26, 0.0)]          # positivo = p/ frente
    GIRO = [(0, 0.0), (3, -2.0), (5, -5.0), (9, -12.0), (12, -12.0), (20, -4.0), (26, 0.0)]     # negativo = p/ a direita
    CAB = [(0, 0.0), (3, 6.0), (6, 14.0), (10, 16.0), (16, 8.0), (22, 2.0), (26, 0.0)]          # positivo = queixo p/ baixo
    ROSTO = [(0, 0.0), (2, -6.0), (4, -20.0), (7, -28.0), (11, -30.0), (18, -14.0), (23, -3.0), (26, 0.0)]   # rosto vira p/ a direita
    BAL = [(0, 0.0), (26, 0.0)]
    PROT = [(0, 0.0), (9, 1.0), (13, 1.0), (25, 0.0), (26, 0.0)]  # mãos protegem o rosto (v2: um trecho só por fase; v1 tremia)
    PES = {l: dict(f=[(0, 0.0), (26, 0.0)], lat=[(0, (LAT_PE if l == "Left" else -LAT_PE)), (26, (LAT_PE if l == "Left" else -LAT_PE))],
                   z=[(0, 0.0), (26, 0.0)], p=[(0, 0.0), (26, 0.0)]) for l in ("Left", "Right")}
elif REACAO == "cambalear":
    # leva o golpe no rosto: cabeça vai para trás, tronco recua, pé direito pega o corpo atrás, o esquerdo acompanha
    N = 30
    QF = [(0, 0.0), (3, -0.04), (8, -0.14), (14, -0.19), (29, -0.19)]
    HZ = [(0, HZ0), (6, HZ0 - 0.035), (12, HZ0 - 0.045), (20, HZ0 - 0.01), (29, HZ0)]
    INC = [(0, 0.0), (3, -8.0), (6, -13.0), (11, -5.0), (17, 3.0), (24, 1.0), (29, 0.0)]      # negativo = para trás
    GIRO = [(0, 0.0), (3, 9.0), (8, 6.0), (16, 1.0), (29, 0.0)]                              # vira um pouco com o golpe
    CAB = [(0, 0.0), (2, -20.0), (5, -13.0), (10, -3.0), (16, 4.0), (23, 1.0), (29, 0.0)]    # cabeça: negativo = para trás
    BAL = [(0, 0.0), (3, 1.0), (11, 0.0)]                                           # braços jogados pelo susto
    PROT = [(0, 0.0), (2, 0.0), (13, 1.0), (16, 1.0), (27, 0.0), (29, 0.0)]                 # mãos sobem para proteger
    PES = {   # (frente, lado) da bola do pé, altura do levantamento, inclinação (calcanhar para cima)
        "Right": dict(f=[(0, 0.0), (3, 0.0), (9, -0.23), (29, -0.23)], lat=[(0, -LAT_PE), (9, -LAT_PE - 0.03), (29, -LAT_PE - 0.03)],
                      z=[(0, 0.0), (3, 0.0), (5, 0.07), (8, 0.025), (9, 0.0), (29, 0.0)],
                      p=[(0, 0.0), (2, 10.0), (4, 25.0), (7, 16.0), (9, 12.0), (13, 0.0), (29, 0.0)]),
        "Left": dict(f=[(0, 0.0), (10, 0.0), (16, -0.16), (29, -0.16)], lat=[(0, LAT_PE), (29, LAT_PE)],
                     z=[(0, 0.0), (10, 0.0), (12, 0.05), (15, 0.012), (16, 0.0), (29, 0.0)],
                     p=[(0, 0.0), (9, 0.0), (11, 20.0), (14, 12.0), (16, 8.0), (19, 0.0), (29, 0.0)]),
    }
else:
    raise SystemExit("reação ainda não feita: " + REACAO)

def pose(fr):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    giro = spline(GIRO, fr); inc = spline(INC, fr); cab = spline(CAB, fr)
    Mh = Wm("Hips"); Mh.translation = O + F * spline(QF, fr) + U * (spline(HZ, fr) - O.z); setW("Hips", Mh)
    rotW("Hips", Quaternion(U, math.radians(giro * 0.4)))
    rotW("Hips", Quaternion(EIXO, math.radians(-inc * 0.35)))
    for b in ("Spine", "Spine1", "Spine2"):
        rotW(b, Quaternion(U, math.radians(giro * 0.6 / 3)))
        rotW(b, Quaternion(EIXO, math.radians(-inc * 0.65 / 3)))
    rotW("Neck", Quaternion(U, math.radians(-giro * 0.5))); rotW("Head", Quaternion(U, math.radians(-giro * 0.3)))
    rotW("Neck", Quaternion(EIXO, math.radians(-cab * 0.45))); rotW("Head", Quaternion(EIXO, math.radians(-cab * 0.55)))
    _ro = spline(ROSTO, fr); rotW("Neck", Quaternion(U, math.radians(_ro * 0.4))); rotW("Head", Quaternion(U, math.radians(_ro * 0.6)))   # flinch: vira o rosto
    info = {}
    # ---- pernas: bola do pé no chão (ou levantada no passo), joelho para a frente
    for l in ("Left", "Right"):
        pe = PES[l]; fora = fora_de(l); polo = P(l + "UpLeg") + F * 0.6 + fora * 0.12
        b = V(spline(pe["f"], fr) + D_BOLA, spline(pe["lat"], fr), O.z + 0.014 + spline(pe["z"], fr))
        p = spline(pe["p"], fr); a = tornozelo_pitch(b, p)
        for _ in range(40):
            ik2(l + "UpLeg", l + "Leg", l + "Foot", a, polo)
            if tz_de(l, p) <= 18.0 or p >= 40: break
            p += 1.0; a = tornozelo_pitch(b, p)
        Rf = Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
        Mf = Wm(l + "Foot"); Rn = Rf.to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        if p > 0:
            Mt = Wm(l + "ToeBase"); Rt = Quaternion(EIXO, math.radians(min(p, 35))).to_matrix() @ Mt.to_3x3().normalized()
            Rn = Rt.to_4x4(); Rn.translation = Mt.translation; setW(l + "ToeBase", Rn @ Matrix.Diagonal(Mt.to_scale().to_4d()))
        info[l] = (round(p), round(tz_de(l, p)), round((P(l + "Foot") - a).length, 3))
    # ---- braços: soltos ao lado do corpo → jogados pelo susto → mãos na frente do rosto → soltos de novo
    for l in ("Left", "Right"):
        fora = fora_de(l); sh = P(l + "Arm")
        solto = sh + (-U + fora * 0.30 + F * 0.08).normalized() * BRACO
        jogado = sh + (-U * 0.75 + fora * 0.55 - F * 0.12).normalized() * BRACO
        protege = sh + F * 0.27 + U * 0.04 + fora * 0.01             # mãos na largura dos ombros: uma não entra na outra
        alvo = lerp(lerp(solto, jogado, suave(BAL, fr)), protege, suave(PROT, fr))
        # cotovelo sempre para trás/baixo/fora (sem cruzar o plano do braço, senão o antebraço vira de repente)
        polo = sh + lerp(-F * 0.25 - U * 0.12 + fora * 0.16, -F * 0.05 - U * 0.35 + fora * 0.18, suave(PROT, fr))
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        Rm = quadro_mao(l, ante, -fora)                                    # palma para dentro
        def mao():
            Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        mao()
        for d in ("Index", "Middle", "Ring", "Pinky"):
            for k, ang in ((1, 25), (2, 35), (3, 20)):                     # mão relaxada, meio fechada
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        for k, ang in ((1, 10), (2, 15), (3, 10)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(ang), 0, 0)
        upd()
        eixo = (alvo - sh).normalized()
        def com_giro(ang):
            pq = sh + Quaternion(eixo, math.radians(ang * lado(l))) @ (polo - sh)
            ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, pq); mao()
        if MEDIR:
            melhor = (9.0, 0.0)
            for ang in list(range(0, 91, 6)) + list(range(-6, -61, -6)):
                com_giro(ang); dentro = penetracao(l)
                if dentro < melhor[0] - 1e-4: melhor = (dentro, ang)
                if dentro < 0.0015: break
            NOVO[(fr, l)] = melhor[1]; com_giro(melhor[1])
        else:
            com_giro(GIRO_COT.get((fr, l), 0.0))
        # 16/10 (lei: torção <= 36° por junta): o giro da mão vai para os ossos de torção do antebraço (1/4, 1/2, 3/4), como na base_luta
        r0 = G.data.bones[l + "ForeArm"].matrix_local.to_3x3().normalized().inverted() @ G.data.bones[l + "Hand"].matrix_local.to_3x3().normalized()
        Rf_ = Wm(l + "ForeArm").to_3x3().normalized(); qd = (r0.inverted() @ Rf_.inverted() @ Wm(l + "Hand").to_3x3().normalized()).to_quaternion()
        tw = 2 * math.atan2(qd.y, qd.w)
        if tw > math.pi: tw -= 2 * math.pi
        if tw < -math.pi: tw += 2 * math.pi
        eixo_a = (P(l + "Hand") - P(l + "ForeArm")).normalized()
        for k, f_ in ((1, 0.25), (2, 0.5), (3, 0.75)):
            b_ = f"{l}ForeArmTwist{k}Bind"
            if b_ in G.pose.bones: G.pose.bones[b_].matrix_basis.identity(); upd(); rotW(b_, Quaternion(eixo_a, tw * f_))
        upd()
        info[l + "M"] = round((penetracao(l) - FOLGA) * -100, 1)
    return info

# ---------------------------------------------------------------- corpo sólido (mesmo teste do cruzado aprovado)
MESH = bpy.data.objects["Default"]
GRP = {gr.index: gr.name for gr in MESH.vertex_groups}
DONO = [GRP[max(v.groups, key=lambda x: x.weight).group] if v.groups else "" for v in MESH.data.vertices]
FOLGA = 0.010
DIRS = [Vector(d) for d in ((1, 0, 0), (-1, 0, 0), (0, 1, 0), (0, -1, 0), (0, 0, 1), (0, 0, -1))]
def penetracao(l):
    dg = bpy.context.evaluated_depsgraph_get(); me = MESH.evaluated_get(dg).to_mesh(); W = MESH.matrix_world
    vs = [W @ v.co for v in me.vertices]; jt = P(l + "Arm")
    braco = (l + "Hand", l + "ForeArm", l + "Arm", l + "Shoulder")
    tris = [tuple(p.vertices) for p in me.polygons if not any(DONO[i].startswith(braco) or (vs[i] - jt).length < 0.09 for i in p.vertices)]
    rosto = bpy.data.objects.get("unified-face")
    if rosto is not None:
        mr = rosto.evaluated_get(dg).to_mesh(); Wr = rosto.matrix_world; base = len(vs)
        vs += [Wr @ v.co for v in mr.vertices]; tris += [tuple(base + i for i in p.vertices) for p in mr.polygons]
        rosto.evaluated_get(dg).to_mesh_clear()
    arv = BVHTree.FromPolygons(vs, tris); pior = 0.0
    for i in range(len(DONO)):
        v = vs[i]
        if not DONO[i].startswith((l + "Hand", l + "ForeArm", l + "Arm")): continue
        if DONO[i].startswith(l + "Arm") and (v - jt).length < 0.10: continue
        loc, nrm, idx, dist = arv.find_nearest(v)
        if loc is None: continue
        dentro = (v - loc).dot(nrm) < 0
        if dentro:
            n = 0
            for dd in DIRS:
                h = arv.ray_cast(v + dd * 0.0005, dd, 0.6)
                if h[0] is not None and h[1].dot(dd) > 0: n += 1
            dentro = n >= 5
        prec = dist + FOLGA if dentro else FOLGA - dist
        pior = max(pior, prec)
    MESH.evaluated_get(dg).to_mesh_clear()
    return pior
NOVO = {}; MEDIR = False; GIRO_COT = {}

NOME = "reacao_" + REACAO
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
MEDIR = True
for i in range(N): pose(i)
for l in ("Left", "Right"):
    bruto = [NOVO.get((i, l), 0.0) for i in range(N)]
    dil = [max(bruto[max(0, i - 2):i + 3], key=abs) for i in range(N)]
    for _ in range(2): dil = [sum(dil[max(0, i - 2):i + 3]) / len(dil[max(0, i - 2):i + 3]) for i in range(N)]
    for i in range(N): GIRO_COT[(i, l)] = dil[i]
    print(l, "giro do cotovelo (graus):", [round(x) for x in dil])
MEDIR = False
LOG = []
for i in range(N):
    info = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and "ForeArmTwist" not in pb.name: continue   # (torção do antebraço é animada)
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    LOG.append(f"{i:2d} E {info['Left']} D {info['Right']} folga mãoE {info['LeftM']} cm  mãoD {info['RightM']} cm")
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0)
print(NOME, N, "quadros"); print("\n".join(LOG))
bpy.ops.wm.save_mainfile(); print("salvo em", bpy.data.filepath)   # salva após cada geração
