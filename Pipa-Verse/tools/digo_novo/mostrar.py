# Deixa o Digo novo andando no viewport (modo material) para o Eduardo ver ao vivo, e salva o .blend.
import bpy, math
from mathutils import Matrix, Vector, Euler
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; G = bpy.data.objects["Genies"]; N.animation_data_create()
G.animation_data.action = None if G.animation_data else None
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
N.matrix_world = Matrix.Identity(4)
a = bpy.data.actions["andar"]; N.animation_data.action = a
if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
sc = bpy.context.scene; sc.frame_start, sc.frame_end = int(a.frame_range[0]), int(a.frame_range[1]) - 1; sc.frame_set(sc.frame_start)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.shading.type = 'MATERIAL'; sp.shading.show_xray = False; sp.overlay.show_overlays = True; sp.overlay.show_bones = False
            r3 = sp.region_3d; r3.view_location = Vector((0, 0, 0.8)); r3.view_distance = 3.0; r3.view_perspective = 'PERSP'
            r3.view_rotation = Euler((math.radians(82), 0, math.radians(-25))).to_quaternion()
bpy.ops.wm.save_mainfile()
print("salvo", bpy.data.filepath)
