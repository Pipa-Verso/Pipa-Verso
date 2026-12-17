# Prévia "rodada_futebol": as 5 animações em sequência (10 q parados entre elas), bola junto; deixa tocando em 3/4 e salva.
import bpy
from mathutils import Vector
ACOES = ["fut_base_atenta", "fut_chute_forte", "fut_passe_curto", "fut_conduzir_andando", "fut_dominio_rasteiro"]
PAUSA = 10
arm = bpy.data.objects['Genies']; B = bpy.data.objects['Bola']; sc = bpy.context.scene; P = arm.pose.bones
if B.animation_data is None: B.animation_data_create()
quadros = []  # (pose dict, bola loc, bola rot)
for a in ACOES:
    act = bpy.data.actions[a]; ab = bpy.data.actions.get('bola_' + a)
    arm.animation_data.action = act; B.animation_data.action = ab
    f0, f1 = int(act.frame_range[0]), int(act.frame_range[1])
    seq = list(range(f0, f1 + 1))
    if a in ("fut_base_atenta", "fut_conduzir_andando"): seq = seq + seq[1:]      # laços: duas voltas
    for f in seq:
        sc.frame_set(f); bpy.context.view_layer.update()
        quadros.append(({pb.name: (pb.location.copy(), pb.rotation_quaternion.copy()) for pb in P}, B.location.copy(), B.rotation_quaternion.copy()))
    for _ in range(PAUSA): quadros.append(quadros[-1])
old = bpy.data.actions.get('rodada_futebol')
if old: bpy.data.actions.remove(old)
old = bpy.data.actions.get('bola_rodada_futebol')
if old: bpy.data.actions.remove(old)
act = bpy.data.actions.new('rodada_futebol'); act.use_fake_user = True; arm.animation_data.action = act
ab = bpy.data.actions.new('bola_rodada_futebol'); ab.use_fake_user = True; B.animation_data.action = ab
for f, (q, bl, br) in enumerate(quadros):
    for pb in P:
        if pb.name.endswith('Bind'): continue
        pb.location, pb.rotation_quaternion = q[pb.name]
        pb.keyframe_insert('location', frame=f); pb.keyframe_insert('rotation_quaternion', frame=f)
    B.location = bl; B.rotation_quaternion = br; B.keyframe_insert('location', frame=f); B.keyframe_insert('rotation_quaternion', frame=f)
sc.frame_start, sc.frame_end = 0, len(quadros) - 1; sc.render.fps = 30; sc.frame_set(0); B.hide_set(False)
for w in bpy.context.window_manager.windows:
    for a_ in w.screen.areas:
        if a_.type == 'VIEW_3D':
            sp = a_.spaces.active; sp.overlay.show_overlays = True; sp.shading.type = 'SOLID'; rv = sp.region_3d
            rv.view_location = arm.matrix_world @ P['Hips'].head + Vector((0, 0, -0.25)); rv.view_distance = 3.2; rv.view_perspective = 'PERSP'
            rv.view_rotation = Vector((0.75, -0.6, 0.3)).normalized().to_track_quat('Z', 'Y')
            with bpy.context.temp_override(window=w, area=a_):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
            break
bpy.ops.wm.save_mainfile()
print(f"rodada_futebol: {len(quadros)} q ({len(quadros)/30:.1f} s), tocando em 3/4; arquivo salvo")
