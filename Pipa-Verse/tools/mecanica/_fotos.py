ALVO = (-7.0, 55.4, 2.0); PREF = "mec"
import bpy, math
from mathutils import Vector, Euler
ALVO = Vector(globals().get("ALVO", (26.0, 55.3, 4.5))); PREF = globals().get("PREF", "pipas")
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW'); sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
sc = bpy.context.scene; sc.render.resolution_x, sc.render.resolution_y = 1400, 800
VISTAS = {"frente": ((88, 0, 180), 15, (0, 0, 0.3)), "placa": ((88, 0, 180), 6.5, (0, 0, 1.9)), "portao": ((80, 0, 200), 3.2, (-3.0, 0.4, -1.0)), "porta": ((85, 0, 160), 3.2, (-4.9, 0.3, -0.7)), "pneus": ((72, 0, 205), 2.6, (-4.0, 0.3, -1.3)), "zebra": ((88, 0, 180), 2.0, (-0.7, 0.1, -1.4)), "lado": ((85, 0, 140), 7.5, (0, 0, 0)), "calcada": ((78, 0, 200), 12, (0, 3.5, -2.8)), "longe": ((84, 0, 175), 30, (0, 0, -1.5))}
for nome, (rot, dist, desl) in VISTAS.items():
    r3.view_location = ALVO + Vector(desl); r3.view_rotation = Euler([math.radians(v) for v in rot]).to_quaternion(); r3.view_distance = dist; r3.view_perspective = 'PERSP'
    sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\mecanica\fotos\{PREF}_{nome}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
r3.view_location = ALVO; r3.view_rotation = Euler((math.radians(85), 0, math.radians(195))).to_quaternion(); r3.view_distance = 9
sp.overlay.show_overlays = True
print("fotos ok")
