import bpy, os
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]; O = G.matrix_world.translation.copy(); O.z = 0
w = bpy.context.window_manager.windows[0]; ar = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in ar.regions if x.type == 'WINDOW'][0]
with bpy.context.temp_override(window=w, area=ar):
    if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
for t in G.animation_data.nla_tracks: t.mute = True
G.animation_data.action = bpy.data.actions["dirigir_onibus"]; sc.frame_set(10)
pb = G.pose.bones["LeftHand"]; print("modo", pb.rotation_mode, "quat", tuple(round(x, 3) for x in pb.rotation_quaternion))
hm = (G.matrix_world @ pb.matrix).to_3x3()
print("eixos da mão esquerda no mundo: X", tuple(round(x, 2) for x in hm.col[0]), "Y", tuple(round(x, 2) for x in hm.col[1]), "Z", tuple(round(x, 2) for x in hm.col[2]))
rv = ar.spaces.active.region_3d; ar.spaces.active.lens = 50
esc = [o for o in bpy.data.collections["Mot_Onibus"].all_objects if o.type == 'MESH' and o.name != "Volante_Mercedes_0" and not o.hide_get()]
for o in esc: o.hide_set(True)
rv.view_location = O + Vector((0.8, -4.66, 1.88)); rv.view_distance = 0.55; rv.view_rotation = Vector((0.15, -1, 0.35)).normalized().to_track_quat('Z', 'Y')
with bpy.context.temp_override(window=w, area=ar, region=r): bpy.ops.render.opengl(view_context=True)
bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\motorista\fotos\cmp_clip.png")
for o in esc: o.hide_set(False)
