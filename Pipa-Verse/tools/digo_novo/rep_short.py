import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
N = bpy.data.objects["Digo_novo_genies"]; C = bpy.data.objects["Digo_novo_corpo"]; N.animation_data_create(); N.animation_data.action = None
for pb in N.pose.bones: pb.matrix_basis.identity()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (N.name, C.name))
bpy.context.view_layer.update()
foto_lib.render("12_repouso_short", (0, 0, 0.5), 0.7, 0, -10, res=(600, 600))
foto_lib.render("12_repouso_short_baixo", (0.12, 0, 0.45), 0.4, 20, -30, res=(600, 600))
