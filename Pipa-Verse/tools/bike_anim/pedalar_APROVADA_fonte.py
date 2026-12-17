# Pedalar na bike do pacote Simple Bike Control (BikeTest.fbx), esqueleto Genies, à mão (05/10/2026).
# Eduardo: "adicione a animação ao avatar do jogador" — o pacote só tem o Idle em pé + IK; aqui a pose é feita no Blender
# e aprovada por ele antes de ir para o Unity.
# - Ciclo: uma volta do pedivela em 36 quadros (10° por quadro; quadro 36 = quadro 0). No jogo o quadro sai do ângulo do
#   pedivela. θ = 0: pedal esquerdo embaixo; o de cima vai para a frente (pedalando para a frente).
# - Quadril sentado no selim; pelve 12° e tronco mais 18° para a frente (alcançar as manoplas); cabeça olhando adiante.
# - Pés: a bola do pé no centro do pedal; ponta do pé desce no empurrão (até 20° embaixo) e fica quase reta em cima
#   (lei do tornozelo: ≤ 20° para cima, ≤ 35° para baixo). Joelhos para a frente, um pouco para fora.
# - Mãos fechadas nas manoplas, palma para baixo; ombros balançam ±2° com a pedalada.
# - O pedivela gira junto e os pedais ficam nivelados; as rodas dão 2 voltas por volta do pedivela (como no pacote).
# Contato da sola: a altura do pé é ajustada quadro a quadro pela malha (sola 1 mm acima do topo do pedal).
# Selim 6 cm mais alto que o do pacote (SOBE_SELIM; no Unity o Saddle do prefab sobe o mesmo).
# Grava SÓ a ação "pedalar" (nova) e as dos objetos Crankset/Pendal_Left/Pendal_R.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]; folga_dedos = g["folga_dedos"]
sc = bpy.context.scene
NOME = "pedalar"; CICLO = 36; N = CICLO + 1

# ---- medidas da bike (BikeTest.fbx, no referencial do avatar: x = esquerda, -y = frente, z = cima)
SOBE_SELIM = 0.06                              # selim levantado (a bike do pacote é pequena para o avatar)
SELIM = Vector((0, 0.192, 0.726 + SOBE_SELIM))
MANOPLA = {"Left": Vector((0.186, -0.201, 0.956)), "Right": Vector((-0.186, -0.201, 0.956))}
CENTRO = Vector((0, 0.025, 0.252)); RAIO_PEDIVELA = 0.131; X_PEDAL = 0.127
R_MANOPLA = 0.016
g["RAIO"] = R_MANOPLA

for n in ("pipa_planar", "pipa_pegar", "pipa_guardar", "carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)

# pé em repouso: tornozelo -> bola do pé
for pb in G.pose.bones: pb.matrix_basis.identity()
G.animation_data.action = None; upd()
PE0 = {l: P(l + "ToeBase") - P(l + "Foot") for l in ("Left", "Right")}
def neutro(l):
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return math.degrees(c.angle(f))
N0 = {l: neutro(l) for l in ("Left", "Right")}

# pedal: o eixo dele (origem do objeto, na ponta do pedivela) gira com o pedivela; o bloco fica nivelado, deslocado do eixo
# como no repouso — a mesma conta da animação da bike (e do Unity)
EIXO0 = {"Left": Vector((0.085, 0.024, 0.123)), "Right": Vector((-0.085, 0.026, 0.381))}
PEDAL0 = {"Left": Vector((0.127, 0.027, 0.122)), "Right": Vector((-0.127, 0.023, 0.383))}
def pedal(l, th):
    """Centro do bloco do pedal do lado l com o pedivela em th (rad): esquerdo embaixo em 0, o de cima vai para a frente."""
    return O + CENTRO + Matrix.Rotation(th, 3, 'X') @ (EIXO0[l] - CENTRO) + (PEDAL0[l] - EIXO0[l])

DEDOS = None; LOG = []
AJ = {}                                    # ajuste de altura do pé por quadro (contato da sola com o topo do pedal)
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
def folga_sola(l, th):
    """Ponto mais baixo da sola sobre a área do pedal menos o topo do pedal (m): + flutua, − entra."""
    c = pedal(l, th); topo = c.z + 0.0105
    dg = bpy.context.evaluated_depsgraph_get(); m = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    zs = [(M @ m.vertices[i].co).z for i in VPE[l] if abs((M @ m.vertices[i].co).x - c.x) < 0.042 and abs((M @ m.vertices[i].co).y - c.y) < 0.022]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None
def pose(fr):
    global DEDOS
    th = 2 * math.pi * fr / CICLO
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    # quadril no selim, pelve para a frente
    Mh = Wm("Hips"); Mh.translation = O + SELIM + U * 0.085 + F * 0.01; setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(-12)))
    rotW("Spine1", Quaternion(EIXO, math.radians(-10)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-8)))
    rotW("Spine2", Quaternion(U, math.radians(2 * math.sin(th))))           # ombros acompanham a pedalada
    rotW("Neck", Quaternion(EIXO, math.radians(14)))
    rotW("Head", Quaternion(EIXO, math.radians(12)))                         # olha adiante
    # pernas: bola do pé no pedal
    info = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        t = th if l == "Left" else th + math.pi
        phi = 12 + 8 * math.cos(t)                                           # ponta do pé para baixo (graus)
        bola = pedal(l, th) + U * 0.025 + U * AJ.get((fr, l), 0.0)
        # a ponta desce o que precisar para o tornozelo ficar no limite (no máximo 18° para cima)
        for _ in range(60):
            qf = Quaternion(EIXO, math.radians(-phi))
            tornozelo = bola - qf @ PE0[l]
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, P(l + "UpLeg") + F * 0.6 + fora * 0.10 + U * 0.25)
            canela = (P(l + "Foot") - P(l + "Leg")).normalized(); pe = (qf @ PE0[l]).normalized()
            if N0[l] - math.degrees(canela.angle(pe)) >= -18 or phi >= 60: break
            phi += 1.0
        Mf = Wm(l + "Foot"); Rn = (qf.to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
        info[l] = (round(e, 4), round(N0[l] - math.degrees(c.angle(f))), round(math.degrees((P(l + "UpLeg") - P(l + "Leg")).angle(P(l + "Foot") - P(l + "Leg")))))
    # mãos nas manoplas: palma para baixo, dedos fechando pela frente
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = O + MANOPLA[l]
        y_t = (F - U * 0.35).normalized(); p_t = -U
        Rm = quadro_mao(l, y_t, p_t)
        no = c - p_t * (R_MANOPLA + 0.021) + y_t * 0.016
        alvo = no - Rm @ OFF[l]
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.30 + fora * 0.30)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    if DEDOS is None:
        for l in ("Left", "Right"): envolver(l, O + MANOPLA[l], 1.0)
        LOG.append("folga dedos E %.4f D %.4f" % (folga_dedos("Left", O + MANOPLA["Left"]), folga_dedos("Right", O + MANOPLA["Right"])))
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    return th, info, erros

# ---- pedivela e pedais da bike (giram juntos; pedais nivelados)
SAD = bpy.data.objects["Saddle"]
if not SAD.get("subiu"):
    SAD.location.z += SOBE_SELIM; SAD["subiu"] = SOBE_SELIM; upd()
CR = bpy.data.objects["Crankset"]; PL = bpy.data.objects["Pendal_Left"]; PR = bpy.data.objects["Pendal_R"]
for o in (CR, PL, PR):
    if o.animation_data: o.animation_data_clear()
    o.rotation_mode = 'XYZ'
# repouso FIXO do modelo (θ = 0, pedal esquerdo embaixo) — nunca o estado em que o Blender parou
CR.location = (0.0, 0.025, 0.252); CR.rotation_euler = (math.pi / 2, 0.0, 0.0)
PL.location = (0.085, -0.129, 0.001); PL.rotation_euler = (0.0, 0.0, 0.0)
PR.location = (-0.085, 0.129, -0.001); PR.rotation_euler = (0.0, 0.0, 0.0)
import re
for x in [x for x in bpy.data.actions if re.fullmatch(r"pedivela_(Crankset|Pendal_Left|Pendal_R)(\.\d+)?", x.name)]:
    bpy.data.actions.remove(x)
upd()
M_CR0 = CR.matrix_world.copy(); M_PL0 = PL.matrix_world.copy(); M_PR0 = PR.matrix_world.copy()
C_W = O + CENTRO
def pedivela(th):
    rot = Matrix.Translation(C_W) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C_W)
    CR.matrix_world = rot @ M_CR0
    for o, m0 in ((PL, M_PL0), (PR, M_PR0)):
        p = (rot @ m0).translation
        m = m0.copy(); m.translation = p; o.matrix_world = m
    upd()

# contato da sola: para cada quadro, sobe/desce o pé até a sola encostar no topo do pedal (malha), 1 mm de folga
for i in range(N):
    for _ in range(12):
        th, info, erros = pose(i)
        mudou = False
        for l in ("Left", "Right"):
            fs = folga_sola(l, th)
            if fs is not None and abs(fs - 0.001) > 0.001:
                AJ[(i, l)] = AJ.get((i, l), 0.0) - 0.8 * (fs - 0.001); mudou = True
        if not mudou: break
    th, info, erros = pose(i)
    RESTO = {l: folga_sola(l, th) for l in ("Left", "Right")}
    if i % 4 == 0: LOG.append(f"sola q{i}: E {RESTO['Left']*1000 if RESTO['Left'] is not None else None:.1f} mm D {RESTO['Right']*1000 if RESTO['Right'] is not None else None:.1f} mm")
LOG.append("ajuste do pé (mm): " + " ".join(f"{k[0]}{k[1][0]}:{v*1000:+.0f}" for k, v in sorted(AJ.items()) if abs(v) > 0.002))
# rodas: giram junto com o pedivela, 2 voltas por volta do pedivela (forceRatio do pacote); laço de 36 quadros emenda
RODAS = {"Rear_Wheel": (0.0, 0.399, 0.221), "Front_Wheel": (0.0, -0.486, 0.221)}
RELACAO = 2.0
def rodas(th, fr):
    for n, loc in RODAS.items():
        o = bpy.data.objects[n]
        if fr == 0 and o.animation_data: o.animation_data_clear()
        o.rotation_mode = 'XYZ'; o.location = loc; o.rotation_euler = (math.pi / 2 + RELACAO * th, 0.0, 0.0)
        o.keyframe_insert("rotation_euler", frame=fr)
        if o.animation_data and o.animation_data.action: o.animation_data.action.name = "roda_" + n; o.animation_data.action.use_fake_user = True

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    th, info, erros = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    pedivela(th)
    for o in (CR, PL, PR):
        o.keyframe_insert("location", frame=i); o.keyframe_insert("rotation_euler", frame=i)
    rodas(th, i)
    if i % 3 == 0:
        LOG.append(f"{i:2d} θ {math.degrees(th):5.0f}° | pé E erroIK {info['Left'][0]} tornozelo {info['Left'][1]:+d}° joelho {info['Left'][2]}° | "
                   f"pé D erroIK {info['Right'][0]} tornozelo {info['Right'][1]:+d}° joelho {info['Right'][2]}° | mãos {erros['Left']} {erros['Right']}")
for o in (CR, PL, PR):
    if o.animation_data and o.animation_data.action:
        o.animation_data.action.name = "pedivela_" + o.name; o.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
print("tornozelo: − = ponta do pé para cima, + = para baixo; joelho = ângulo coxa-canela (180 = esticado)")
print("\n".join(LOG))
