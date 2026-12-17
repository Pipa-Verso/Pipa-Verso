import bpy, math
from mathutils import Vector, Euler
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\digo_bike\fotos"
PREF = globals().get("PREF", "c")
for _a in [a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == "VIEW_3D"]: _a.spaces[0].overlay.show_bones = False
N = bpy.data.objects["Digo_genies"]; sc = bpy.context.scene
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
win = next(w for w in bpy.context.window_manager.windows if area in w.screen.areas[:])
reg = next(r for r in area.regions if r.type == 'WINDOW')
r3 = area.spaces[0].region_3d
c = N.matrix_world.translation + Vector((0, 0, 0.75))
VISTAS = {"lado": (80, 90), "frente": (80, 0), "tras": (80, 180), "cima": (35, 60)}
sc.render.resolution_x, sc.render.resolution_y = 900, 900
for q in globals().get("QUADROS", (0, 9, 18, 27)):
    sc.frame_set(q)
    for nome, (rx, rz) in VISTAS.items():
        r3.view_location = c; r3.view_rotation = Euler((math.radians(rx), 0, math.radians(rz))).to_quaternion(); r3.view_distance = 2.6
        sc.render.filepath = f"{PASTA}\{PREF}_q{q:02d}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg):
            bpy.ops.render.opengl(write_still=True, view_context=True)
r3.view_rotation = Euler((math.radians(80), 0, math.radians(90))).to_quaternion(); r3.view_distance = 3.2
sc.frame_set(0)
print("fotos ok")
