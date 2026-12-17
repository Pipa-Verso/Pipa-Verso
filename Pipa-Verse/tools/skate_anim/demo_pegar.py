import bpy
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; P = G.pose.bones; sc = bpy.context.scene
OSSOS = [pb.name for pb in P if not pb.name.endswith('Bind') or 'ForeArmTwist' in pb.name]   # inclui os ossos de torção do antebraço
seq = [('sk_pegar', i) for i in range(46)] + [('sk_carregar', 0)] * 30 + [('sk_largar', i) for i in range(35)] + [('sk_largar', 34)] * 20
dados = []
for a, q in seq:
    G.animation_data.action = bpy.data.actions[a]; SK.animation_data.action = bpy.data.actions[a + '_skate']; sc.frame_set(q); bpy.context.view_layer.update()
    dados.append(({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OSSOS}, SK.matrix_world.copy()))
for n in ('sk_pegar_demo', 'sk_pegar_demo_skate'):
    if bpy.data.actions.get(n): bpy.data.actions.remove(bpy.data.actions[n])
a = bpy.data.actions.new('sk_pegar_demo'); a.use_fake_user = True; G.animation_data.action = a
b = bpy.data.actions.new('sk_pegar_demo_skate'); b.use_fake_user = True; SK.animation_data.action = b
for f, (poses, skm) in enumerate(dados):
    for n in OSSOS:
        P[n].location, P[n].rotation_quaternion = poses[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
    SK.matrix_world = skm; SK.keyframe_insert('location', frame=f); SK.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(dados) - 1; sc.frame_set(0)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath); print("demo pegar", len(dados), "quadros")
