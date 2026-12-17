import bpy, math
from mathutils import Matrix, Vector, Euler
DN = bpy.data.objects["Digo_novo_rig"]; MN = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (DN.name, MN.name))
DN.matrix_world = Matrix.Identity(4)
a = bpy.data.actions["andar_cmu"]; DN.animation_data_create(); DN.animation_data.action = a
if DN.animation_data.action_slot is None and len(a.slots): DN.animation_data.action_slot = a.slots[0]
sc = bpy.context.scene; sc.frame_start, sc.frame_end = int(a.frame_range[0]), int(a.frame_range[1]); sc.frame_set(sc.frame_start)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0, 0, 0.8)); r3.view_distance = 3.2; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(78), 0, math.radians(-35))).to_quaternion()
bpy.ops.wm.save_mainfile(); print("salvo", a.frame_range[:])
