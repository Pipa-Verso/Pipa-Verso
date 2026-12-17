SO_TESTE = True
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_rolar.py", encoding="utf-8").read())
import math
from mathutils import Vector as V, Euler
print("mín geral %.1f mm" % (malha_min(TUDO) * 1000))
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == "VIEW_3D"), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == "WINDOW"][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False
for nome, rot, alvo, d in (("jr_lado", (80, 0, 90), (0.1, 0.0, 0.15), 1.6), ("jr_cima", (25, 0, 90), (0.1, 0, 0.1), 1.8), ("jr_fr", (78, 0, 20), (0.1, -0.4, 0.15), 1.2), ("jr_costas", (80, 0, -90), (0.1, 0, 0.15), 1.6)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 600; sc.render.resolution_y = 400; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
