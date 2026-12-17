import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
sc = bpy.context.scene
for f in (146, 150, 154, 158, 162):
    sc.frame_set(f); bpy.context.view_layer.update()
    for v, yaw, pit in (("lado", 90, 5), ("cima", 0, 70), ("frente", 0, 5)):
        foto_lib.render(f"142_f{f:03d}_{v}", (0.2, -0.15, 0.45), 1.5, yaw, pit, res=(500, 500))
