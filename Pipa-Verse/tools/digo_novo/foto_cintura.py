import bpy, sys, importlib
sys.path.insert(0, r"D:/Pipa Verse/Pipa-Verse/tools/digo_novo"); import foto_lib; importlib.reload(foto_lib)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name))
R.animation_data.action = bpy.data.actions["digo_frustrado"]
for q in (10, 30, 50, 90):
    bpy.context.scene.frame_set(q)
    for v, yaw, pit, alvo, dist in (("frente", -15, 5, (0, 0, 0.85), 1.6), ("lado", 90, 5, (0, 0, 0.85), 1.6), ("costas", 165, 8, (0, 0, 0.85), 1.6),
                                     ("mao_e", 70, 10, (0.2, 0, 0.82), 0.55), ("mao_d", -70, 10, (-0.2, 0, 0.82), 0.55)):
        foto_lib.render(f"47_q{q:03d}_{v}", alvo, dist, yaw, pit, res=(600, 700))
