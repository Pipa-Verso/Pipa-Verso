import bpy
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\energia\enfeites\foto_lib.py", encoding="utf-8").read())
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D': a.spaces.active.shading.color_type = 'TEXTURE'
foto("t_cima", (0.02, 0.0, 0.08), 0.9, 0, 0, 50, 1000, 700, material=False)
foto("t_lado_x", (0.02, 0.0, 0.08), 0.9, 90, 90, 50, 1000, 700, material=False)
foto("t_lado_y", (0.02, 0.0, 0.08), 0.9, 90, 0, 50, 1000, 700, material=False)
