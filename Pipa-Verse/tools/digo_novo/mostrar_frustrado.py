import bpy, math
from mathutils import Vector, Euler
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions["digo_frustrado"]
sc = bpy.context.scene; sc.frame_start, sc.frame_end = 1, 95; sc.frame_set(1)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0, 0, 0.8)); r3.view_distance = 3.0; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(84), 0, math.radians(-20))).to_quaternion()
bpy.ops.wm.save_mainfile(); print("salvo")
