# 15/10/2026 — Ollie para o jogo = o trecho do xl_demo APROVADO (pop + voo contínuos, shape seguindo os pés), num clipe só
# (xl_ollie / xl_ollie_skate). Evita a emenda pop→voo, que no jogo deixava o pé 4 cm dentro do shape.
import bpy
from mathutils import Matrix
exec(open("D:/Pipa Verse/Pipa-Verse/tools/skate_anim/demo_xl.py", encoding="utf-8").read())
i0 = next(i for i, x in enumerate(seg) if x[0] == 'xl_ollie_pop'); i1 = max(i for i, x in enumerate(seg) if x[0] == 'xl_ollie_ar')
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; P = G.pose.bones; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions['xl_demo']; SK.animation_data.action = bpy.data.actions['xl_demo_skate']
dados = []
for f in range(i0, i1 + 7):                                       # + 6 quadros de pouso (emenda no andar q6)
    sc.frame_set(f); bpy.context.view_layer.update()
    dados.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, SK.matrix_world.copy()))
for nome in ('xl_ollie', 'xl_ollie_skate', 'xl_ollie_APROVADA', 'xl_ollie_APROVADA_skate'):
    if bpy.data.actions.get(nome): bpy.data.actions.remove(bpy.data.actions[nome])
a = bpy.data.actions.new('xl_ollie_APROVADA'); a.use_fake_user = True; G.animation_data.action = a
b = bpy.data.actions.new('xl_ollie_APROVADA_skate'); b.use_fake_user = True; SK.animation_data.action = b
for k, (poses, skm) in enumerate(dados):
    for n in OSSOS:
        P[n].location, P[n].rotation_quaternion = poses[n]; P[n].keyframe_insert('location', frame=k); P[n].keyframe_insert('rotation_quaternion', frame=k)
    SK.matrix_world = skm; SK.keyframe_insert('location', frame=k); SK.keyframe_insert('rotation_quaternion', frame=k)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
print("xl_ollie_APROVADA", len(dados), "quadros (demo", i0, "a", i1, ") | pop até o q", sum(1 for x in seg[i0:i1 + 1] if x[2] is None) - 1)
