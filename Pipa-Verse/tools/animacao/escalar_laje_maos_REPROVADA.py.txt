# Escalar laje (~2,8 m) — versão animada "à mão" com controles e curvas (05/10/2026, Eduardo escolheu "continuar à mão"
# depois de reprovar a versão calculada quadro a quadro por IK: "tremido, robótico, nada natural").
# Técnica de animador: controles (quadril, pés, mãos, polos de joelho/cotovelo) com chaves em curvas Bézier (arcos,
# antecipação, amortecimento, ação sobreposta), IK do próprio Blender nos braços e pernas; no fim tudo é gravado (bake)
# na ação "escalar_laje" e os controles são apagados.
# Sequência: agacha e joga os braços para trás -> salta -> pé direito pisa na parede e empurra -> braços sobem e as mãos
# agarram a quina -> amortece pendurado (pontas dos pés na parede) -> puxa (pés soltam da parede) -> mãos viram para o
# piso da laje e empurram (braços esticados, tronco por cima da borda) -> pé direito sobe e pisa na laje -> o peso passa
# para a perna direita, mãos soltam -> levanta, pé esquerdo vem para a laje -> em pé.
import bpy, math
from mathutils import Vector, Matrix, Quaternion
FONTE = r"C:\Users\USURIO~2\AppData\Local\Temp\claude\C--Users-Usu-rio-Documents-Pipa-Verse\7af13e26-9d13-4f12-807e-58006d789b6f\scratchpad\bl\subir_escada_mao_aprovada_fonte.py"
src = open(FONTE, encoding="utf-8").read(); src = src[:src.index("# ---- escada de referência")]
g = {}; exec(compile(src, FONTE, "exec"), g)
G = g["G"]; P = g["P"]; Wm = g["Wm"]; upd = g["upd"]; rotW = g["rotW"]
O, F, L, U, EIXO = g["O"], g["F"], g["L"], g["U"], g["EIXO"]
H_ANK = g["H_ANK"]; D_BOLA = g["D_BOLA"]; RF = g["RF"]; quadro_mao = g["quadro_mao"]; OFF = g["OFF"]; SIDE = g["SIDE"]
tornozelo_pitch = g["tornozelo_pitch"]
sc = bpy.context.scene
NOME = "escalar_laje"
H = 2.80; DW = 1.00; ZT = O.z + H
def V(f, lat, z): return O + F * f + L * lat + U * (z - O.z)
def fora_de(l): return L if l == "Left" else -L
def lado(l): return 1.0 if l == "Left" else -1.0

# ---------------------------------------------------------------- repouso
G.animation_data.action = None
for pb in G.pose.bones: pb.matrix_basis.identity()
upd()
MH0 = Wm("Hips").copy()                       # quadril no repouso (mundo)
HIP0 = MH0.translation.copy()
CORPO_DIR = HIP0 - O                          # deslocamento do quadril em relação a O (inclui a altura 0,745)
ANK0 = {l: P(l + "Foot") for l in ("Left", "Right")}
LAT_PE = {l: (ANK0[l] - O).dot(L) for l in ("Left", "Right")}

# ---------------------------------------------------------------- controles
col = bpy.data.collections.get("ctrl_escalar") or bpy.data.collections.new("ctrl_escalar")
if col.name not in sc.collection.children: sc.collection.children.link(col)
for o in list(col.objects): bpy.data.objects.remove(o)
def vazio(nome, forma='PLAIN_AXES', tam=0.08, pai=None):
    e = bpy.data.objects.new(nome, None); e.empty_display_type = forma; e.empty_display_size = tam
    col.objects.link(e); e.rotation_mode = 'QUATERNION'
    if pai: e.parent = pai
    return e
QUAD = vazio("c_quadril", 'CUBE', 0.12)
BASE = vazio("c_base", 'PLAIN_AXES', 0.05)
cl = BASE.constraints.new('COPY_LOCATION'); cl.target = QUAD
CT = {}
for l in ("Left", "Right"):
    CT["pe" + l] = vazio("c_pe_" + l, 'SPHERE', 0.05)
    CT["mao" + l] = vazio("c_mao_" + l, 'SPHERE', 0.04)
    CT["joelho" + l] = vazio("c_polo_joelho_" + l, 'CONE', 0.04, BASE)
    CT["cotovelo" + l] = vazio("c_polo_cotovelo_" + l, 'CONE', 0.04, BASE)

# ---------------------------------------------------------------- restrições no esqueleto
for pb in G.pose.bones:
    for c in list(pb.constraints): pb.constraints.remove(c)
c = G.pose.bones["Hips"].constraints.new('COPY_TRANSFORMS'); c.target = QUAD
IKS = {}
for l in ("Left", "Right"):
    # no Genies a ponta dos ossos da canela/antebraço NÃO fica no tornozelo/punho: a IK vai no pé/mão (cabeça do osso,
    # use_tail=False) e a corrente são os 2 ossos acima
    ik = G.pose.bones[l + "Foot"].constraints.new('IK'); ik.target = CT["pe" + l]; ik.pole_target = CT["joelho" + l]; ik.chain_count = 2; ik.use_tail = False
    cr = G.pose.bones[l + "Foot"].constraints.new('COPY_ROTATION'); cr.target = CT["pe" + l]
    ik2 = G.pose.bones[l + "Hand"].constraints.new('IK'); ik2.target = CT["mao" + l]; ik2.pole_target = CT["cotovelo" + l]; ik2.chain_count = 2; ik2.use_tail = False
    cr2 = G.pose.bones[l + "Hand"].constraints.new('COPY_ROTATION'); cr2.target = CT["mao" + l]
    IKS[l] = (ik, ik2)

# ---------------------------------------------------------------- chaves
def chave(obj, fr, pos=None, rot=None):
    if pos is not None: obj.location = pos; obj.keyframe_insert("location", frame=fr)
    if rot is not None:
        q = rot if isinstance(rot, Quaternion) else rot.to_quaternion()
        ant = obj.get("_q")
        if ant is not None and Quaternion(ant).dot(q) < 0: q.negate()
        obj.rotation_quaternion = q; obj["_q"] = list(q); obj.keyframe_insert("rotation_quaternion", frame=fr)
def rot_quadril(pitch, roll=0.0, yaw=0.0):
    q = Quaternion(U, math.radians(yaw)) @ Quaternion(F, math.radians(roll)) @ Quaternion(EIXO, math.radians(-pitch))
    return q @ MH0.to_quaternion()
# quadril: (quadro, f, z, inclinação para a frente, rolagem, giro)
QK = [(0, 0.00, 0.745, 2, 0, 0), (8, 0.05, 0.62, 20, 0, 0), (14, 0.18, 0.80, 12, 0, 0), (20, 0.42, 1.15, 2, -3, 4),
      (24, 0.56, 1.32, -4, -4, 6), (28, 0.65, 1.70, 0, -2, 3), (34, 0.76, 2.05, 4, 0, 0), (38, 0.74, 1.98, 2, 0, 0),
      (46, 0.75, 2.01, 3, 0, 0), (56, 0.78, 2.22, 10, 0, 0), (64, 0.79, 2.42, 22, 0, 0), (72, DW - 0.30, ZT + 0.05, 42, 0, 0),
      (78, DW - 0.28, ZT + 0.21, 50, 0, 0), (86, DW - 0.26, ZT + 0.24, 48, 4, -5), (96, DW + 0.05, ZT + 0.42, 35, 2, -3),
      (106, DW + 0.12, ZT + 0.66, 12, 0, 0), (114, DW + 0.14, ZT + 0.745, 2, 0, 0), (124, DW + 0.14, ZT + 0.745, 0, 0, 0)]
FIM = QK[-1][0]
for (fr, f, z, pit, rol, yaw) in QK:
    chave(QUAD, fr, pos=V(f, 0.0, z) + (HIP0 - V(0, 0, HIP0.z)) * 0 , rot=rot_quadril(pit, rol, yaw))
QUAD_POS = {fr: V(f, 0.0, z) for (fr, f, z, *_r) in QK}

# pés: ('chao'|'parede'|'laje'|'ar', ...)
def rot_pe(l, p): return Quaternion(EIXO, math.radians(-p)).to_matrix() @ RF[l]
def ank_chao(l, p, f=0.0, z=None):
    b = V(f, LAT_PE[l], O.z) + F * ((ANK0[l] - O).dot(F) + D_BOLA) + U * 0.014
    if z is not None: b = b + U * (z - O.z)
    return tornozelo_pitch(b, p)
def ank_parede(l, z, p): return tornozelo_pitch(V(DW - 0.035, LAT_PE[l], z), p)
def ank_laje(l, f, p=0.0): return ank_chao(l, p, f - (ANK0[l] - O).dot(F) - D_BOLA + D_BOLA, ZT)
PK = {
 "Left": [(0, 'chao', 0), (8, 'chao', 0), (11, 'chao', 30), (14, 'chao', 40), (18, 'ar', 0.40, 0.75, 20), (24, 'ar', 0.62, 1.00, 0),
          (30, 'ar', 0.80, 1.38, -30), (34, 'ar', 0.88, 1.46, -50), (37, 'parede', 1.42, -65), (50, 'parede', 1.42, -65),
          (56, 'ar', 0.84, 1.62, 10), (64, 'ar', 0.82, 1.80, 15), (72, 'ar', 0.78, 2.15, 15), (78, 'ar', 0.76, 2.32, 15),
          (86, 'ar', 0.76, 2.36, 10), (96, 'ar', DW - 0.16, ZT - 0.18, 5), (101, 'ar', DW - 0.06, ZT + 0.17, 5),
          (106, 'laje', DW + 0.12, 0), (124, 'laje', DW + 0.12, 0)],
 "Right": [(0, 'chao', 0), (8, 'chao', 0), (10, 'chao', 30), (13, 'ar', 0.10, 0.20, 30), (18, 'ar', 0.55, 0.62, -10),
           (22, 'ar', 0.86, 0.88, -55), (24, 'parede', 0.95, -70), (27, 'parede', 0.95, -70), (30, 'ar', 0.84, 1.30, -20),
           (34, 'ar', 0.86, 1.46, -50), (37, 'parede', 1.48, -65), (52, 'parede', 1.48, -65), (58, 'ar', 0.82, 1.66, 10),
           (66, 'ar', 0.80, 1.95, 15), (74, 'ar', 0.80, 2.32, 15), (80, 'ar', DW - 0.12, ZT + 0.10, 0), (84, 'ar', DW + 0.03, ZT + 0.13, 0),
           (87, 'laje', DW + 0.12, 0), (92, 'laje', DW + 0.12, 15), (100, 'laje', DW + 0.12, 10), (108, 'laje', DW + 0.12, 0),
           (124, 'laje', DW + 0.12, 0)],
}
for l, ks in PK.items():
    for k in ks:
        fr, tipo = k[0], k[1]
        if tipo == 'chao': p = k[2]; a = ank_chao(l, p)
        elif tipo == 'parede': p = k[3]; a = ank_parede(l, k[2], p)
        elif tipo == 'laje': p = k[3] if len(k) > 3 else 0; a = ank_chao(l, p, k[2] - (ANK0[l] - O).dot(F), ZT)
        else: p = k[4]; a = V(k[2], LAT_PE[l], k[3])
        chave(CT["pe" + l], fr, pos=a, rot=rot_pe(l, p))

# mãos (punho) e rotação
def R_pendurada(l): return quadro_mao(l, (-U + F * 0.05).normalized(), -fora_de(l))
def R_tras(l): return quadro_mao(l, (-U - F * 0.45).normalized(), -fora_de(l))
def R_frente(l, cima): return quadro_mao(l, (F * (1 - cima) + U * cima + fora_de(l) * 0.1).normalized(), -U * (1 - cima) + F * cima)
def R_gancho(l): return quadro_mao(l, (U * 0.85 + F * 0.50 + fora_de(l) * 0.10).normalized(), F)
def R_laje(l): return quadro_mao(l, (F + fora_de(l) * 0.25).normalized(), -U)
def punho(K, R, l): return K - R @ OFF[l]
def MK(l):
    s = lado(l); gK = V(DW - 0.014, s * 0.17, ZT + 0.006); lK = V(DW + 0.08, s * 0.16, ZT + 0.03)
    k = [(0, V(0.04, s * 0.19, 0.60), R_pendurada(l)), (8, V(-0.20, s * 0.20, 0.64), R_tras(l)),
         (14, V(0.35, s * 0.20, 1.10), R_frente(l, 0.3)), (20, V(0.52, s * 0.20, 1.70), R_frente(l, 0.8)),
         (26, V(0.68, s * 0.19, 2.18), R_frente(l, 1.0)), (30, V(0.84, s * 0.18, 2.58), R_gancho(l)),
         (34, punho(gK, R_gancho(l), l), R_gancho(l)), (64, punho(gK, R_gancho(l), l), R_gancho(l)),
         (69, punho(V(DW + 0.02, s * 0.165, ZT + 0.09), R_laje(l), l), R_laje(l)), (72, punho(lK, R_laje(l), l), R_laje(l))]
    solta, fim_solta = (92, 100) if l == "Right" else (94, 102)
    k += [(solta, punho(lK, R_laje(l), l), R_laje(l)), (fim_solta - 3, V(DW + 0.10, s * 0.24, ZT + 0.40), R_pendurada(l)),
          (fim_solta + 6, V(DW + 0.13, s * 0.20, ZT + 0.62), R_pendurada(l)), (FIM, V(DW + 0.16, s * 0.19, ZT + 0.60), R_pendurada(l))]
    return k
for l in ("Left", "Right"):
    for fr, pos, R in MK(l): chave(CT["mao" + l], fr, pos=pos, rot=R)

# polos (relativos ao quadril, eixos do mundo)
def polo(fr, obj, off): chave(obj, fr, pos=off)
for l in ("Left", "Right"):
    s = lado(l)
    for fr, off in [(0, F * 0.6 + L * s * 0.12 - U * 0.3), (20, F * 0.6 + L * s * 0.15 + U * 0.1), (34, F * 0.5 + L * s * 0.15 - U * 0.2),
                    (60, F * 0.5 + L * s * 0.12 - U * 0.2), (78, F * 0.4 + L * s * 0.15 + U * 0.3), (96, F * 0.6 + L * s * 0.12 + U * 0.1),
                    (114, F * 0.6 + L * s * 0.12 - U * 0.3), (FIM, F * 0.6 + L * s * 0.12 - U * 0.3)]:
        polo(fr, CT["joelho" + l], off)
    for fr, off in [(0, -F * 0.3 + L * s * 0.35 + U * 0.25), (26, -F * 0.25 + L * s * 0.45 + U * 0.35), (34, -F * 0.20 + L * s * 0.45 + U * 0.30),
                    (56, -F * 0.35 + L * s * 0.40 + U * 0.25), (64, -F * 0.40 + L * s * 0.35 + U * 0.30), (72, -F * 0.45 + L * s * 0.35 + U * 0.55),
                    (90, -F * 0.40 + L * s * 0.35 + U * 0.50), (104, -F * 0.30 + L * s * 0.35 + U * 0.25), (FIM, -F * 0.30 + L * s * 0.35 + U * 0.25)]:
        polo(fr, CT["cotovelo" + l], off)

# ---------------------------------------------------------------- ângulo do polo (depende do rolamento do osso): ajusta medindo
def ajusta_polo(ik, osso_meio, raiz, ponta, alvo_polo, fr=46):
    sc.frame_set(fr)
    melhor = None
    for ang in range(-180, 181, 10):
        ik.pole_angle = math.radians(ang); upd()
        a = G.matrix_world @ G.pose.bones[raiz].head; m = G.matrix_world @ G.pose.bones[osso_meio].head; b = G.matrix_world @ G.pose.bones[ponta].head
        meio = (a + b) * 0.5; ax = (b - a).normalized()
        v1 = (m - meio); v1 = v1 - ax * v1.dot(ax); v2 = (alvo_polo.matrix_world.translation - meio); v2 = v2 - ax * v2.dot(ax)
        if v1.length < 1e-4 or v2.length < 1e-4: continue
        d = v1.normalized().angle(v2.normalized())
        if melhor is None or d < melhor[0]: melhor = (d, ang)
    base = melhor[1]
    for ang in [base + x * 0.5 for x in range(-20, 21)]:
        ik.pole_angle = math.radians(ang); upd()
        a = G.matrix_world @ G.pose.bones[raiz].head; m = G.matrix_world @ G.pose.bones[osso_meio].head; b = G.matrix_world @ G.pose.bones[ponta].head
        meio = (a + b) * 0.5; ax = (b - a).normalized()
        v1 = (m - meio); v1 = v1 - ax * v1.dot(ax); v2 = (alvo_polo.matrix_world.translation - meio); v2 = v2 - ax * v2.dot(ax)
        d = v1.normalized().angle(v2.normalized())
        if d < melhor[0]: melhor = (d, ang)
    ik.pole_angle = math.radians(melhor[1]); return melhor
G.animation_data.action = None
acao_tmp = bpy.data.actions.new("_escalar_controles")
INFO_POLO = {}
for l in ("Left", "Right"):
    ikp, ikb = IKS[l]
    INFO_POLO[l] = (ajusta_polo(ikp, l + "Leg", l + "UpLeg", l + "Foot", CT["joelho" + l]),
                    ajusta_polo(ikb, l + "ForeArm", l + "Arm", l + "Hand", CT["cotovelo" + l]))

# ---------------------------------------------------------------- coluna, pescoço, cabeça e dedos (FK com chaves)
COL = [(0, 0, 0), (8, 6, 4), (14, 0, -6), (26, -6, -18), (34, -4, -16), (46, 2, -10), (56, 6, -6), (64, 10, 2),
       (72, 10, 10), (78, 6, 12), (86, 6, 10), (96, 6, 4), (106, 3, 0), (FIM, 0, 0)]
DEDOS = ("Index", "Middle", "Ring", "Pinky")
def curl_dedos(l, modo):
    if modo == 'aberto': return [0, 0, 0]
    if modo == 'gancho': return [35, 70, 45]
    if modo == 'laje': return [0, 5, 5]
    return [12, 20, 10]
DK = {"Left": [(0, 'solto'), (20, 'aberto'), (31, 'aberto'), (35, 'gancho'), (64, 'gancho'), (69, 'aberto'), (72, 'laje'),
               (94, 'laje'), (100, 'solto'), (FIM, 'solto')],
      "Right": [(0, 'solto'), (20, 'aberto'), (31, 'aberto'), (35, 'gancho'), (64, 'gancho'), (69, 'aberto'), (72, 'laje'),
                (92, 'laje'), (98, 'solto'), (FIM, 'solto')]}
for fr, sp, nk in COL:
    for b, a in (("Spine", sp * 0.4), ("Spine1", sp * 0.3), ("Spine2", sp * 0.3), ("Neck", nk * 0.6), ("Head", nk * 0.4)):
        pb = G.pose.bones[b]; pb.rotation_mode = 'QUATERNION'
        # rotação em volta do eixo lateral do mundo, convertida para o espaço do osso no repouso
        Mr = G.matrix_world @ pb.bone.matrix_local
        q_l = (Mr.to_quaternion().inverted() @ Quaternion(EIXO, math.radians(-a)) @ Mr.to_quaternion())
        pb.rotation_quaternion = q_l; pb.keyframe_insert("rotation_quaternion", frame=fr)
for l, ks in DK.items():
    for fr, modo in ks:
        c3 = curl_dedos(l, modo)
        for d in DEDOS:
            for k in (1, 2, 3):
                pb = G.pose.bones[f"{l}Hand{d}{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(c3[k - 1]), 0, 0)
                pb.keyframe_insert("rotation_euler", frame=fr)
        for k, a in ((1, 0), (2, 10 if modo == 'gancho' else 5), (3, 10 if modo == 'gancho' else 5)):
            pb = G.pose.bones[f"{l}HandThumb{k}"]; pb.rotation_mode = 'XYZ'; pb.rotation_euler = (math.radians(a), 0, 0)
            pb.keyframe_insert("rotation_euler", frame=fr)

# ---------------------------------------------------------------- referência e bake
for nome in ("laje_escalar_ref",):
    o = bpy.data.objects.get(nome)
    if o: bpy.data.objects.remove(o)
import bmesh
bm = bmesh.new(); r = bmesh.ops.create_cube(bm, size=1.0)
bmesh.ops.scale(bm, vec=Vector((3.0, 2.0, H)), verts=r["verts"]); bmesh.ops.translate(bm, vec=O + F * (DW + 1.0) + U * (H / 2), verts=r["verts"])
me = bpy.data.meshes.new("laje_escalar_ref"); bm.to_mesh(me); bm.free()
ob = bpy.data.objects.new("laje_escalar_ref", me); sc.collection.objects.link(ob)
mt = bpy.data.materials.get("ref_parede_laranja") or bpy.data.materials.new("ref_parede_laranja"); mt.diffuse_color = (0.55, 0.12, 0.05, 1); me.materials.append(mt)
sc.frame_start = 0; sc.frame_end = FIM
acao_fk = G.animation_data.action                     # chaves de coluna/dedos ficaram nesta ação
old = bpy.data.actions.get(NOME)
if old and old != acao_fk: bpy.data.actions.remove(old)
w = bpy.context.window_manager.windows[0]
area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
for o in bpy.context.view_layer.objects: o.select_set(False)
G.select_set(True); bpy.context.view_layer.objects.active = G
with bpy.context.temp_override(window=w, area=area, active_object=G, object=G, selected_objects=[G]):
    bpy.ops.object.mode_set(mode='POSE')
    pass
    bpy.ops.nla.bake(frame_start=0, frame_end=FIM, step=1, only_selected=False, visual_keying=True, clear_constraints=True,
                     use_current_action=True, bake_types={'POSE'})
    bpy.ops.object.mode_set(mode='OBJECT')
acao = G.animation_data.action; acao.name = NOME; acao.use_fake_user = True
for o in list(col.objects): bpy.data.objects.remove(o)
bpy.data.collections.remove(col)
if acao_tmp.users == 0: bpy.data.actions.remove(acao_tmp)
sc.frame_set(0)
print("bake ok: ação", acao.name, "quadros 0 -", FIM, "| polos (erro, ângulo):", {l: tuple((round(math.degrees(v[0]), 1), v[1]) for v in INFO_POLO[l]) for l in INFO_POLO})
