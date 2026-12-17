# Empinar parado (05/10/2026). Eduardo: "quando o avatar tiver empinando a pipa ele precisa segurar uma mão no carretel e
# outra na linha, porque quem dita a direção da pipa é a mão que ta na linha" (referência: menino com o braço direito
# esticado para a pipa segurando a linha, carretel na outra mão, junto do corpo).
# Mão esquerda: fechada no eixo do carretel_manivela, igual ao recolher_pipa_APROVADA (carretel no mesmo lugar, manivela
# parada em cima). Mão direita: punho frouxo na linha, braço quase esticado para a pipa (32° acima da horizontal, 15° para a
# direita, a mão ao lado do rosto); a linha
# sai do alto do tambor, entra por baixo do punho (lado do mindinho) e sai por cima, entre o polegar e o indicador.
# Movimento (laço de 2 s): dois toques na linha (puxa rápido para trás/baixo 6 cm e devolve devagar) e um balanço lateral
# leve; tronco reage pouco; cabeça olhando para a pipa. Corpo parado nos pés.
# Grava SÓ a ação "empinar_parado" (nova), a ação do carretel_manivela e a da linha_empinar.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]; ss = g["ss"]
sc = bpy.context.scene
NOME = "empinar_parado"; CICLO = 60; N = CICLO + 1                   # 2 s; quadro 60 = quadro 0 (laço)

# ---- carretel: mesmas medidas e lugar do recolher_pipa_APROVADA
K = 0.145 / 0.165
X_ABA = 0.055 * K; R_EIXO = 0.012 * K; R_TAMBOR = 0.041 * K
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
HIP0 = P("Hips")
C = Vector((HIP0.x, HIP0.y, 0)) + F * 0.27 + U * ((P("LeftArm").z + P("RightArm").z) * 0.5 - 0.24)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
Mr = Wm("RightHand").to_3x3().normalized().inverted()
D_MAO = X_ABA + 0.007 + (Mr @ (P("RightHandIndex1") - P("RightHandMiddle1"))).length
D_EIXO = D_MAO + 0.006                                               # mão esquerda 6 mm para fora: o polegar não entra na aba

# ---- linha para a pipa: 40° acima da horizontal, 8° para a direita
DIR_PIPA = (Quaternion(U, math.radians(-15)) @ (F * math.cos(math.radians(32)) + U * math.sin(math.radians(32)))).normalized()
ALCANCE = 0.39                                                       # ombro -> pulso (braço 0,41: cotovelo dobrado ~30°, braço esticado para a pipa)
PUXA = (-DIR_PIPA * 0.55 - U * 0.83).normalized()                    # toque na linha: para trás e para baixo

def toque(t, t0, sobe=0.06, desce=0.22):
    """0 -> 1 rápido (puxada) e volta a 0 devagar; t e t0 em fração do ciclo."""
    x = t - t0
    if x < 0 or x > sobe + desce: return 0.0
    return ss(x / sobe) if x < sobe else 1.0 - ss((x - sobe) / desce)

def punho_eixo(l, ponto_eixo, y_t, p_t, raio):
    Rm = quadro_mao(l, y_t, p_t)
    no = ponto_eixo - p_t * (raio + 0.021) + y_t * 0.016
    return no - Rm @ OFF[l], Rm

CURVA_D = {"Thumb": (20, 25, 20), "Index": (40, 65, 40), "Middle": (55, 80, 50), "Ring": (60, 85, 55), "Pinky": (62, 85, 55)}

DEDOS_E = None
def pose(fr):
    t = fr / CICLO
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    puxa = 0.06 * (toque(t, 0.12) + toque(t, 0.58))
    Mh = Wm("Hips"); Mh.translation = HIP0 - U * 0.012; setW("Hips", Mh)
    rotW("Spine1", Quaternion(EIXO, math.radians(-1.5 - 12 * puxa)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-1.5)))
    rotW("Spine2", Quaternion(U, math.radians(-4)))                  # ombro direito um pouco à frente (braço da linha)
    rotW("Neck", Quaternion(EIXO, math.radians(14)))                 # olha para a pipa
    rotW("Head", Quaternion(EIXO, math.radians(10)))
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05
        ik2(l + "UpLeg", l + "Leg", l + "Foot", A0[l], polo)
        Mf = Wm(l + "Foot"); Rn = RF[l].to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    # ---- mão esquerda no eixo do carretel (igual ao recolher)
    y_t = (F * math.cos(math.radians(30)) - U * math.sin(math.radians(30))).normalized()
    p_t = (-U * math.cos(math.radians(30)) - F * math.sin(math.radians(30))).normalized()
    alvo_e, Re = punho_eixo("Left", C + L * D_EIXO, y_t, p_t, R_EIXO)
    sh = P("LeftArm")
    ik2("LeftArm", "LeftForeArm", "LeftHand", alvo_e, sh - U * 0.35 + L * 0.35 - F * 0.10)
    Mh2 = Wm("LeftHand"); Rn = Re.to_4x4(); Rn.translation = Mh2.translation; setW("LeftHand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
    # dedos da mão esquerda: pegada calculada uma vez (a mão não se mexe) e repetida em todos os quadros — a busca em
    # passos de 3° alternava entre duas soluções de um quadro para outro (tremor)
    global DEDOS_E
    if DEDOS_E is None:
        g["RAIO"] = R_EIXO
        envolver("Left", C + L * D_EIXO, 1.0)
        G.pose.bones["LeftHandThumb1"].rotation_euler = (math.radians(40), 0, 0)   # 35° punha a ponta 1,4 mm dentro da aba
        upd()
        DEDOS_E = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"LeftHand{d}{k}" for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS_E.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    # ---- mão direita na linha: braço para a pipa, toques e balanço lateral
    sh = P("RightArm")
    lado = -L * 0.015 * math.sin(2 * math.pi * t)
    alvo_d = sh + DIR_PIPA * ALCANCE + PUXA * puxa + lado
    polo = sh - U * 0.30 - L * 0.25 - F * 0.05                        # cotovelo para baixo e para fora
    ik2("RightArm", "RightForeArm", "RightHand", alvo_d, polo)
    antebraco = (P("RightHand") - P("RightForeArm")).normalized()
    palma = (L * 0.85 - U * 0.5)                                       # palma para dentro e um pouco para baixo, polegar em cima
    palma = (palma - antebraco * palma.dot(antebraco)).normalized()
    Rd = quadro_mao("Right", antebraco, palma)
    Mh3 = Wm("RightHand"); Rn = Rd.to_4x4(); Rn.translation = Mh3.translation; setW("RightHand", Rn @ Matrix.Diagonal(Mh3.to_scale().to_4d()))
    for d, angs in CURVA_D.items():
        for k, a in zip((1, 2, 3), angs):
            pb = G.pose.bones[f"RightHand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
    upd()
    # pontos da linha: entra por baixo do punho (mindinho) e sai por cima (entre polegar e indicador)
    W = G.matrix_world
    baixo = W @ G.pose.bones["RightHandPinky1"].head
    cima = (W @ G.pose.bones["RightHandThumb3"].tail + W @ G.pose.bones["RightHandIndex1"].head) * 0.5
    return (round((P("RightHand") - alvo_d).length, 4), round((P("LeftHand") - alvo_e).length, 4)), baixo, cima

# ---- carretel parado no lugar do recolher (manivela em cima)
car = bpy.data.objects["carretel_manivela"]; car.hide_set(False); car.rotation_mode = 'QUATERNION'
if car.animation_data: car.animation_data.action = None
B = Matrix((F, U, -L)).transposed()
car.matrix_world = Matrix.Translation(C) @ B.to_4x4() @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0, -0.049))
for n in ("linha_ref", "carretel_ref"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)
# ---- linha animada: tambor -> baixo do punho -> cima do punho -> pipa
lin = bpy.data.objects.get("linha_empinar")
if lin is None:
    cu = bpy.data.curves.new("linha_empinar", 'CURVE'); cu.dimensions = '3D'; cu.bevel_depth = 0.0012
    sp = cu.splines.new('POLY'); sp.points.add(3)
    lin = bpy.data.objects.new("linha_empinar", cu); sc.collection.objects.link(lin)
if lin.data.animation_data: lin.data.animation_data_clear()

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []
for i in range(N):
    erros, baixo, cima = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    pts = [C + U * R_TAMBOR, baixo, cima, cima + DIR_PIPA * 8.0]
    for p, v in zip(lin.data.splines[0].points, pts):
        p.co = (*v, 1); p.keyframe_insert("co", frame=i)
    if i % 10 == 0: LOG.append(f"{i:2d} erroIK D {erros[0]} E {erros[1]}")
if lin.data.animation_data and lin.data.animation_data.action:
    lin.data.animation_data.action.name = "linha_empinar_parado"; lin.data.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
print("\n".join(LOG))
