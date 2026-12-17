import bpy
G = bpy.data.objects['Genies']; P = G.pose.bones; sc = bpy.context.scene
OS = [pb.name for pb in P if not pb.name.endswith('Bind') or 'ForeArmTwist' in pb.name]
seq = [('pegar_guidao_bmx', i) for i in range(16)] + [('empurrar_bmx', 0)] * 30 + [('pegar_guidao_bmx', 15 - i) for i in range(16)] + [('pegar_guidao_bmx', 0)] * 15
dados = []
for a, q in seq:
    G.animation_data.action = bpy.data.actions[a]; sc.frame_set(q); bpy.context.view_layer.update()
    dados.append({n: (P[n].location.copy(), P[n].rotation_quaternion.copy()) for n in OS})
if bpy.data.actions.get('empurrar_bmx_demo'): bpy.data.actions.remove(bpy.data.actions['empurrar_bmx_demo'])
d = bpy.data.actions.new('empurrar_bmx_demo'); d.use_fake_user = True; G.animation_data.action = d
for f, po in enumerate(dados):
    for n in OS:
        P[n].location, P[n].rotation_quaternion = po[n]; P[n].keyframe_insert('location', frame=f); P[n].keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(dados) - 1; sc.frame_set(0)
bpy.ops.wm.save_mainfile(filepath=bpy.data.filepath)
with bpy.context.temp_override(window=bpy.context.window_manager.windows[0]):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("demo", len(dados))
