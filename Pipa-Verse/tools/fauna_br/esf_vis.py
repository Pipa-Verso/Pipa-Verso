import bpy, math
from mathutils import Vector as V, Euler
src = open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\deitar_onca.py", encoding="utf-8").read()
exec(src.split("CAB_DEIT = (12, -18, 0)")[0])
CAB_DEIT = (12, -18, 0)
CAN = [v.index for v in g.data.vertices if dom(v).startswith(("canela", "dedost"))]
PRM.update(globals().get("CFG", {}))
for _ in range(10):
    pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); PRM["JZ"] += (0.002 - malha_min(CAN)) * 0.9
pose(1, 1, (1, 1), (0, 0), CAB_DEIT, 0, 1); print("JZ", round(PRM["JZ"], 3), "canela", round(malha_min(CAN) * 1000, 1), "mín geral", round(malha_min(TUDO) * 1000, 1))
arm.animation_data.action = None; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
TAG = globals().get("TAG", "x")
for nome, rot, alvo, d in (("E", (80, 0, 90), (0.1, 0.25, 0.15), 0.9), ("D", (80, 0, -90), (-0.1, 0.25, 0.15), 0.9), ("tras", (60, 0, 180), (0, 0.4, 0.15), 1.0), ("34", (70, 0, -140), (0, 0.1, 0.2), 1.8), ("fr", (80, 0, 0), (0, -0.4, 0.15), 1.2)):
    r3.view_location = V(alvo); r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
    sc.render.resolution_x = 700; sc.render.resolution_y = 450; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\esf_{TAG}_{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True
