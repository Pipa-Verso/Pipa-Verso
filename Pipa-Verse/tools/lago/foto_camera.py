# Foto por câmera própria (render OpenGL do workbench), sem depender do viewport. Vars: FOTO (nome), VISTA ('topo'|'persp'|'norte'...)
import bpy, os, math
from mathutils import Vector
VISTA = globals().get("VISTA", "topo"); FOTO = globals().get("FOTO", "centro_" + VISTA)
sc = bpy.context.scene
cam = bpy.data.objects.get("CamFoto")
if cam is None:
    cd = bpy.data.cameras.new("CamFoto"); cam = bpy.data.objects.new("CamFoto", cd); sc.collection.objects.link(cam)
cd = cam.data; cd.clip_end = 20000
if VISTA == "topo":
    cd.type = 'ORTHO'; cd.ortho_scale = globals().get('ESCALA', 1800); cam.location = (*globals().get('CENTRO', (10, 115)), 900); cam.rotation_euler = (0, 0, 0)
    sc.render.resolution_x = 1600; sc.render.resolution_y = 1600
else:
    cd.type = 'PERSP'; cd.lens = 35
    alvo = Vector(globals().get("ALVO", (0, 0, 10)))
    pos = Vector(globals().get("POS", (0, -330, 180)))
    cam.location = pos
    d = alvo - pos; cam.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    sc.render.resolution_x = 1600; sc.render.resolution_y = 1000
sc.camera = cam
sc.display.shading.light = 'STUDIO'; sc.display.shading.color_type = globals().get('COR', 'TEXTURE')
sc.display.shading.show_shadows = True; sc.display.shading.show_cavity = False
sc.display.shading.show_backface_culling = True   # igual ao Unity: verso nao aparece
sc.render.engine = 'BLENDER_WORKBENCH' if globals().get('MODO', 'SOLID') == 'SOLID' else 'BLENDER_EEVEE'
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]
r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces[0]
for s_ in a.spaces:
    if s_.type == 'VIEW_3D': sp = s_
sp.shading.type = globals().get('MODO', 'SOLID'); sp.shading.color_type = globals().get('COR', 'TEXTURE'); sp.shading.light = 'STUDIO'; sp.shading.show_shadows = True; sp.shading.show_backface_culling = True
sp.region_3d.view_perspective = 'CAMERA'
if globals().get('MODO', 'SOLID') == 'MATERIAL':
    sp.shading.use_scene_world = True; sp.shading.use_scene_lights = True
    sc.eevee.taa_samples = 16
with bpy.context.temp_override(window=w, area=a, region=r, scene=sc):
    ov = sp.overlay.show_overlays; sp.overlay.show_overlays = False
    bpy.ops.render.opengl(view_context=(globals().get('MODO', 'SOLID') != 'SOLID'))
    sp.overlay.show_overlays = ov
p = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\lago\fila", FOTO + ".png")
bpy.data.images["Render Result"].save_render(p)
print("foto", p)
