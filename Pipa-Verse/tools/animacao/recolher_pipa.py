# Recolher a pipa — v2 (05/10/2026). Eduardo: "ele não gira o carretel, gira a manivela do carretel"; a mão esquerda
# segura o carretel pelo eixo e a direita gira a manivela; referência: menino com a carretilha na frente da barriga,
# eixo atravessado, uma mão de cada lado. Corpo parado, olhando para cima (pipa). Nada de mão/antebraço dentro do corpo
# (checar_colisao_corpo.py em todos os quadros).
# Carretel = carretel_manivela (APROVADO): malha com eixo em Z local (+Z lado da manivela), centro do tambor z = 0,049,
# manivela a 3,4 cm do eixo, ponta de eixo do outro lado; escala do jogo K. Manivela à direita (-L), eixo à esquerda (+L).
# 1 volta da manivela por ciclo de 0,6 s (18 quadros); o tambor gira junto; a manivela desce pela frente (enrola a
# linha que vem de cima/frente). Grava SÓ a ação "recolher_pipa" e a ação do objeto carretel_manivela.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]
sc = bpy.context.scene
NOME = "recolher_pipa"; CICLO = 18; N = CICLO + 1                 # quadro 18 = quadro 0 (laço)

# ---- carretel (escala do jogo)
K = 0.145 / 0.165
X_ABA = 0.055 * K                                                # face de fora das abas, a partir do centro do tambor
R_MAN = 0.034 * K; R_PUX = 0.0155 * K                             # raio da manivela; raio do puxador
R_EIXO = 0.012 * K                                               # ponta de eixo (lado esquerdo)
R_TAMBOR = 0.041 * K

# ---- repouso
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
OMBRO_Z = (P("LeftArm").z + P("RightArm").z) * 0.5
HIP0 = P("Hips")
AFASTA = globals().get("AFASTA", 0.27)                            # tambor à frente do quadril (barriga livre)
ALTURA = globals().get("ALTURA", 0.24)                            # abaixo dos ombros
C = Vector((HIP0.x, HIP0.y, 0)) + F * AFASTA + U * (OMBRO_Z - ALTURA)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
Mr = Wm("RightHand").to_3x3().normalized().inverted()
LARG_NO = (Mr @ (P("RightHandIndex1") - P("RightHandMiddle1"))).length
D_MAO = X_ABA + 0.007 + LARG_NO                                  # nó do médio: indicador encostado (sem entrar) na aba

def ang(t): return 2 * math.pi * t                               # manivela/tambor: o alto vai para a frente e desce pela frente

def punho(l, ponto_eixo, y_t, p_t, raio):
    """Punho fechado num cilindro paralelo a L passando por ponto_eixo: alvo do pulso e rotação da mão."""
    Rm = quadro_mao(l, y_t, p_t)
    no = ponto_eixo - p_t * (raio + 0.021) + y_t * 0.016
    return no - Rm @ OFF[l], Rm

def pose(fr):
    t = fr / CICLO
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = HIP0 - U * 0.012; setW("Hips", Mh)       # joelhos destravados
    rotW("Spine1", Quaternion(EIXO, math.radians(-1.5)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-1.5)))
    rotW("Neck", Quaternion(EIXO, math.radians(10)))                # olha para cima, para a pipa (+ = para cima)
    rotW("Head", Quaternion(EIXO, math.radians(6)))
    info = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05
        ik2(l + "UpLeg", l + "Leg", l + "Foot", A0[l], polo)
        Mf = Wm(l + "Foot"); Rn = RF[l].to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    # dedos para a frente e para baixo, palma para baixo e para trás (pegada de guidão; polegar do lado da aba)
    y_t = (F * math.cos(math.radians(30)) - U * math.sin(math.radians(30))).normalized()
    p_t = (-U * math.cos(math.radians(30)) - F * math.sin(math.radians(30))).normalized()
    a = ang(t)
    alvos = {}
    # ---- mão esquerda: fechada na ponta de eixo (parada)
    alvos["Left"] = punho("Left", C + L * D_MAO, y_t, p_t, R_EIXO) + (C + L * D_MAO, R_EIXO)
    # ---- mão direita: fechada no puxador da manivela, que roda em volta do eixo; a mão acompanha só ±8° do giro
    pux = C - L * D_MAO + Quaternion(L, a) @ (U * R_MAN)
    qm = Quaternion(L, math.radians(8) * math.sin(a))
    alvos["Right"] = punho("Right", pux, qm @ y_t, qm @ p_t, R_PUX) + (pux, R_PUX)
    for l in ("Left", "Right"):
        alvo, Rm, eixo_p, raio = alvos[l]
        fora = L if l == "Left" else -L
        sh = P(l + "Arm"); polo = sh - U * 0.35 + fora * 0.35 - F * 0.10      # cotovelo para fora, longe da cintura
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        g["RAIO"] = raio
        envolver(l, eixo_p, 1.0)
        info[l] = round((P(l + "Hand") - alvo).length, 4)
    return info, a

car = bpy.data.objects["carretel_manivela"]
car.hide_set(False); car.rotation_mode = 'QUATERNION'
if car.animation_data: car.animation_data_clear()
B = Matrix((F, U, -L)).transposed()                                # Z da malha (manivela) -> -L
def mat_carretel(a):
    return Matrix.Translation(C) @ Quaternion(L, a).to_matrix().to_4x4() @ B.to_4x4() @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0, -0.049))
for n in ("carretel_ref",):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
lin = bpy.data.objects.get("linha_ref")
if lin:
    lin.hide_set(False)
    p0 = C + U * R_TAMBOR; p1 = p0 + (F * 0.55 + U * 0.83).normalized() * 6.0
    lin.data.splines[0].points[0].co = (*p0, 1); lin.data.splines[0].points[1].co = (*p1, 1)

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []; q_ant = None
for i in range(N):
    info, a = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    car.matrix_world = mat_carretel(a)
    if q_ant is not None and car.rotation_quaternion.dot(q_ant) < 0: car.rotation_quaternion = -car.rotation_quaternion
    q_ant = car.rotation_quaternion.copy()
    car.keyframe_insert("location", frame=i); car.keyframe_insert("rotation_quaternion", frame=i); car.keyframe_insert("scale", frame=i)
    LOG.append(f"{i:2d} erroIK D {info['Right']} E {info['Left']}  giro {math.degrees(a):.0f}")
from bpy_extras import anim_utils
car.animation_data.action.name = "carretel_recolher_pipa"; car.animation_data.action.use_fake_user = True
cb = anim_utils.action_get_channelbag_for_slot(car.animation_data.action, car.animation_data.action_slot)
for fc in cb.fcurves:
    for kp in fc.keyframe_points: kp.interpolation = 'LINEAR'
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
print("C", tuple(round(v, 3) for v in C), "D_MAO", round(D_MAO, 3))
print("\n".join(LOG))
