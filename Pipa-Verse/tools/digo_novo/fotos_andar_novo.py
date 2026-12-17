import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
PREF = globals().get("PREF", "26")
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
for q in (1, 5, 9, 13, 17, 21, 25, 29):
    bpy.context.scene.frame_set(q)
    for v, yaw in (("frente", -25), ("lado", 90), ("costas", 160)):
        foto_lib.render(f"{PREF}_q{q:02d}_{v}", (0, 0, 0.8), 1.7, yaw, 5, res=(600, 900))
