# t02 rodada5-selim (13/11/2026) — pedalar SENTADO da BMX refeito com o TÊNIS do jogador (Tenis_T2_M) e o selim mais alto.
# Base: pedalar_sentado_bmx_APROVADA_fonte.py (mesma pose, mesmo ciclo, mesmos ângulos de tronco, mãos, dedos). Muda só:
#  - o selim/canote sobem SOBE_EXTRA pelo tubo (selim_tubo.py) e o quadril acompanha (mesmo deslocamento do selim);
#  - contato do pé: malha do TÊNIS + pé do corpo contra a malha REAL do pedal (medir_pe_pedal.py), alvo 0–1 mm, em vez da
#    sola descalça contra um topo estimado;
#  - contato da bunda: malha do corpo (quadril/coxas) contra a malha do selim, alvo 0–1 mm sem nada dentro (AJH por quadro, suave).
# Grava a ação nova pedalar_sentado_bmx_SELIM1311 (a _APROVADA fica intacta no arquivo).
# Pedalar SENTADO na BMX (devagar), a partir do pedalar_bmx_APROVADA (em pé = rápido). Eduardo: "ele precisa sentar no
# banco quando estiver andando devagar e ficar na posição do print quando estiver rápido". Mesmo ciclo (36 q por volta do
# pedivela, θ=0 pedal E embaixo): no jogo a velocidade mistura um com o outro sem perder o pé no pedal.
# Feito a partir do pedalar_APROVADA da bike antiga (mesma técnica), trocando as medidas da bike e a inclinação do tronco
# (o guidão da BMX fica 0,57 m à frente do pedivela). Eduardo: trocar a bike antiga pelas 4 BMX.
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
# Grava SÓ a ação "pedalar_bmx" (nova) e as das peças da BMX azul (só para ver). Não toca a bike antiga nem as ações aprovadas.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; envolver = g["envolver"]; folga_dedos = g["folga_dedos"]
sc = bpy.context.scene
NOME = "pedalar_sentado_bmx_SELIM1311"; CICLO = 36; N = CICLO + 1

# ---- medidas da bike (BikeTest.fbx, no referencial do avatar: x = esquerda, -y = frente, z = cima)
SOBE_SELIM = 0.0
SELIM = Vector((0, 0.06, 0.686))                # sentado na ponta do selim da BMX (topo medido a 0,686)
MANOPLA = {"Left": Vector((0.206, -0.571, 0.920)), "Right": Vector((-0.201, -0.571, 0.921))}
CENTRO = Vector((0, 0.001, 0.2955)); RAIO_PEDIVELA = 0.155; X_PEDAL = 0.115
QUADRIL_BMX = Vector(globals().get("QUADRIL_G", (0.0, 0.12, 0.847))) + Vector(globals().get("DESLOC_SELIM", (0, 0, 0)))   # sentado no selim levantado 8 cm (topo 0,766) + 8,5 cm
R_MANOPLA = 0.0216                              # manopla da BMX (Ø 4,2 cm)
INCL_TRONCO = globals().get("INCL_TRONCO_G", (28.8, 23.8, 19.4))   # pelve, Spine1, Spine2 (graus para a frente)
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
EIXO0 = {"Left": Vector((0.116, -0.007, 0.140)), "Right": Vector((-0.113, 0.009, 0.451))}   # BMX: centro do pedal (eixo dele)
PEDAL0 = dict(EIXO0)
def pedal(l, th):
    """Centro do bloco do pedal do lado l com o pedivela em th (rad): esquerdo embaixo em 0, o de cima vai para a frente."""
    return O + CENTRO + Matrix.Rotation(th, 3, 'X') @ (EIXO0[l] - CENTRO) + (PEDAL0[l] - EIXO0[l])

def _dist_eixo(p, c):
    v = p - c; return (v - L * v.dot(L)).length
def fechar_na_manopla(l, c, r):
    """Mão fechada na manopla grossa: cada falange dobra até a junta seguinte ficar na espessura do dedo em volta da
    manopla (r + 9 mm); o polegar fecha por baixo, do outro lado (ponta a r + 8 mm)."""
    W = G.matrix_world; alvo = r + 0.012
    for d in ("Index", "Middle", "Ring", "Pinky"):
        for k in (1, 2, 3):
            G.pose.bones[f"{l}Hand{d}{k}"].rotation_mode = 'XYZ'; G.pose.bones[f"{l}Hand{d}{k}"].rotation_euler = (0, 0, 0)
        upd()
        for k in (1, 2, 3):
            pb = G.pose.bones[f"{l}Hand{d}{k}"]
            ponta = (lambda: W @ G.pose.bones[f"{l}Hand{d}{k + 1}"].head) if k < 3 else (lambda: W @ G.pose.bones[f"{l}Hand{d}3"].tail)
            melhor = (9.0, 0)
            for a in range(0, 116, 2):
                pb.rotation_euler = (math.radians(a), 0, 0); upd()
                e = abs(_dist_eixo(ponta(), c) - alvo)
                if e < melhor[0] - 1e-4: melhor = (e, a)
            pb.rotation_euler = (math.radians(melhor[1]), 0, 0); upd()
    # pela malha: só abre a falange cuja própria pele entra na manopla (2° por vez), de dentro para fora (3 → 1)
    CORPO_ = bpy.data.objects["Default"]; GR_ = {gr.index: gr.name for gr in CORPO_.vertex_groups}
    def _ids(n): return [v.index for v in CORPO_.data.vertices if v.groups and GR_[max(v.groups, key=lambda x: x.weight).group].startswith(n)]
    FAL = {f"{l}Hand{d}{k}": _ids(f"{l}Hand{d}{k}") for d in ("Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)}
    for _ in range(25):
        dg = bpy.context.evaluated_depsgraph_get(); me_ = CORPO_.evaluated_get(dg).to_mesh(); Mc = CORPO_.matrix_world
        dentro = {n: min(_dist_eixo(Mc @ me_.vertices[i].co, c) for i in ids) - r for n, ids in FAL.items() if ids}
        CORPO_.evaluated_get(dg).to_mesh_clear()
        ruins = [n for n, dm in dentro.items() if dm < 0.0005]
        if not ruins: break
        for n in ruins:
            pb = G.pose.bones[n]; pb.rotation_euler = (max(0.0, pb.rotation_euler.x - math.radians(2)), 0, 0)
        upd()
    t = [G.pose.bones[f"{l}HandThumb{k}"] for k in (1, 2, 3)]
    for b in t: b.rotation_mode = 'XYZ'; b.rotation_euler = (0, 0, 0)
    upd()
    melhor = None
    for a1 in range(-30, 71, 4):
        for a2 in range(0, 71, 5):
            t[0].rotation_euler = (math.radians(a1), 0, 0); t[1].rotation_euler = (math.radians(a2), 0, 0); t[2].rotation_euler = (math.radians(a2 * 0.8), 0, 0); upd()
            pts = [W @ t[1].head, W @ t[2].head, W @ t[2].tail]
            if min(_dist_eixo(q, c) for q in pts) < r + 0.006: continue
            e = abs(_dist_eixo(pts[2], c) - (r + 0.008)) + 0.3 * abs(_dist_eixo(pts[1], c) - (r + 0.010))
            if melhor is None or e < melhor[0]: melhor = (e, a1, a2)
    if melhor:
        t[0].rotation_euler = (math.radians(melhor[1]), 0, 0); t[1].rotation_euler = (math.radians(melhor[2]), 0, 0); t[2].rotation_euler = (math.radians(melhor[2] * 0.8), 0, 0); upd()
    ids = [v.index for v in CORPO_.data.vertices if v.groups and GR_[max(v.groups, key=lambda x: x.weight).group].startswith(f"{l}HandThumb")]
    for _ in range(30):                                                 # polegar: abre até a pele não entrar
        dg = bpy.context.evaluated_depsgraph_get(); me_ = CORPO_.evaluated_get(dg).to_mesh(); Mc = CORPO_.matrix_world
        dmin = min(_dist_eixo(Mc @ me_.vertices[i].co, c) for i in ids) - r; CORPO_.evaluated_get(dg).to_mesh_clear()
        if dmin >= 0.0005: break
        for b in t[1:]: b.rotation_euler = (b.rotation_euler.x - math.radians(3), 0, 0)
        upd()

DEDOS = None; LOG = []
AJ = dict(globals().get("AJ_G", {})); AJH = dict(globals().get("AJH_G", {})); KO = dict(globals().get("KO_G", {})); LAD = dict(globals().get("LAD_G", {}))                                    # ajuste de altura do pé por quadro (contato da sola com o topo do pedal)
CORPO = bpy.data.objects["Default"]
_GR = {gr.index: gr.name for gr in CORPO.vertex_groups}
VPE = {l: [v.index for v in CORPO.data.vertices if v.groups and _GR[max(v.groups, key=lambda x: x.weight).group].startswith((l + "Foot", l + "Toe"))] for l in ("Left", "Right")}
def folga_sola(l, th):
    """Ponto mais baixo da sola sobre a área do pedal menos o topo do pedal (m): + flutua, − entra."""
    c = pedal(l, th); topo = c.z + 0.0115
    dg = bpy.context.evaluated_depsgraph_get(); m = CORPO.evaluated_get(dg).to_mesh(); M = CORPO.matrix_world
    zs = [(M @ m.vertices[i].co).z for i in VPE[l] if abs((M @ m.vertices[i].co).x - c.x) < 0.047 and abs((M @ m.vertices[i].co).y - c.y) < 0.039]
    CORPO.evaluated_get(dg).to_mesh_clear()
    return (min(zs) - topo) if zs else None
def pose(fr):
    global DEDOS
    th = 2 * math.pi * fr / CICLO
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    # quadril no selim, pelve para a frente
    Mh = Wm("Hips"); Mh.translation = O + QUADRIL_BMX + U * AJH.get(fr, 0.0) + L * LAD.get(fr, 0.0); setW("Hips", Mh)        # em pé nos pedais, acima e à frente do selim
    rotW("Hips", Quaternion(EIXO, math.radians(-INCL_TRONCO[0])))
    rotW("Spine1", Quaternion(EIXO, math.radians(-INCL_TRONCO[1])))
    rotW("Spine2", Quaternion(EIXO, math.radians(-INCL_TRONCO[2])))
    rotW("Spine2", Quaternion(U, math.radians(2 * math.sin(th))))           # ombros acompanham a pedalada
    rotW("Neck", Quaternion(EIXO, math.radians(14 + 0.5 * (sum(INCL_TRONCO) - 30))))
    rotW("Head", Quaternion(EIXO, math.radians(12 + 0.5 * (sum(INCL_TRONCO) - 30))))   # olha adiante                         # olha adiante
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
            e = ik2(l + "UpLeg", l + "Leg", l + "Foot", tornozelo, P(l + "UpLeg") + F * 0.6 + fora * (0.45 + KO.get((fr, l), 0.0)) + U * 0.25)   # joelhos um pouco abertos (coxa longe do bico do selim)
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
        no = c - p_t * (R_MANOPLA + 0.024)                               # nós dos dedos logo acima da manopla (mão fechada)
        alvo = no - Rm @ OFF[l]
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, P(l + "Arm") - U * 0.30 + fora * 0.30)
        Mh2 = Wm(l + "Hand"); Rn = Rm.to_4x4(); Rn.translation = Mh2.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh2.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    if DEDOS is None:
        for l in ("Left", "Right"): fechar_na_manopla(l, O + MANOPLA[l], R_MANOPLA)
        LOG.append("folga dedos E %.4f D %.4f" % (folga_dedos("Left", O + MANOPLA["Left"]), folga_dedos("Right", O + MANOPLA["Right"])))
        DEDOS = {n: tuple(G.pose.bones[n].rotation_euler) for n in (f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3))}
    else:
        for n, e in DEDOS.items():
            pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = e
        upd()
    return th, info, erros

# ---- peças da BMX azul para ver no Blender (pedivela, coroa, pedais nivelados, rodas 2 voltas por volta) — a bike antiga não é tocada
BR = bpy.data.objects["BMX_Azul"]
PECAS = {o.name: o for o in BR.children}
GIRA_PEDIVELA = [n for n in PECAS if n.startswith(("Crankset", "Dental"))]
PEDAIS = {"Left": "Pedal", "Right": "Pedal.001"}
RODAS_BMX = [n for n in PECAS if "Wheel" in n or n.startswith("Hear")]
for o in PECAS.values():
    if o.animation_data: o.animation_data_clear()
    o.rotation_mode = 'XYZ'
M0 = {n: BR.matrix_world @ Matrix([o["repouso"][i * 4:i * 4 + 4] for i in range(4)]) for n, o in PECAS.items()}   # repouso FIXO gravado na montagem
for n, o in PECAS.items(): o.matrix_world = M0[n]
upd()
C_W = O + CENTRO
def centro_roda(n):
    o = PECAS[n]; cs = [M0[n] @ Vector(c) for c in o.bound_box]; return sum(cs, Vector()) / 8
CR_W = {n: (centro_roda("Back Wheel") if (n.startswith("Back") or n.startswith("Hear")) else centro_roda("Front Wheel")) for n in RODAS_BMX}
def pecas_bmx(th, fr):
    rot = Matrix.Translation(C_W) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C_W)
    for n in GIRA_PEDIVELA: PECAS[n].matrix_world = rot @ M0[n]
    for l, n in PEDAIS.items():
        m = M0[n].copy(); m.translation = M0[n].translation + (pedal(l, th) - (O + PEDAL0[l])); PECAS[n].matrix_world = m
    for n in RODAS_BMX:
        c = CR_W[n]; PECAS[n].matrix_world = Matrix.Translation(c) @ Matrix.Rotation(2.0 * th, 4, 'X') @ Matrix.Translation(-c) @ M0[n]
    upd()
    for n in GIRA_PEDIVELA + list(PEDAIS.values()) + RODAS_BMX:
        PECAS[n].keyframe_insert("location", frame=fr); PECAS[n].keyframe_insert("rotation_euler", frame=fr)

# contato (13/11): pedais na posição do quadro; pé (tênis + corpo) × malha do pedal (0–1 mm); bunda × selim (0–1 mm)
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_pose/medir_pe_pedal.py", encoding="utf-8").read())
exec(open(r"D:/Pipa Verse/Pipa-Verse/tools/agentes_12-11/t02_manobras_bike1/rodada5_selim/bunda_selim.py", encoding="utf-8").read())
def pedais_no_quadro(th):
    for l, n in PEDAIS.items():
        m = M0[n].copy(); m.translation = M0[n].translation + (pedal(l, th) - (O + PEDAL0[l])); PECAS[n].matrix_world = m
    for n in GIRA_PEDIVELA:
        PECAS[n].matrix_world = Matrix.Translation(C_W) @ Matrix.Rotation(th, 4, 'X') @ Matrix.Translation(-C_W) @ M0[n]
    upd()
CONTATO = {}
for i in (range(N) if globals().get("SO_QUADROS") is None else SO_QUADROS):
    for _ in range(30):
        th, info, erros = pose(i); pedais_no_quadro(th)
        m = medir_quadro(); bs = bunda_selim(); mudou = False
        for l in ("Left", "Right"):
            pp = m["pe_" + l]
            if pp["sobe_mm"] > 0: AJ[(i, l)] = AJ.get((i, l), 0.0) + pp["sobe_mm"] / 1000.0 + 0.0004; mudou = True
            elif pp["PE_X_PEDAL_mm"] > 0.9: AJ[(i, l)] = AJ.get((i, l), 0.0) - (pp["PE_X_PEDAL_mm"] / 1000.0 - 0.0004); mudou = True
        if globals().get("BUNDA", True):
            b_ = bs["bunda"]
            if b_["dentro_mm"] > 0: AJH[i] = AJH.get(i, 0.0) + b_["sobe_mm"] / 1000.0 + 0.0003; mudou = True
            elif b_["folga_mm"] > 0.9: AJH[i] = AJH.get(i, 0.0) - (b_["folga_mm"] / 1000.0 - 0.0004); mudou = True
            for l in ("Left", "Right"):                     # coxa no bico do selim: o joelho abre um pouco para fora
                if bs["coxa_" + l]["dentro_mm"] > 0:
                    if KO.get((i, l), 0.0) < globals().get("KO_MAX", 0.6): KO[(i, l)] = KO.get((i, l), 0.0) + 0.04
                    else: LAD[i] = LAD.get(i, 0.0) + (0.0005 if l == "Left" else -0.0005)   # bacia vai para o MESMO lado da coxa: a coxa sai da lateral do bico do selim
                    mudou = True
        if not mudou: break
    th, info, erros = pose(i); pedais_no_quadro(th); m = medir_quadro(); bs = bunda_selim()
    CONTATO[i] = dict(pe=(m["pe_Left"]["PE_X_PEDAL_mm"], m["pe_Right"]["PE_X_PEDAL_mm"]), bunda=(bs["bunda"]["dentro_mm"], bs["bunda"]["folga_mm"]), coxa=(bs["coxa_Left"]["dentro_mm"], bs["coxa_Left"]["folga_mm"], bs["coxa_Right"]["dentro_mm"], bs["coxa_Right"]["folga_mm"]), KO=(round(KO.get((i, "Left"), 0), 2), round(KO.get((i, "Right"), 0), 2)),
                      mao=(m["mao_Left"]["folga_mm"], m["mao_Left"]["dentro_mm"], m["mao_Right"]["folga_mm"], m["mao_Right"]["dentro_mm"]),
                      tornozelo=(info["Left"][1], info["Right"][1]), joelho=(info["Left"][2], info["Right"][2]), erroIK=(info["Left"][0], info["Right"][0]),
                      erro_mao=(erros["Left"], erros["Right"]), AJH_mm=round(AJH.get(i, 0.0) * 1000, 1), LAD_mm=round(LAD.get(i, 0.0) * 1000, 1))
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

if globals().get("SO_QUADROS") is not None: raise SystemExit
old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for i in range(N):
    th, info, erros = pose(i % CICLO)                                     # quadro 36 = cópia do 0 (laço)
    th = 2 * math.pi * i / CICLO                                          # a bike continua girando
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=i)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=i)
    pecas_bmx(th, i)
    if i % 3 == 0:
        LOG.append(f"{i:2d} θ {math.degrees(th):5.0f}° | pé E erroIK {info['Left'][0]} tornozelo {info['Left'][1]:+d}° joelho {info['Left'][2]}° | "
                   f"pé D erroIK {info['Right'][0]} tornozelo {info['Right'][1]:+d}° joelho {info['Right'][2]}° | mãos {erros['Left']} {erros['Right']}")
sc.frame_start = 0; sc.frame_end = CICLO - 1; sc.frame_set(0); sc.render.fps = 30
print("tornozelo: − = ponta do pé para cima, + = para baixo; joelho = ângulo coxa-canela (180 = esticado)")
print("\n".join(LOG))
