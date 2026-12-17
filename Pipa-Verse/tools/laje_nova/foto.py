# Foto do viewport do Blender aberto (vista enquadrada) -> tools/laje_nova/fotos/<NOME>.png
import bpy, math
from mathutils import Vector, Euler
NOME = "f"; ALVO = (0, 0, 6); DIST = 230; ROT = (0, 0, 0); PERSP = 'ORTHO'; LENTE = 50
SHADE = 'MATERIAL'
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; rv = sp.region_3d
sp.shading.type = SHADE; sp.shading.color_type = 'MATERIAL'; sp.shading.light = 'STUDIO'
sp.shading.show_shadows = False; sp.shading.show_cavity = False
if SHADE == 'MATERIAL':
    sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
sp.overlay.show_floor = False; sp.overlay.show_axis_x = False; sp.overlay.show_axis_y = False
sp.overlay.show_relationship_lines = False; sp.overlay.show_overlays = False; sp.clip_end = 3000; sp.lens = LENTE
rv.view_perspective = PERSP; rv.view_location = ALVO; rv.view_distance = DIST
rv.view_rotation = Euler([math.radians(v) for v in ROT]).to_quaternion()
lc = bpy.context.view_layer.layer_collection.children.get("Biblioteca_assets")
if lc: lc.exclude = True
with bpy.context.temp_override(window=w, area=a, region=r):
    bpy.ops.render.opengl(view_context=True)
cam = r"D:\Pipa Verse\Pipa-Verse\tools\laje_nova\fotos\%s.png" % NOME
bpy.data.images["Render Result"].save_render(cam)
print("foto", cam)
