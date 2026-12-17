# Guardar a pipa ao pousar (05/10/2026). Eduardo: "ao chegar no chão a pipa é guardada" / "faça a animação de pegar e
# guardar a pipa". Pousa a partir do planar e põe a pipa de volta nas costas, como no pegar_pipa_APROVADA ao contrário.
# - 0–8: pouso. Sai do quadro 15 do planar_APROVADA (voo reto); as pernas descem, os pés tocam o chão no quadro 6
#   e os joelhos amortecem entre 6 e 16 (quadril desce até 9 cm e vai para trás; tornozelo ≤ 20° para cima). A pipa
#   vai para cima da cabeça (caminho do pegar, 26 → 22) e fica lá, acompanhando o amortecimento.
# - 16–26: já em pé, traz a pipa de volta por cima da cabeça e baixa nas costas (caminho do pegar, 22 → 10).
# - 26–36: igual ao pegar_pipa_APROVADA ao contrário, quadro a quadro (10 → 0): os dedos abrem, a seda volta a ficar
#   lisa e as mãos descem para o lado do corpo; a pipa some no 30 (ela não fica nas costas). 36–44: parado.
# Grava SÓ a ação "guardar_pipa" (nova) e a do objeto "pipa_guardar" (cópia da malha do pegar, com as mesmas chaves).
# Lê (sem mudar) planar_APROVADA, pipa_planar_APROVADA, pegar_pipa_APROVADA e pipa_pegar_APROVADA.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
ss = g["ss"]; curva = g["curva"]; RF = g["RF"]
sc = bpy.context.scene
NOME = "guardar_pipa"; N = 45
ESC = 1.3; Y_CRUZ = 0.08 * ESC; GAP = 0.016 * ESC / 2
ATRAS = 0.20
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
def eh_braco(n): return any(n.startswith(l + p) for l in ("Left", "Right") for p in ("Arm", "ForeArm", "Hand"))

# ---- planar quadro 15 (só leitura) — mesmas medidas do pegar
KP = bpy.data.objects["pipa_planar"]; PK = bpy.data.objects["pipa_pegar"]
G.animation_data.action = bpy.data.actions["planar_APROVADA"]
KP.hide_set(False); sc.frame_set(15); upd()
FIM = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
K1 = KP.matrix_world.copy(); KP.hide_set(True)
MAO1 = {l: K1.inverted() @ Wm(l + "Hand") for l in ("Left", "Right")}
POLO1 = {l: P(l + "ForeArm") - (P(l + "Arm") + P(l + "Hand")) * 0.5 for l in ("Left", "Right")}
PE1 = {l: Wm(l + "Foot") for l in ("Left", "Right")}
R1 = K1.to_quaternion(); Y1 = K1.col[1].xyz.normalized()
B1 = K1 @ Vector((0, Y_CRUZ, -GAP))
# ---- pegar aprovado, quadros 0–10 (só leitura): corpo, pipa e seda
G.animation_data.action = bpy.data.actions["pegar_pipa_APROVADA"]
PK.hide_set(False)
PEG = {}
for p in range(0, 11):
    sc.frame_set(p); upd()
    PEG[p] = ({pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}, PK.matrix_world.copy(),
              {kb.name: kb.value for kb in PK.data.shape_keys.key_blocks})
PK.hide_set(True)
# ---- repouso
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
OMB0 = (P("LeftArm") + P("RightArm")) * 0.5
A0 = {l: Wm(l + "Foot") for l in ("Left", "Right")}
QATRAS = Quaternion(Y1.cross(U).normalized(), Y1.angle(U))
B0 = OMB0 - F * ATRAS + U * 0.05
BCIMA = OMB0 - F * 0.08 + U * 0.42

def pipa_em(f):
    """Matriz da pipa no quadro f do pegar (mesma conta do pegar_pipa_APROVADA)."""
    w_giro = ss((f - 15) / 11)
    rot = Quaternion().slerp(QATRAS, 1 - w_giro) @ R1
    if f <= 10: B = B0.copy()
    else:
        u = ss((f - 10) / 16)
        B = curva([B0, B0 + U * 0.18 + F * 0.03, BCIMA, (BCIMA + B1) * 0.5 + U * 0.03, B1], u)
    M = rot.to_matrix().to_4x4()
    M.translation = B - M.to_3x3() @ Vector((0, Y_CRUZ, -GAP))
    return M

RECUO, INCL_AMORT = 1.7, 18.0                  # quadril para trás por metro descido; tronco para a frente no fundo
def amortece(gq): return 0.09 * math.sin(math.pi * (gq - 6) / 10) if 6 <= gq <= 16 else 0.0
def p_de(gq): return 26 - 4 * ss(gq / 8) if gq <= 8 else 22.0 if gq <= 16 else 22 - 12 * (gq - 16) / 10

# ---- pipa_guardar: cópia da malha do pegar (mesma seda e mesmas chaves)
old = bpy.data.objects.get("pipa_guardar")
if old:
    m_old = old.data; bpy.data.objects.remove(old)
    if m_old.users == 0: bpy.data.meshes.remove(m_old)
me = PK.data.copy(); me.name = "pipa_guardar"; me.use_fake_user = False
pg = bpy.data.objects.new("pipa_guardar", me); sc.collection.objects.link(pg); pg.rotation_mode = 'QUATERNION'
if me.shape_keys.animation_data: me.shape_keys.animation_data_clear()
KEYS = [kb for kb in me.shape_keys.key_blocks if kb.name != "Basis"]

LOG = []
def pose(gq):
    """Põe o corpo e a pipa no quadro gq; devolve os valores das chaves da seda."""
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    if gq >= 26:                                                           # pegar ao contrário, quadro a quadro
        corpo, K, chaves = PEG[max(0, 36 - gq)]
        for n, Mb in corpo.items(): G.pose.bones[n].matrix_basis = Mb
        upd(); pg.matrix_world = K; return chaves, {}
    p = p_de(gq)
    # corpo (tudo menos braços): do planar para em pé (0–6); de 22 a 26 entra a pose do pegar no quadro p
    wpouso = ss(gq / 6)
    wpeg = ss((gq - 22) / 4) * ss((p - 8) / 18)
    for pb in G.pose.bones:
        if eh_braco(pb.name) or pb.name not in FIM: continue
        b = FIM[pb.name]; w = (1 - wpouso) + wpeg
        pb.matrix_basis = Matrix.Translation(b.to_translation() * w) @ Quaternion().slerp(b.to_quaternion(), w).to_matrix().to_4x4()
    upd()
    # amortecimento: quadril desce e o tronco inclina um pouco para a frente; pés no chão
    a = amortece(gq)
    if a > 0:
        Mh = Wm("Hips"); Mh.translation -= U * a + F * (a * RECUO); setW("Hips", Mh)   # desce e vai para trás (canela em pé)
        rotW("Spine1", Quaternion(EIXO, math.radians(-INCL_AMORT * a / 0.09)))
        rotW("Neck", Quaternion(EIXO, math.radians(4 * a / 0.09)))
    pes = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        alvo = PE1[l].translation.lerp(A0[l].translation, wpouso)
        ik2(l + "UpLeg", l + "Leg", l + "Foot", alvo, P(l + "UpLeg") + F * 0.6 + fora * 0.05)
        q = PE1[l].to_quaternion().slerp(A0[l].to_quaternion(), wpouso)
        Mf = Wm(l + "Foot"); Rn = q.to_matrix().to_4x4(); Rn.translation = Mf.translation
        setW(l + "Foot", Rn @ Matrix.Diagonal(Mf.to_scale().to_4d()))
        pes[l] = round((P(l + "Foot") - O).dot(U), 3)
    # pipa: caminho do pegar ao contrário, acompanhando o amortecimento
    K = pipa_em(p); K.translation -= U * a
    pg.matrix_world = K
    erros = {}
    for l in ("Left", "Right"):
        Mpega = K @ MAO1[l]
        wp = ss((p - 10) / 14)
        fora = L if l == "Left" else -L
        polo_ini = P(l + "Arm") + U * 0.30 + F * 0.25 + fora * 0.25
        polo_fim = P(l + "Arm") + POLO1[l].normalized() * 0.4
        ik2(l + "Arm", l + "ForeArm", l + "Hand", Mpega.translation, polo_ini.lerp(polo_fim, wp))
        Mh = Wm(l + "Hand"); Rn = Mpega.to_quaternion().to_matrix().to_4x4(); Rn.translation = Mh.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - Mpega.translation).length, 4)
    for n in DEDOS:                                                        # mãos fechadas na vareta
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = FIM[n].to_euler('XYZ')
    upd()
    chaves = {kb.name: (1.0 if kb.name == "mao" else 0.0) for kb in KEYS}
    LOG.append(f"{gq:2d} p {p:5.2f} erroIK E {erros['Left']} D {erros['Right']} pés E {pes['Left']} D {pes['Right']} amortece {a:.3f}")
    return chaves, erros

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
for gq in range(N):
    chaves, _ = pose(gq)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=gq)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=gq)
    pg.keyframe_insert("location", frame=gq); pg.keyframe_insert("rotation_quaternion", frame=gq)
    for kb in KEYS:
        kb.value = chaves.get(kb.name, 0.0); kb.keyframe_insert("value", frame=gq)
# a pipa some quando ele a solta nas costas (Eduardo: "quando o jogador guardar a pipa ela deve sumir"): quadro 30 =
# pegar quadro 6, quando os dedos já abriram e a mão começa a sair
SOME = 30
for gq in range(N):
    pg.hide_viewport = pg.hide_render = gq >= SOME
    pg.keyframe_insert("hide_viewport", frame=gq); pg.keyframe_insert("hide_render", frame=gq)
pg.hide_viewport = pg.hide_render = False
# chaves da seda em degrau (uma por quadro), como no pegar
a_pg = pg.animation_data.action
a_key = me.shape_keys.animation_data.action if me.shape_keys.animation_data else None
for acx in {a_pg, a_key} - {None}:
  for lay in getattr(acx, "layers", []):
    for st in lay.strips:
        for cb in st.channelbags:
            for fc in cb.fcurves:
                if "key_blocks" in fc.data_path:
                    for kp in fc.keyframe_points: kp.interpolation = 'CONSTANT'
if a_key and a_key != a_pg: a_key.name = "seda_guardar"; a_key.use_fake_user = True
import re
for x in [x for x in bpy.data.actions if re.fullmatch(r"(pipa|seda)_guardar(\.\d+)?", x.name) and x not in (a_pg, a_key)]:
    bpy.data.actions.remove(x)                                            # sobras de rodadas anteriores (o nome não pode ganhar sufixo)
a_pg.name = "pipa_guardar"; a_pg.use_fake_user = True
PK.hide_set(True); KP.hide_set(True); pg.hide_set(False)
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = 30
print("ação do corpo:", G.animation_data.action.name, "| da pipa:", pg.animation_data.action.name,
      "| da seda:", me.shape_keys.animation_data.action.name if me.shape_keys.animation_data else None)
print("\n".join(LOG))
