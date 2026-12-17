# Foto do viewport visível (screenshot_area), enquadrando a coleção pedida, vista dada.
import bpy, os, math
from mathutils import Vector, Euler
COL = globals().get("COL", "Capivara"); VISTA = globals().get("VISTA", "lado"); NOME = globals().get("NOME", "foto")
SAIDA = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos", NOME + ".png")
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height)
reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]
objs = [bpy.data.objects[n] for n in globals()["OBJS"]] if "OBJS" in globals() else [o for o in bpy.data.collections[COL].all_objects if o.type == 'MESH' and o.visible_get()]
mn = Vector((1e9,)*3); mx = Vector((-1e9,)*3); dg = bpy.context.evaluated_depsgraph_get()
for o in objs:
    oe = o.evaluated_get(dg); me = oe.to_mesh()
    for v in list(me.vertices)[::max(1, len(me.vertices)//4000)]:
        w = o.matrix_world @ v.co; mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    oe.to_mesh_clear()
if "FIXO" in globals(): mn, mx = globals()["FIXO"]
centro = (mn + mx) / 2; tam = max(mx - mn)
sp.clip_start = max(0.001, tam * 0.001); sp.clip_end = tam * 20
r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = centro; r3.view_distance = tam * 1.9
rot = {"lado": (90, 0, 90), "frente": (90, 0, 180), "tres4": (70, 0, 135), "cima": (0, 0, 0), "tras": (90, 0, 0), "rosto": (85, 0, 0), "rosto34": (80, 0, -35), "baixo": (115, 0, 70), "outro": (90, 0, -90)}[VISTA]
r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
sp.shading.type = globals().get("SHADING", "SOLID"); sp.shading.color_type = 'TEXTURE' if sp.shading.type == 'SOLID' else sp.shading.color_type
sp.overlay.show_overlays = globals().get("OVERLAYS", True)
with bpy.context.temp_override(window=win, area=area, region=reg):
    cena = bpy.context.scene; cena.render.resolution_x = 1100; cena.render.resolution_y = 900; cena.render.resolution_percentage = 100
    cena.render.image_settings.file_format = 'PNG'; cena.render.filepath = SAIDA
    bpy.ops.render.opengl(write_still=True, view_context=True)
print("foto", SAIDA, "centro", centro, "tam", tam)
