exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1)
print("mín (mm): frente %.1f trás %.1f antebraço %.1f canela %.1f rabo %.1f geral %.1f" % tuple(malha_min(x) * 1000 for x in (FRENTE, TRAS, ANTE, CANELA, RABO, TUDO)))
import math
from mathutils import Vector as V, Euler
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == "VIEW_3D"), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == "WINDOW"][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False
for nome, rot, alvo, d in (("jz_lado", (88, 0, -90), (0, 0.0, 0.15), 1.3), ("jz_34", (72, 0, -130), (0, 0.1, 0.15), 1.2), ("jz_fr", (82, 0, 10), (0, -0.35, 0.15), 0.9), ("jz_tras", (70, 0, 180), (0, 0.3, 0.12), 0.9)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 600; sc.render.resolution_y = 400; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
