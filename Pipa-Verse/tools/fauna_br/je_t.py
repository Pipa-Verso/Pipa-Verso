SO_TESTE = True; FT = 60; SG_OR = 1
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_encarar.py", encoding="utf-8").read())
import math
from mathutils import Vector as V, Euler
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == "VIEW_3D"), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == "WINDOW"][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False
c0 = MW @ P["Head_M_013"].head
for nome, rot in (("fr", (80, 0, 0)), ("34", (80, 0, -40)), ("lado", (88, 0, -90))):
    r3.view_location = c0 + V((0, -0.05, -0.05)); r3.view_distance = 0.5; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 500; sc.render.resolution_y = 400; sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\je-1_" + nome + ".png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
