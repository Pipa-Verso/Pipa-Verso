# 12/11/2026: FBX da ação APROVADA morador_correr_pipa (rig Genies, só a armadura — o mesmo jeito de animacao/natacao/fbx_natacao.py)
# e os dados da pipa na mão (ação da pipa ATRIBUÍDA ao objeto Pipa_mao_morador) num referencial da MÃO feito de pontos do esqueleto
# que existem em qualquer avatar Genies (RightHand, RightHandMiddle1, RightHandIndex1, RightHandPinky1). Nada é salvo no .blend.
import bpy, json
from mathutils import Vector
sc = bpy.context.scene; arm = bpy.data.objects["Genies"]; ob = bpy.data.objects["Pipa_mao_morador"]
a = arm.animation_data.action; ap = ob.animation_data.action
assert a.name == "morador_correr_pipa", a.name
D = "D:/Pipa Verse/Pipa-Verse/tools/perseguicao/unity_anim/"
N = int(round(a.frame_end - a.frame_start + 1)); fs = int(a.frame_start)
PB = arm.pose.bones
def W(n, f=None): return arm.matrix_world @ PB[n].head
def quadro_mao():
    o = W("RightHand"); e1 = (W("RightHandMiddle1") - o).normalized()
    e2 = W("RightHandIndex1") - W("RightHandPinky1"); e2 = (e2 - e1 * e2.dot(e1)).normalized(); e3 = e1.cross(e2)
    return o, e1, e2, e3, (W("RightHandMiddle1") - o).length
def em(o, e1, e2, e3, p): d = p - o; return [d.dot(e1), d.dot(e2), d.dot(e3)]
def dirr(e1, e2, e3, v): return [v.dot(e1), v.dot(e2), v.dot(e3)]
xs = [v.co for v in ob.data.vertices]; ymin = min(v.y for v in xs)
f0 = sc.frame_current
dados = {"acao": a.name, "acao_pipa": ap.name, "fps": sc.render.fps, "n": N, "quadros": []}
var = 0.0; ref = None
for f in range(fs, fs + N + 1):
    sc.frame_set(f)
    o, e1, e2, e3, lm = quadro_mao(); Mk = ob.matrix_world
    anc = Mk @ Vector((0, ymin, 0)); up = (Mk.to_3x3() @ Vector((0, 0, 1))).normalized(); tr = (Mk.to_3x3() @ Vector((0, 1, 0))).normalized()
    q = {"anc": em(o, e1, e2, e3, anc), "cima": dirr(e1, e2, e3, up), "costas": dirr(e1, e2, e3, tr), "mao_comp": lm}
    base = arm.matrix_world.translation
    for n in ("Hips", "RightHand", "LeftHand", "RightToeBase", "LeftToeBase", "RightFoot", "LeftFoot", "Head"):
        p = W(n) - base; q[n] = [p.x, p.y, p.z]
    dados["quadros"].append(q)
    if ref is None: ref = q
    var = max(var, max(abs(q["anc"][i] - ref["anc"][i]) for i in range(3)))
dados["pipa_constante_var_m"] = var
sc.frame_set(fs)
dados["quadril_repouso_z"] = (arm.matrix_world @ arm.data.bones["Hips"].head_local).z
H = dados["quadros"]; dados["avanco_quadril_ciclo_m"] = [H[N]["Hips"][i] - H[0]["Hips"][i] for i in range(3)]
json.dump(dados, open(D + "dados/morador_correr_pipa.json", "w", encoding="utf-8"), indent=0)
# FBX (armadura na origem só durante a exportação; volta ao lugar)
saida = D + "export/genies_morador_correr_pipa.fbx"
mw = arm.matrix_world.copy(); arm.matrix_world.identity()
sel = [o_ for o_ in sc.objects if o_.select_get()]; ativo = bpy.context.view_layer.objects.active; fr0 = (sc.frame_start, sc.frame_end)
for o_ in sc.objects: o_.select_set(False)
arm.select_set(True); bpy.context.view_layer.objects.active = arm
sc.frame_start = fs; sc.frame_end = fs + N    # o quadro N = o 0 (fecha o ciclo, como os outros ciclos do Genies)
bpy.ops.export_scene.fbx(filepath=saida, use_selection=True, object_types={'ARMATURE'}, add_leaf_bones=False,
    bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True,
    bake_anim_simplify_factor=0.0, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y', primary_bone_axis='Y', secondary_bone_axis='X')
arm.matrix_world = mw; sc.frame_start, sc.frame_end = fr0
for o_ in sc.objects: o_.select_set(o_ in sel)
bpy.context.view_layer.objects.active = ativo; sc.frame_set(f0)
print("FBX", saida, "quadros", fs, fs + N, "fps", sc.render.fps)
print("pipa: ação", ap.name, "variação no ref. da mão (m)", round(var, 6), "âncora", [round(x, 4) for x in H[0]["anc"]], "cima", [round(x, 3) for x in H[0]["cima"]], "costas", [round(x, 3) for x in H[0]["costas"]])
print("quadril repouso z", round(dados["quadril_repouso_z"], 4), "avanço do quadril no ciclo", [round(x, 4) for x in dados["avanco_quadril_ciclo_m"]])
for p in ("RightToeBase", "LeftToeBase"):
    print(p, "altura z por quadro (mm):", " ".join(f"{i}:{q[p][2]*1000:.0f}" for i, q in enumerate(H) if i % 4 == 0))
