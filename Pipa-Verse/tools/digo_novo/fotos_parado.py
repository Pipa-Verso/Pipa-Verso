import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions["digo_parado"]
for q in (1, 41, 81, 111, 141, 181, 211, 231):
    bpy.context.scene.frame_set(q)
    for v, yaw in (("frente", -25), ("lado", 90)):
        foto_lib.render(f"27_q{q:03d}_{v}", (0, 0, 0.8), 1.7, yaw, 5, res=(600, 900))
