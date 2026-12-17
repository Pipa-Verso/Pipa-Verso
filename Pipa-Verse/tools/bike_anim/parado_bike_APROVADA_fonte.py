# Parado na bike, em pé por cima do quadro com os dois pés no chão (05/10/2026). Eduardo: "Então melhore" (pendência:
# parado com os dois pés no pedal). A v1 (um pé no pedal) não fechou: com o selim alto o quadril fica perto demais do pedal,
# o joelho vai para a frente e o tornozelo só ficava na lei pisando na ponta do pé (41°) — descartada.
# - Bike inclinada 4° para a esquerda (a 6° a manopla direita vinha para a frente do peito); pedivela em θ = 90° (pedais na horizontal: direito na frente, esquerdo atrás, longe
#   das canelas).
# - Em pé à frente do selim, por cima do quadro (entre-pernas acima do tubo), joelhos levemente dobrados; pés planos no
#   chão um de cada lado (sola encostando, pela malha); mãos nas manoplas (que descem um pouco com a inclinação).
# - Referencial em pé (o avatar não inclina com a bike): no jogo a bike inclina 4° e o corpo fica no referencial reto.
# - Laço de 2 s com respiração leve.
# Grava SÓ a ação "parado_bike" (nova).
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]; folga_dedos = g["folga_dedos"]
sc = bpy.context.scene
NOME = "parado_bike"; CICLO = 60; N = CICLO + 1
INCLINA = math.radians(4.0)                     # bike para a esquerda (+x do avatar)
TH = math.radians(90.0)                          # pedais na horizontal: direito na frente, esquerdo atrás
QL = Quaternion((0, 1, 0), INCLINA)              # inclinação da bike em volta do eixo y (linha das rodas), pela origem no chão
CENTRO = Vector((0, 0.025, 0.252))
MANOPLA = {"Left": Vector((0.186, -0.201, 0.956)), "Right": Vector((-0.186, -0.201, 0.956))}
EIXO0 = {"Left": Vector((0.085, 0.024, 0.123)), "Right": Vector((-0.085, 0.026, 0.381))}
PEDAL0 = {"Left": Vector((0.127, 0.027, 0.122)), "Right": Vector((-0.127, 0.023, 0.383))}
R_MANOPLA = 0.016; g["RAIO"] = R_MANOPLA
QUADRIL = Vector((0.03, -0.05, 0.72))           # em pé à frente do selim, por cima do quadro
PE_CHAO = {"Left": Vector((0.21, -0.05, 0.0)), "Right": Vector((-0.21, -0.05, 0.0))}   # pés no chão, um de cada lado
def B(p): return O + QL @ p                      # ponto da bike (repouso) -> mundo, com a inclinação
def pedal(l): return B(CENTRO + Matrix.Rotation(TH, 3, 'X') @ (EIXO0[l] - CENTRO) + (PEDAL0[l] - EIXO0[l]))

for n in ("pipa_planar", "pipa_pegar", "pipa_guardar", "carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
for pb in G.pose.bones: pb.matrix_basis.identity()
G.animation_data.action = None; upd()
PE0 = {l: P(l + "ToeBase") - P(l + "Foot") for l in ("Left", "Right")}
H_TORN = P("LeftFoot").z - O.z                   # tornozelo acima do chão, pé plano
def neutro(l):
    c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
    return math.degrees(c.angle(f))
N0 = {l: neutro(l) for l in ("Left", "Right")}
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
def malha():
    dg = bpy.context.evaluated_depsgraph_get(); m = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    pts = {l: [M @ m.vertices[i].co for i in VPE[l]] for l in VPE}; CORPO.evaluated_get(dg).to_mesh_clear(); return pts
AJ = {"chao_Left": 0.0, "chao_Right": 0.0}; DEDOS = None; LOG = []

def pose(fr):
    global DEDOS
    t = fr / CICLO
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = O + QUADRIL; setW("Hips", Mh)
    rotW("Hips", Quaternion(EIXO, math.radians(1)))
    rotW("Spine1", Quaternion(EIXO, math.radians(1 - 1.5 * math.sin(2 * math.pi * t))))   # respira; tronco reto (em pé parado)
    rotW("Neck", Quaternion(EIXO, math.radians(4))); rotW("Head", Quaternion(EIXO, math.radians(3)))
    info = {}
    # pés planos no chão, um de cada lado, pontas um pouco para fora
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L; s_ = 1 if l == "Left" else -1
        alvo = O + PE_CHAO[l] + U * (H_TORN + AJ["chao_" + l])
        ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, P(l + "UpLeg") + F * 0.6 + fora * 0.12)
        Mf = Wm(l + "Foot"); Rn = (Quaternion(U, math.radians(8 * s_)).to_matrix() @ RF[l]).to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    phi = 0.0
    for l in ("Left", "Right"):
        c = (P(l + "Foot") - P(l + "Leg")).normalized(); f = (P(l + "ToeBase") - P(l + "Foot")).normalized()
        info[l] = (round(N0[l] - math.degrees(c.angle(f))), round(math.degrees((P(l + "UpLeg") - P(l + "Leg")).angle(P(l + "Foot") - P(l + "Leg")))))
    # mãos nas manoplas (com a inclinação da bike)
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        c = B(MANOPLA[l])
        y_t = QL @ (F - U * 0.35).normalized(); p_t = QL @ -U
        Rm = quadro_mao(l, y_t, p_t)
        no = c - p_t * (R_MANOPLA + 0.021) + y_t * 0.016
        alvo = no - Rm @ OFF[l]
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.35 + fora * 0.25 - F * 0.05)   # cotovelos para baixo, um pouco abertos
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    if DEDOS is None:
        g["L"] = QL @ L
        for l in ("Left", "Right"): envolver(l, B(MANOPLA[l]), 1.0)
        g["L"] = L
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    return info, erros, phi

# ---- contato: as duas solas no chão (malha), 1 mm de folga
for _ in range(12):
    info, erros, phi = pose(0)
    pts = malha(); mud = False; zz = {}
    for l in ("Left", "Right"):
        zz[l] = min(p.z for p in pts[l]) - O.z
        if abs(zz[l] - 0.001) > 0.001: AJ["chao_" + l] -= 0.8 * (zz[l] - 0.001); mud = True
    if not mud: break
LOG.append(f"contato: sola E {zz['Left']*1000:.1f} mm, sola D {zz['Right']*1000:.1f} mm (ajustes {AJ['chao_Left']*1000:+.0f} / {AJ['chao_Right']*1000:+.0f} mm)")

# ---- bike: inclinação e pedivela a 45° (para ver no Blender; no jogo o Bicicleta.cs faz isso)
raiz = bpy.data.objects["Bike_raiz"]; raiz.rotation_mode = 'XYZ'
CR = bpy.data.objects["Crankset"]; PL = bpy.data.objects["Pendal_Left"]; PR = bpy.data.objects["Pendal_R"]

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    info, erros, phi = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    if i % 15 == 0:
        LOG.append(f"{i:2d} tornozelo E {info['Left'][0]:+d}° D {info['Right'][0]:+d}° | joelho E {info['Left'][1]}° D {info['Right'][1]}° | mãos {erros['Left']} {erros['Right']} ")
print("\n".join(LOG))
