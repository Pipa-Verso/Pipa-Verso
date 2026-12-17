# Pegar a pipa nas costas e abrir para planar (05/10/2026). Eduardo escolheu: a pipa guardada fica presa nas costas
# (atrás da mochila); no salto duplo ou na queda ele leva as mãos por cima dos ombros, puxa a pipa pela vareta, passa
# por cima da cabeça e fica na pose do planar.
# - Pipa nas costas: a mesma do planar_APROVADA (escala 1,3), em pé (bico para cima), seda para trás, vareta atravessada
#   20 cm atrás da linha dos ombros. É a pipa do planar girada 75° para trás em volta da vareta.
# - 0–7: as mãos sobem por cima dos ombros até a vareta (pegada de bandeja: palma para cima, dedos para trás);
#   6–10: os dedos fecham e a seda sobe sobre eles (chave de forma "mao" da pipa_pegar);
#   10–26: a vareta sobe por trás da cabeça até passar dela e vai para o lugar do planar; a partir de 15 a pipa gira
#   para a frente por cima da cabeça (só depois que a vareta já passou da cabeça); o corpo vai para a pose do planar;
#   26–30: igual ao quadro 15 do planar_APROVADA (emenda com o voo reto).
# A mão fica presa na vareta do mesmo jeito do planar (mesma pegada, girando com a pipa).
# Grava SÓ a ação "pegar_pipa" (nova) e as do objeto "pipa_pegar". Lê (sem mudar) planar_APROVADA e pipa_planar_APROVADA.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"D:\Pipa Verse\Pipa-Verse\tools\animacao\base_subir_escada_mao_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; setW = g["setW"]; rotW = g["rotW"]; ik2 = g["ik2"]; upd = g["upd"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
ss = g["ss"]; curva = g["curva"]
sc = bpy.context.scene
NOME = "pegar_pipa"; N = 31
ESC = 1.3; Y_CRUZ = 0.08 * ESC; GAP = 0.016 * ESC / 2; PEGA = 0.28
GIRO = 75.0                                   # pipa nas costas = planar girada 75° para trás em volta da vareta
ATRAS = 0.20                                  # vareta atrás da linha dos ombros, nas costas
DEDOS = [f"{l}Hand{d}{k}" for l in ("Left", "Right") for d in ("Thumb", "Index", "Middle", "Ring", "Pinky") for k in (1, 2, 3)]
BRACO = {l: (l + "Shoulder", l + "Arm", l + "ForeArm", l + "Hand") for l in ("Left", "Right")}

# ---- alvo: quadro 15 do planar_APROVADA (só leitura)
KP = bpy.data.objects["pipa_planar"]
G.animation_data.action = bpy.data.actions["planar_APROVADA"]
KP.animation_data.action = bpy.data.actions["pipa_planar_APROVADA"]
sc.frame_set(15); upd()
FIM = {pb.name: pb.matrix_basis.copy() for pb in G.pose.bones}
K1 = KP.matrix_world.copy()
MAO1 = {l: K1.inverted() @ Wm(l + "Hand") for l in ("Left", "Right")}     # mão presa na pipa (espaço da pipa)
POLO1 = {}
for l in ("Left", "Right"):
    POLO1[l] = P(l + "ForeArm") - (P(l + "Arm") + P(l + "Hand")) * 0.5      # para onde aponta o cotovelo no planar
R1 = K1.to_quaternion(); X1 = K1.col[0].xyz.normalized(); Y1 = K1.col[1].xyz.normalized()
B1 = K1 @ Vector((0, Y_CRUZ, -GAP))
# ---- começo: corpo em repouso (no jogo a pose do pulo entra por cima, mistura de 0,25 s)
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
OMB0 = (P("LeftArm") + P("RightArm")) * 0.5
rotW("LeftArm", Quaternion(F, math.radians(-48))); rotW("RightArm", Quaternion(F, math.radians(48)))   # braços para baixo (o repouso é em T)
for l in ("LeftArm", "RightArm"): rotW(l, Quaternion(EIXO, math.radians(-15)))   # e um pouco para a frente, longe do quadril
INI = {l: Wm(l + "Hand") for l in ("Left", "Right")}
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
EIXO_V = Y1.cross(U).normalized()                                           # gira o bico de Y1 para cima
ANG_V = math.degrees(Y1.angle(U))
QATRAS = Quaternion(EIXO_V, math.radians(ANG_V))
B0 = OMB0 - F * ATRAS + U * 0.05
BCIMA = OMB0 - F * 0.08 + U * 0.42                                          # vareta já acima da cabeça, ainda atrás

# ---- pipa_pegar: cópia da malha aprovada com a seda lisa (base) e a seda sobre a mão (chave "mao")
old = bpy.data.objects.get("pipa_pegar")
if old:
    m_old = old.data; bpy.data.objects.remove(old)
    if m_old.users == 0: bpy.data.meshes.remove(m_old)
me = KP.data.copy(); me.name = "pipa_pegar"; me.use_fake_user = False
pk = bpy.data.objects.new("pipa_pegar", me); sc.collection.objects.link(pk); pk.rotation_mode = 'QUATERNION'
# seda lisa = leque original (centro 0,02·ESC acima, bordas em 0): z pela coordenada baricêntrica do centro
cantos = [Vector(v) * ESC for v in ((0, 0.55), (-0.42, 0.08), (0, -0.45), (0.42, 0.08))]; cen = Vector((0, 0.08)) * ESC
def z_liso(x, y):
    p = Vector((x, y))
    for i in range(4):
        a, b = cantos[i], cantos[(i + 1) % 4]
        d = (b.y - cen.y) * (a.x - cen.x) + (cen.x - b.x) * (a.y - cen.y)
        wa = ((b.y - cen.y) * (p.x - cen.x) + (cen.x - b.x) * (p.y - cen.y)) / d
        wb = ((cen.y - a.y) * (p.x - cen.x) + (a.x - cen.x) * (p.y - cen.y)) / d
        wc = 1 - wa - wb
        if min(wa, wb, wc) > -1e-6: return 0.02 * ESC * wc
    return 0.0
seda = sorted({i for pl in me.polygons if pl.material_index == 0 for i in pl.vertices})
pk.shape_key_add(name="Basis", from_mix=False); kmao = pk.shape_key_add(name="mao", from_mix=False)
base = me.shape_keys.key_blocks["Basis"]
for i in seda:
    v = me.vertices[i].co; base.data[i].co.z = z_liso(v.x, v.y)
KP.hide_set(True)
for n in ("carretel_manivela", "linha_empinar"):
    o = bpy.data.objects.get(n)
    if o: o.hide_set(True)

def pipa_em(f):
    """Matriz da pipa no quadro f."""
    w_giro = ss((f - 15) / 11)
    rot = Quaternion().slerp(QATRAS, 1 - w_giro) @ R1
    if f <= 10: B = B0.copy()
    else:
        u = ss((f - 10) / 16)
        B = curva([B0, B0 + U * 0.18 + F * 0.03, BCIMA, (BCIMA + B1) * 0.5 + U * 0.03, B1], u)
    M = rot.to_matrix().to_4x4()
    M.translation = B - M.to_3x3() @ Vector((0, Y_CRUZ, -GAP))
    return M

LOG = []
def pose(f):
    for pb in G.pose.bones: pb.matrix_basis.identity()
    upd()
    if f >= 26:
        for n, Mb in FIM.items(): G.pose.bones[n].matrix_basis = Mb
        upd(); pk.matrix_world = K1; return {}
    # corpo (tudo menos braços) vai para o planar
    wb = ss((f - 8) / 18)
    for pb in G.pose.bones:
        if pb.name in FIM and not any(pb.name.startswith(l + p) for l in ("Left", "Right") for p in ("Arm", "ForeArm", "Hand")):
            a = Matrix.Identity(4); b = FIM[pb.name]
            loc = b.to_translation() * wb; rot = a.to_quaternion().slerp(b.to_quaternion(), wb)
            pb.matrix_basis = Matrix.Translation(loc) @ rot.to_matrix().to_4x4()
    upd()
    K = pipa_em(f); pk.matrix_world = K
    erros = {}
    for l in ("Left", "Right"):
        fora = L if l == "Left" else -L
        Mpega = K @ MAO1[l]                                                  # mão na vareta
        zk = K.col[2].xyz.normalized()                                      # normal da seda (as varetas ficam do lado -zk)
        if f < 6:                                                           # mão sobe por fora do ombro e chega pelo lado do corpo
            u = ss(f / 6)
            p0 = INI[l].translation; p3 = Mpega.translation
            p1 = P(l + "Arm") + U * 0.22 + fora * 0.12
            p2 = p3 - zk * 0.07
            alvo = curva([p0, p1, p2, p3], u)
        else:
            alvo = Mpega.translation
        rq = Mpega.to_quaternion()
        # cotovelo: para cima e para a frente pegando nas costas, depois como no planar
        wp = ss((f - 10) / 14)
        polo_ini = P(l + "Arm") + U * 0.30 + F * 0.25 + fora * 0.25
        polo_fim = P(l + "Arm") + POLO1[l].normalized() * 0.4
        ik2(l + "Arm", l + "ForeArm", l + "Hand", alvo, polo_ini.lerp(polo_fim, wp))
        if f < 6:                                                           # mão alinhada com o antebraço e só gira para a pegada no fim
            ante = (P(l + "Hand") - P(l + "ForeArm")).normalized()
            q_al = (rq.to_matrix() @ Vector((0, 1, 0))).rotation_difference(ante) @ rq
            rq = q_al.slerp(rq, ss((f - 2) / 4))
        Mh = Wm(l + "Hand"); Rn = rq.to_matrix().to_4x4(); Rn.translation = Mh.translation
        setW(l + "Hand", Rn @ Matrix.Diagonal(Mh.to_scale().to_4d()))
        erros[l] = round((P(l + "Hand") - alvo).length, 4)
    # dedos: em gancho na chegada (80%), fecham na vareta entre 6 e 10 levantando a seda junto
    wd = 0.80 * ss(f / 4) + 0.20 * ss((f - 6) / 4)
    for n in DEDOS:
        pb = G.pose.bones[n]; pb.rotation_mode = 'XYZ'
        e = FIM[n].to_euler('XYZ'); pb.rotation_euler = (e.x * wd, e.y * wd, e.z * wd)
    upd()
    return erros

old = bpy.data.actions.get(NOME)
if old: bpy.data.actions.remove(old)
acao = bpy.data.actions.new(NOME); acao.use_fake_user = True; G.animation_data.action = acao
if pk.animation_data: pk.animation_data_clear()
for f in range(N):
    erros = pose(f)
    for pb in G.pose.bones:
        if pb.name.endswith("Bind"): continue
        pb.keyframe_insert("location", frame=f)
        pb.keyframe_insert("rotation_quaternion" if pb.rotation_mode == 'QUATERNION' else "rotation_euler", frame=f)
    pk.keyframe_insert("location", frame=f); pk.keyframe_insert("rotation_quaternion", frame=f)
    kmao.value = 1.0 if f >= 10 else 0.0; kmao.keyframe_insert("value", frame=f)
    if f % 3 == 0: LOG.append(f"{f:2d} erroIK E {erros.get('Left', 0)} D {erros.get('Right', 0)}")
if pk.animation_data and pk.animation_data.action:
    pk.animation_data.action.name = "pipa_pegar"; pk.animation_data.action.use_fake_user = True
if me.shape_keys.animation_data and me.shape_keys.animation_data.action:
    me.shape_keys.animation_data.action.name = "seda_pegar"; me.shape_keys.animation_data.action.use_fake_user = True
sc.frame_start = 0; sc.frame_end = N - 1; sc.frame_set(0); sc.render.fps = 30
# ---- seda empurrada pela mão quadro a quadro (0 a 9): a mesma membrana do planar (pele + 8 mm, média dos vizinhos,
#      nunca abaixo da seda lisa), calculada com a mão de cada quadro; do 10 em diante vale a chave "mao" (a do planar)
import numpy as np
C = bpy.data.objects["Default"]; nomesg = {gr.index: gr.name for gr in C.vertex_groups}
ids_mao = [v.index for v in C.data.vertices if v.groups and "Hand" in nomesg[max(v.groups, key=lambda x: x.weight).group]]
co = np.array([tuple(base.data[i].co) for i in seda]); pos = {i: k for k, i in enumerate(seda)}
viz = [[] for _ in seda]
for e in me.edges:
    a_, b_ = e.vertices
    if a_ in pos and b_ in pos: viz[pos[a_]].append(pos[b_]); viz[pos[b_]].append(pos[a_])
for f in range(0, 10):
    sc.frame_set(f); dg = bpy.context.evaluated_depsgraph_get()
    mc = C.evaluated_get(dg).to_mesh(); inv = pk.matrix_world.inverted() @ C.matrix_world
    mao = np.array([tuple(inv @ mc.vertices[i].co) for i in ids_mao]); C.evaluated_get(dg).to_mesh_clear()
    mao = mao[(mao[:, 2] > -0.10) & (mao[:, 2] < 0.12)]
    kq = pk.shape_key_add(name=f"mao_{f:02d}", from_mix=False)
    for i in seda: kq.data[i].co = base.data[i].co
    if len(mao):
        d = np.sqrt((co[:, None, 0] - mao[None, :, 0]) ** 2 + (co[:, None, 1] - mao[None, :, 1]) ** 2)
        req = np.maximum(co[:, 2], np.max(mao[None, :, 2] + 0.008 - 1.5 * d, axis=1))
        perto = np.min(d, axis=1) < 0.12
        z = req.copy()
        for _ in range(400):
            media = np.array([z[v].mean() if v else z[k] for k, v in enumerate(viz)])
            z = np.where(perto, np.maximum(req, media), co[:, 2])
        for k, i in enumerate(seda): kq.data[i].co.z = float(max(co[k, 2], z[k]))
        LOG.append(f"seda quadro {f}: sobe até {1000 * float((z - co[:, 2]).max()):.1f} mm")
    for fr in range(N):
        kq.value = 1.0 if fr == f else 0.0; kq.keyframe_insert("value", frame=fr)
sk = me.shape_keys.animation_data.action if me.shape_keys.animation_data else None
if sk:
    sk.name = "seda_pegar"; sk.use_fake_user = True
    for fc in getattr(sk, "fcurves", []):
        for kp in fc.keyframe_points: kp.interpolation = 'CONSTANT'
    for lay in getattr(sk, "layers", []):
        for st in lay.strips:
            for cb in st.channelbags:
                for fc in cb.fcurves:
                    for kp in fc.keyframe_points: kp.interpolation = 'CONSTANT'
sc.frame_set(0)
print(f"giro para trás {ANG_V:.1f}°")
print("\n".join(LOG))
