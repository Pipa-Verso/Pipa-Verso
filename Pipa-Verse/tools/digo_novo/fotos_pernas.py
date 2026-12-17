import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
for q in (1, 5, 9, 13, 17, 21, 25, 29):
    bpy.context.scene.frame_set(q)
    foto_lib.render(f"23_q{q:02d}_pernas", (0, 0, 0.3), 1.0, -10, 3, res=(600, 600))
