exec(open(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\jg_deitar.py", encoding="utf-8").read())
import math
from mathutils import Vector as V, Euler
for n in ("Jaw_M_042", "UpLip_L_057", "UpLip_R_059", "FrontLipSide_L_061", "FrontLipSide_R_063", "Nose_L_053", "Nose_R_055", "Nose_M_0109", "Ear1_L_0103", "Ear2_L_0104", "Ear4_R_0106", "Ear2_R_0107"):
    pb = P[n]; M = mundo(n); print(f"{n:20s} cab {tuple(round(x,3) for x in M.translation)} eixoY {tuple(round(x,2) for x in M.to_3x3().col[1].normalized())} eixoX {tuple(round(x,2) for x in M.to_3x3().col[0].normalized())}")
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == "VIEW_3D"), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == "WINDOW"][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = "MATERIAL"; sp.overlay.show_overlays = False
XH = mundo("Head_M_013").to_3x3().col[0].normalized()
XL = mundo("UpLip_L_057").to_3x3().col[0].normalized(); XR = mundo("UpLip_R_059").to_3x3().col[0].normalized()
ZL = mundo("UpLip_L_057").to_3x3().col[2].normalized(); ZR = mundo("UpLip_R_059").to_3x3().col[2].normalized()
TESTES = {"neutro": {}, "jaw-30": {"Jaw_M_042": (XH, -30)},
          "lab_x+": {"UpLip_L_057": (XL, 40), "UpLip_R_059": (XR, 40), "Jaw_M_042": (XH, -20)}, "lab_x-": {"UpLip_L_057": (XL, -40), "UpLip_R_059": (XR, -40), "Jaw_M_042": (XH, -20)},
          "lab_z+": {"UpLip_L_057": (ZL, 40), "UpLip_R_059": (ZR, 40), "Jaw_M_042": (XH, -20)}, "lab_z-": {"UpLip_L_057": (ZL, -40), "UpLip_R_059": (ZR, -40), "Jaw_M_042": (XH, -20)}}
for nome, rots in TESTES.items():
    neutro()
    for n, (ax, ang) in rots.items(): girar_mundo(n, Quaternion(ax, math.radians(ang)), MW @ P[n].head)
    c = V((-0.013, -0.68, 0.43))
    for vn, rot in (("lado", (88, 0, -90)), ("fr", (82, 0, 0)), ("34", (85, 0, -45))):
        r3.view_location = c; r3.view_distance = 0.16; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion()
        sc.render.resolution_x = 400; sc.render.resolution_y = 300; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jb_{nome}_{vn}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
