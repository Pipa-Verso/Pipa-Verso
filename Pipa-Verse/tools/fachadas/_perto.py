PREF = "loja"; PERTO = {"pipas": ((26.0, 56.5, 1.4), 5.5, (84, 0, 190)), "pipas_porta": ((26.0, 55.8, 1.3), 3.0, (86, 0, 180)), "wear": ((15.0, 56.5, 1.4), 5.5, (84, 0, 170)), "wear_porta": ((15.0, 55.8, 1.3), 3.0, (86, 0, 180))}
import bpy, math
from mathutils import Vector, Euler
PREF = globals().get("PREF", "wear"); PERTO = globals().get("PERTO", {})
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 1200, 800
for nome, (alvo, dist, rot) in PERTO.items():
    r3.view_location = Vector(alvo); r3.view_rotation = Euler([math.radians(v) for v in rot]).to_quaternion(); r3.view_distance = dist
    sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fachadas\fotos\{PREF}_{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
sp.overlay.show_overlays = True; print("fotos perto ok")
