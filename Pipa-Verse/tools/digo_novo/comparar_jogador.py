import bpy, sys, importlib
from mathutils import Matrix
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
G = bpy.data.objects["Genies"]; gm = [o for o in bpy.data.objects if o.type == 'MESH' and o.find_armature() == G]
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]
mw0 = G.matrix_world.copy(); G.matrix_world = Matrix.Translation((1.2, 0, 0)); N.matrix_world = Matrix.Identity(4)
vis = {G.name, N.name, C.name} | {o.name for o in gm}
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in vis)
sc = bpy.context.scene
for nome, q in (("idle_peso", 1), ("andar", 9)):
    for ob in (G, N):
        ob.animation_data_create(); a = bpy.data.actions[nome]; ob.animation_data.action = a
        if ob.animation_data.action_slot is None and len(a.slots): ob.animation_data.action_slot = a.slots[0]
    sc.frame_set(q)
    foto_lib.render(f"04_cmp_{nome}", (0.6, 0, 0.85), 3.4, 0, 5)
    # medidas: mão em relação ao quadril, nos dois
    for ob in (G, N):
        h = ob.matrix_world @ ob.pose.bones["Hips"].head; l = ob.matrix_world @ ob.pose.bones["LeftHand"].head; r = ob.matrix_world @ ob.pose.bones["RightHand"].head
        print(nome, ob.name, "mão E-quadril", tuple(round(x, 2) for x in (l - h)), "mão D-quadril", tuple(round(x, 2) for x in (r - h)))
G.matrix_world = mw0
