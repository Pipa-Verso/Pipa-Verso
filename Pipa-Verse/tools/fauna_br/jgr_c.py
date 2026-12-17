CURVA_C = -9; NE = 40; SO_TESTE = True
exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_rolar.py", encoding="utf-8").read())
import math
from mathutils import Vector as V, Euler
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == "VIEW_3D"), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == "WINDOW"][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False
c0 = MW @ P["Spine2_M_07"].head; c0.z = 0.15
for nome, rot in (("cima", (15, 0, -90)), ("v3", (75, 0, -60))):
    r3.view_location = c0; r3.view_distance = 1.8; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 600; sc.render.resolution_y = 400; sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jc_-9_" + nome + ".png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
