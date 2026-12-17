# Segurar o CARRETEL na loja (20/10/2026). Na Reelo Pipas, ao ver um carretel/linha, o avatar o segura como quem mostra/avalia:
# carretel de manivela (carretel_manivela APROVADO = o carretel do jogo com a manivela e a ponta de eixo) na frente do PEITO,
# eixo atravessado; mão esquerda fechada firme na ponta de eixo, mão direita fechada no puxador da manivela (parada em cima);
# cabeça olhando para o carretel. Laço de 2 s (60 q): só respiração (quadril 3 mm, tronco 0,6°) — o carretel vai junto.
# Mesmo método das aprovadas (recolher_pipa_APROVADA / empinar_parado_APROVADA): IK + quadro da mão + envolver (dedos fecham NO
# eixo), mão esquerda 6 mm para fora e polegar 40° (o polegar não entra na aba). NOVO (lei dos membros, 15/10): a pele do
# braço segue só os *TwistBind* — o giro do antebraço é repartido em ForeArmTwist1/2/3 (1/4, 1/2, 3/4) e GRAVADO.
# Conferências dentro: Biomecanica (todas as juntas, todos os quadros), torção por junta da pele (≤36°), mão×carretel na
# MALHA (mm, com sinal: − = dentro), braço/mão×corpo (BVH).
import bpy, math, json
from mathutils import Vector, Matrix, Quaternion
from mathutils.bvhtree import BVHTree
RAIZ = r"D:\Pipa Verse\Pipa-Verse"
FONTE = RAIZ + r"\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]
exec(open(RAIZ + r"\tools\animacao\biomecanica.py", encoding="utf-8").read())
bio = Biomecanica(G)                                                   # repouso (a base deixou a pose zerada e sem ação)
sc = bpy.context.scene
NOME = "segurar_carretel"; CICLO = 60; N = CICLO

# ---- parâmetros da pose (podem vir de fora pela fila)
AFASTA = globals().get("AFASTA", 0.30)       # centro do tambor à frente do quadril (m)
ALTURA = globals().get("ALTURA", 0.13)       # abaixo da linha dos ombros (0,24 no recolher = barriga; 0,17 = peito)
CABECA = globals().get("CABECA", 14.0)
APERTO = globals().get("APERTO", {"Left": 0.0, "Right": 0.0})
POLEGAR = globals().get("POLEGAR", {"Left": 40.0, "Right": 60.0})
ANG_MAO = globals().get("ANG_MAO", 15.0)    # direção dos dedos no punho fechado (−30 = recolher_pipa_APROVADA)       # olhar para baixo, no carretel (graus, pescoço+cabeça)
K = 0.145 / 0.165
X_ABA = 0.055 * K; R_MAN = 0.034 * K; R_PUX = 0.0155 * K; R_EIXO = 0.012 * K
A0 = {l: P(l + "Foot") for l in ("Left", "Right")}
OMBRO_Z = (P("LeftArm").z + P("RightArm").z) * 0.5
HIP0 = P("Hips")
C0 = Vector((HIP0.x, HIP0.y, 0)) + F * AFASTA + U * (OMBRO_Z - ALTURA)
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
Mr = Wm("RightHand").to_3x3().normalized().inverted()
D_MAO = X_ABA + 0.007 + (Mr @ (P("RightHandIndex1") - P("RightHandMiddle1"))).length
D_EIXO = D_MAO + 0.0065                                               # +6 mm: polegar fora da aba; +0,5 mm: palma sem encostar dentro
# repouso do braço para medir giros
TWB = ("ForeArmTwist1Bind", "ForeArmTwist2Bind", "ForeArmTwist3Bind"); TWF = (0.25, 0.5, 0.75)
def R3(b): return (G.matrix_world @ G.pose.bones[b].matrix).to_3x3().normalized()
REST = {b.name: b.matrix_local.to_3x3().normalized() for b in G.data.bones}
def torcao(a, b):
    """giro (graus) de b em volta do próprio eixo em relação a a, descontado o repouso"""
    q = ((REST[a].inverted() @ REST[b]).inverted() @ R3(a).inverted() @ R3(b)).to_quaternion()
    t = math.degrees(2 * math.atan2(q.y, q.w)); return (t + 180) % 360 - 180
CADEIA = {l: [(l + "Shoulder", l + "ArmTwist1Bind"), (l + "ArmTwist1Bind", l + "ArmTwist2Bind"), (l + "ArmTwist2Bind", l + "ArmTwist3Bind"),
              (l + "ArmTwist3Bind", l + "ForeArmTwist1Bind"), (l + "ForeArmTwist1Bind", l + "ForeArmTwist2Bind"),
              (l + "ForeArmTwist2Bind", l + "ForeArmTwist3Bind"), (l + "ForeArmTwist3Bind", l + "HandBind")] for l in ("Left", "Right")}

def repartir_giro(l):
    """o giro da mão em volta do antebraço (pronação/supinação) passa para a pele: ForeArmTwist1/2/3 = 1/4, 1/2, 3/4"""
    for b in TWB: G.pose.bones[l + b].matrix_basis.identity()
    upd()
    fa = (P(l + "Hand") - P(l + "ForeArm")).normalized()
    pred = R3(l + "ForeArm") @ (REST[l + "ForeArm"].inverted() @ REST[l + "Hand"])
    q = (R3(l + "Hand") @ pred.inverted()).to_quaternion()
    if q.w < 0: q.negate()
    t = 2 * math.atan2(Vector((q.x, q.y, q.z)).dot(fa), q.w)
    for b, fr in zip(TWB, TWF): rotW(l + b, Quaternion(fa, t * fr))
    return math.degrees(t)

def punho_eixo(l, ponto_eixo, y_t, p_t, raio):
    Rm = quadro_mao(l, y_t, p_t)
    no = ponto_eixo - p_t * (raio + 0.021) + y_t * 0.016
    return no - Rm @ OFF[l], Rm

DEDOS = {}
GIRO = {}
def pose(fr):
    fase = 2 * math.pi * fr / CICLO
    resp = math.sin(fase)
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    Mh = Wm("Hips"); Mh.translation = HIP0 - U * 0.012 + U * 0.003 * resp; setW("Hips", Mh)      # joelhos destravados + respiração
    rotW("Spine1", Quaternion(EIXO, math.radians(-1.5 - 0.6 * resp)))
    rotW("Spine2", Quaternion(EIXO, math.radians(-1.5)))
    rotW("Neck", Quaternion(EIXO, math.radians(-CABECA * 0.6)))                                 # olha para o carretel
    rotW("Head", Quaternion(EIXO, math.radians(-CABECA * 0.4)))
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        polo = P(l + "UpLeg") + F * 0.6 + fora * 0.05
        ik2(l + "UpLeg", l + "Leg", l + "Foot", A0[l], polo)
        Mf = Wm(l + "Foot"); Rn = RF[l].to_4x4(); Rn.translation = Mf.translation; setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
    C = C0 + U * 0.004 * resp                                                                   # o carretel respira junto
    a_m = math.radians(ANG_MAO)                                                                 # dedos: + = para cima (no plano frente×cima)
    y_t = (F * math.cos(a_m) + U * math.sin(a_m)).normalized()
    p_t = (F * math.cos(a_m - math.pi / 2) + U * math.sin(a_m - math.pi / 2)).normalized()
    alvos = {"Left": punho_eixo("Left", C + L * D_EIXO, y_t, p_t, R_EIXO) + (C + L * D_EIXO, R_EIXO)}
    pux = C - L * D_MAO + U * R_MAN                                                             # manivela parada em cima
    alvos["Right"] = punho_eixo("Right", pux, y_t, p_t, R_PUX) + (pux, R_PUX)
    erro = {}
    for l in ("Left", "Right"):
        alvo, Rm, eixo_p, raio = alvos[l]
        fora = L if l == "Left" else -L
        sh = P(l + "Arm"); polo = sh - U * 0.35 + fora * 0.35 - F * 0.10                       # cotovelo para fora e para baixo
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation; setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        GIRO[l] = repartir_giro(l)
        if l not in DEDOS:                                                                      # pegada calculada uma vez (sem tremor)
            g["RAIO"] = raio + APERTO[l]                                                       # < 0: dedos fecham mais (medido na malha)
            envolver(l, eixo_p, 1.0)
            G.pose.bones[l + "HandThumb1"].rotation_euler = (math.radians(POLEGAR[l]), 0, 0)               # polegar por cima, fora da madeira
            if l == "Right":                                                                    # no puxador: busca medida na malha (pol.py)
                for k in (2, 3): G.pose.bones[f"RightHandThumb{k}"].rotation_euler = (math.radians(20), 0, 0)
            upd()
            DEDOS[l] = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
        else:
            for n, e in DEDOS[l].items():
                pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
            upd()
        erro[l] = round((P(l + "Hand") - alvo).length * 1000, 1)
    return C, erro

car = bpy.data.objects["carretel_manivela"]; car.hide_set(False); car.rotation_mode = 'QUATERNION'
if car.animation_data: car.animation_data_clear()
B = Matrix((F, U, -L)).transposed()                                    # Z da malha (lado da manivela) -> direita do avatar
def mat_carretel(C): return Matrix.Translation(C) @ B.to_4x4() @ Matrix.Scale(K, 4) @ Matrix.Translation((0, 0, -0.049))
if globals().get("SO_DEFINIR"): raise RuntimeError("SO_DEFINIR")

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
LOG = []; TOR = {}
for i in range(N + 1):
    C, erro = pose(i)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind") and not any(pb.name.endswith(t) for t in TWB): continue      # Twist do antebraço GRAVADOS
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    car.matrix_world = mat_carretel(C)
    car.keyframe_insert("location", frame=i); car.keyframe_insert("rotation_quaternion", frame=i); car.keyframe_insert("scale", frame=i)
    for l in ("Left", "Right"):
        for a, b in CADEIA[l]:
            v = abs(torcao(a, b)); k = b.replace(l, l[0] + "_")
            if k not in TOR or v > TOR[k]: TOR[k] = round(v, 1)
    if i % 15 == 0: LOG.append(f"q{i:02d} erroIK mm D {erro['Right']} E {erro['Left']}  giro antebraço D {GIRO['Right']:.0f}° E {GIRO['Left']:.0f}°")
car.animation_data.action.name = "carretel_segurar_carretel"; car.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
print("C", tuple(round(v, 3) for v in C0), "D_MAO", round(D_MAO, 4))
print("\n".join(LOG))
print("TORÇÃO da pele por junta (máx, graus):", TOR)
pior, fora = bio.conferir_acao(NOME)
print(Biomecanica.resumo(pior, fora))
print("PIOR por junta:", {k: v for k, v in sorted(pior.items())})
json.dump(dict(pior=pior, torcao=TOR), open(RAIZ + r"\tools\loja\poses\carretel\relatorio_bio.json", "w"), ensure_ascii=False, indent=1)
