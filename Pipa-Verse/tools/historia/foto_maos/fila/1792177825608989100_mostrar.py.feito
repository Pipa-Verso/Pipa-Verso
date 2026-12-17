import bpy
from mathutils import Vector, Matrix
sc = bpy.context.scene
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            r3 = a.spaces[0].region_3d; r3.view_perspective = 'PERSP'; a.spaces[0].shading.type = 'MATERIAL'
            G = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
            alvo = G.matrix_world @ G.pose.bones["RightHand"].head
            r3.view_location = alvo + Vector((0.05, -0.1, -0.08)); r3.view_distance = 0.95
            r3.view_rotation = (Vector((0.55, -0.75, 0.25)) * -1).to_track_quat('Z', 'Y')
sc.frame_set(0); sc.render.fps = 30
if not bpy.context.screen.is_animation_playing:
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D':
                with bpy.context.temp_override(window=w, area=a): bpy.ops.screen.animation_play()
                break
bpy.ops.wm.save_mainfile()
print("tocando e salvo")
