# Montar na BMX (06/10/2026). Eduardo: "Sim" (parado e montar/descer da BMX); parado_bmx_APROVADA já aprovado.
# O quadro da BMX é alto para o avatar (tubo de cima a 0,59–0,70 m; quadril em pé a 0,745 m; no parado a virilha passa
# rente ao tubo), então ele monta como criança em bike alta:
# - 0: em pé ao lado esquerdo, segurando as duas manoplas, tronco virado para a bike; bike estacionada a 2°.
# - 0–12: puxa a bike para si (inclina até 38°) e dá dois passinhos para fora (o tubo vem na direção dele).
# - 12–15: peso no pé esquerdo.
# - 15–27: a perna direita sobe (joelho alto, como no montar_bike_APROVADA), passa por cima do tubo inclinado e desce do
#   outro lado, por baixo do tubo de baixo, pousando à frente do pedivela.
# - 21–39: endireita a bike (38° → 2°) com o tubo subindo entre as pernas; passinho do pé esquerdo para dentro (29–34) e
#   do direito para fora (34–39), até o lugar do parado.
# - 40–45: igual ao quadro 0 do parado_bmx_APROVADA (emenda com o parado).
# Grava a ação "montar_bmx" (avatar) e "montar_bmx_bike" (inclinação do BMX_Azul). Lê (sem mudar) parado_bmx_APROVADA.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; ss = g["ss"]; curva = g["curva"]
sc = bpy.context.scene
NOME = "montar_bmx"; N = 46; FIM_Q = 40
MANOPLA = {"Left": Vector((0.206, -0.571, 0.920)), "Right": Vector((-0.201, -0.571, 0.921))}
R_MANOPLA = 0.0216
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
def eh_braco(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("Arm", "ForeArm", "Hand"))
def eh_perna(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("UpLeg", "Leg", "Foot", "ToeBase"))

def chaves(f, ks):
    """Interpolação suave (smoothstep) entre chaves (quadro, valor)."""
    if f <= ks[0][0]: return ks[0][1]
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if f <= fb:
            u = ss((f - fa) / (fb - fa))
            return a + (b - a) * u if not isinstance(a, Vector) else a.lerp(b, u)
    return ks[-1][1]

for n in ("pipa_planar", "pipa_pegar", "pipa_guardar", "carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
# ---- fim: quadro 0 do parado aprovado (só leitura)
G.animation_data.action = bpy.data.actions["parado_bmx_APROVADA"]; sc.frame_set(0); upd()
FIM = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
QUAD_FIM = P("Hips") - O
PE_FIM = {l: Wm(l + "Foot") for l in ("Left", "Right")}
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
H_TORN = P("LeftFoot").z - O.z
QUAD_REP = P("Hips") - O
PE0V = {l: RF[l].inverted() @ (P(l + "ToeBase") - P(l + "Foot")) for l in ("Left", "Right")}
def _neutro(l):
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f_ = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return math.degrees(c.angle(f_))
N0 = {l: _neutro(l) for l in ("Left", "Right")}

# ---- roteiro (coordenadas a partir da origem da bike, no chão; x + = esquerda/lado dele, y − = frente)
def V(x, y, z): return Vector((x, y, z))
ALFA = [(0, 2.0), (2, 3.0), (14, 38.0), (24, 38.0), (39, 2.0)]
def alfa(f): return math.radians(chaves(f, ALFA))
def QLf(f): return Quaternion((0, 1, 0), alfa(f))
Q2 = Quaternion((0, 1, 0), math.radians(2.0))
PE_FIM_CHAO = {l: PE_FIM[l].translation - O - U * H_TORN for l in ("Left", "Right")}   # tornozelo do parado, sem a altura
# quadril: no mundo até a perna passar; depois preso ao referencial da bike (virilha sempre acima do tubo) até o parado
QUAD_MUNDO = [(0, V(0.22, -0.33, 0.735)), (3, V(0.225, -0.33, 0.735)), (8, V(0.41, -0.31, 0.73)), (13, V(0.61, -0.28, 0.715)), (15, V(0.64, -0.27, 0.72)), (21, V(0.60, -0.25, 0.715))]
QUAD_BIKE = [(25, V(0.02, -0.22, 0.80)), (32, V(0.0, -0.12, 0.75)), (39, Q2.inverted() @ QUAD_FIM)]
def quadril(f):
    if f <= 21: return chaves(f, QUAD_MUNDO)
    b = QLf(f) @ chaves(f, QUAD_BIKE)
    if f >= 25: return b
    return QUAD_MUNDO[-1][1].lerp(b, ss((f - 21) / 4))
PE_E = [(0, V(0.28, -0.33, 0)), (3, V(0.28, -0.33, 0)), (8, V(0.60, -0.34, 0)), (26, V(0.60, -0.34, 0)), (32, PE_FIM_CHAO["Left"])]
PE_D_CHAO = [(0, V(0.18, -0.33, 0)), (8, V(0.18, -0.33, 0)), (13, V(0.52, -0.30, 0))]
PE_D_AR = [V(0.52, -0.30, 0), V(0.55, -0.27, 0.28), V(0.47, -0.22, 0.52), V(0.25, -0.18, 0.47), V(0.08, -0.16, 0.34), V(-0.02, -0.16, 0.25)]
PD_BIKE = [(24, None), (33, V(-0.26, -0.14, 0.14)), (39, Q2.inverted() @ PE_FIM_CHAO["Right"])]   # pé direito suspenso, no referencial da bike
def pd_bike(f):
    a24 = QLf(24).inverted() @ PE_D_AR[-1]
    ks = [(24, a24)] + PD_BIKE[1:]
    return QLf(f) @ chaves(f, ks)
def passo(ks, f, sobe=0.04, sobe_ate=None):
    """Pé no chão andando entre chaves: levanta um pouco no meio do passo (plano); devolve o alvo do tornozelo."""
    p = chaves(f, ks)
    for (fa, a), (fb, b) in zip(ks, ks[1:]):
        if fa < f < fb and (b - a).length > 0.01:
            sb = sobe_ate if (sobe_ate and fa >= 20) else sobe
            return p + U * (H_TORN + sb * math.sin(math.pi * (f - fa) / (fb - fa)))
    return p + U * H_TORN
def pe(l, f):
    """Alvo do tornozelo (mundo) e a altura do pé acima do chão (para inclinar a ponta só no alto)."""
    if l == "Left": a = passo(PE_E, f, sobe_ate=0.09)
    elif f <= 15: a = passo(PE_D_CHAO, f)
    elif f < 24: a = curva(PE_D_AR, ss((f - 15) / 9)) + U * H_TORN
    else:
        a = pd_bike(f); a = a + U * H_TORN if f < 39 else a + U * H_TORN
        a.z = max(a.z, H_TORN)
    return O + a, a.z - H_TORN

def lado_do_plano(p, f):
    """Distância (m) do ponto ao plano da bike (+ = lado dele) e altura no plano."""
    a = alfa(f); q = p - O
    return q.x * math.cos(a) - q.z * math.sin(a), q.x * math.sin(a) + q.z * math.cos(a)

LOG = []
def pose(f):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    if f >= FIM_Q:
        for n, Mb in FIM.items(): G.pose.bones[n].matrix_basis = Mb
        upd(); return {}
    QL = QLf(f)
    # tronco/cabeça: do em pé para a postura do parado, mais curvado quando a manopla esquerda desce (bike inclinada)
    wb = ss(f / 12)
    for pb in G.pose.bones:
        if eh_braco(pb.name) or eh_perna(pb.name) or pb.name not in FIM or pb.name == "Hips": continue
        b = FIM[pb.name]
        pb.matrix_basis = Matrix.Translation(b.to_translation() * wb) @ Quaternion().slerp(b.to_quaternion(), wb).to_matrix().to_4x4()
    upd()
    G.pose.bones["Hips"].matrix_basis = Quaternion().slerp(FIM["Hips"].to_quaternion(), wb).to_matrix().to_4x4(); upd()
    Mh = Wm("Hips"); Mh.translation = O + quadril(f); setW("Hips", Mh)
    extra = 14.0 * (alfa(f) - math.radians(2)) / math.radians(36)
    rotW("Spine1", Quaternion(EIXO, math.radians(-extra * 0.6))); rotW("Spine2", Quaternion(EIXO, math.radians(-extra * 0.4)))
    rotW("Neck", Quaternion(EIXO, math.radians(extra * 0.6)))
    giro = -30.0 * (1 - ss(f / 7))                                      # começa virado para a bike, depois de frente
    rotW("Spine1", Quaternion(U, math.radians(giro * 0.5))); rotW("Spine2", Quaternion(U, math.radians(giro * 0.5)))
    rotW("Neck", Quaternion(U, math.radians(-giro * 0.6)))
    info = {}
    for l in ("Left", "Right"):
        alvo, alt = pe(l, f)
        fora = L if l == "Left" else -L
        if l == "Right" and 15 <= f < 24:
            u = (f - 15) / 9
            polo = P("RightUpLeg") + F * 0.6 + U * 0.3 + L * (0.15 * math.sin(math.pi * u))   # joelho sobe à frente, por cima do tubo
        else:
            abre = 0.45 * math.sin(math.pi * min(1.0, max(0.0, (f - 1) / 34))) if l == "Left" else 0.0
            polo = P(l + "UpLeg") + F * (0.6 - abre * 0.5) + fora * (0.12 + abre)          # joelho vai para fora (não por cima da ponta do pé)
            if l == "Right" and f < 15:                                                    # passo para fora: joelho longe do tubo que vem descendo
                polo = P("RightUpLeg") + F * 0.6 + L * (0.25 * math.sin(math.pi * min(1.0, max(0.0, (f - 6) / 9))))
        e = ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, polo)
        qf = RF[l].to_quaternion().slerp(PE_FIM[l].to_quaternion(), ss(f / FIM_Q))
        aberto = (20.0 * math.sin(math.pi * min(1.0, max(0.0, (f - 1) / 34)))) if l == "Left" else 0.0
        qf = Quaternion(U, math.radians(aberto)) @ qf                     # ponta do pé para fora, na direção do joelho
        def _tz(qq):
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe_ = (qq @ PE0V[l]).normalized()
            return N0[l] - math.degrees(canela.angle(pe_))
        alvo_p = None
        if l == "Right" and 15 <= f < 24 and alt > 0.06: alvo_p = 12.0 * min(1.0, (alt - 0.06) / 0.10)  # no alto: pé acompanha a canela, ponta p/ baixo
        elif l == "Right" and f >= 24 and alt > 0.005: alvo_p = 6.0                 # suspenso: pé solto, ponta um pouco p/ baixo (misturado pela altura)
        elif alt > 0.03 and _tz(qf) < -15: alvo_p = -18.0              # passo baixo: só abaixa a ponta o bastante (lei: ≤ 20° p/ cima)
        if alvo_p is not None:
            melhor = None
            for p_ in range(-60, 101, 2):
                qq = Quaternion(EIXO, math.radians(-p_)) @ qf
                canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe_ = (qq @ PE0V[l]).normalized()
                tz = N0[l] - math.degrees(canela.angle(pe_))
                if melhor is None or abs(tz - alvo_p) < melhor[0]: melhor = (abs(tz - alvo_p), qq)
            qf = qf.slerp(melhor[1], min(1.0, alt / 0.10)) if (l == "Right" and f >= 24) else melhor[1]
        Mf = Wm(l + "Foot"); Rn = qf.to_matrix().to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        c = (P(l + "Foot") - P(l + "Leg")).normalized(); f_ = (P(l + "ToeBase") - P(l + "Foot")).normalized()
        info[l] = (round(e, 3), round(N0[l] - math.degrees(c.angle(f_))))
    # mãos fechadas nas manoplas (a pegada do parado, girando com a bike)
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = O + QL @ MANOPLA[l]
        y_t = QL @ (F - U * 0.35).normalized(); p_t = QL @ -U
        Rm = quadro_mao(l, y_t, p_t)
        alvo = c - p_t * (R_MANOPLA + 0.024) - Rm @ OFF[l]
        abre_c = 0.35 * math.sin(math.pi * min(1.0, f / 18)) if l == "Left" else 0.0   # cotovelo esquerdo longe do peito enquanto a bike vem
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.35 + fora * (0.30 + abre_c) - F * 0.05)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        info["mao" + l] = round((P(l + "Hand") - alvo).length, 3)
    for n in DEDOS:
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = FIM[n].to_euler('XYZ')
    upd()
    info["joelhoD"] = tuple(round(v, 3) for v in lado_do_plano(P("RightLeg"), f)); info["quad"] = tuple(round(v, 3) for v in lado_do_plano(P("Hips"), f))
    return info

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    info = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    if info: LOG.append(f"{i:2d} a={math.degrees(alfa(i)):4.1f} {info}")
# ---- bike: inclinação animada (BMX_Azul em volta do eixo y, pela origem no chão)
R = bpy.data.objects["BMX_Azul"]; R.rotation_mode = 'XYZ'; R.animation_data_create()
old = bpy.data.actions.get(NOME + "_bike")
if old: bpy.data.actions.remove(old)
ab = bpy.data.actions.new(NOME + "_bike"); ab.use_fake_user = True; R.animation_data.action = ab
for i in range(N):
    R.rotation_euler = (0, alfa(i), 0); R.keyframe_insert("rotation_euler", frame=i)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = 30
print("\n".join(LOG))
