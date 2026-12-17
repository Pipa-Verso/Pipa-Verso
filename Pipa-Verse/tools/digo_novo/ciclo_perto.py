import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
from mathutils import Matrix; N.matrix_world = Matrix.Identity(4)
a = bpy.data.actions["andar"]; N.animation_data.action = a
if N.animation_data.action_slot is None and len(a.slots): N.animation_data.action_slot = a.slots[0]
for q in range(1, 33, 4):
    bpy.context.scene.frame_set(q); h = N.matrix_world @ N.pose.bones["Hips"].head
    foto_lib.render(f"18_q{q:02d}_a", (h.x, h.y, 0.82), 1.6, -25, 8, res=(600, 900))
    foto_lib.render(f"18_q{q:02d}_b", (h.x, h.y, 0.82), 1.6, 145, 8, res=(600, 900))
