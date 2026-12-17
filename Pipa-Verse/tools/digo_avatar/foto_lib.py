# Foto do viewport sem trazer o Blender para a frente: posiciona a vista e usa screen.screenshot_area.
import bpy, math, os
from mathutils import Vector, Euler, Quaternion
PASTA = r"D:/Pipa Verse/Pipa-Verse/tools/digo_avatar/fotos/"
def area3d():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a
def foto(nome, alvo, dist, yaw, pitch, modo='MATERIAL', lente=35):
    w, a = area3d(); sp = a.spaces.active; r3 = sp.region_3d
    sp.shading.type = modo
    if modo == 'MATERIAL': sp.shading.use_scene_world = False; sp.shading.use_scene_lights = False
    sp.overlay.show_overlays = False; sp.lens = lente; sp.clip_end = 3000
    r3.view_perspective = 'PERSP'; r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(90 - pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    for reg in a.regions: reg.tag_redraw()
    bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=2)
    reg = [g for g in a.regions if g.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=reg):
        bpy.ops.screen.screenshot_area(filepath=PASTA + nome + ".png")
    print("foto", nome)

def foto_ossos(nome, alvo, dist, yaw, pitch, lente=35, alfa=0.35):
    """Foto com o esqueleto visível: sólido em raio-X, sobreposições só dos ossos."""
    w, a = area3d(); sp = a.spaces.active; r3 = sp.region_3d
    sp.shading.type = 'SOLID'; sp.shading.show_xray = True; sp.shading.xray_alpha = alfa; sp.shading.color_type = 'TEXTURE'
    sp.overlay.show_overlays = True; sp.overlay.show_bones = True; sp.overlay.show_floor = False; sp.overlay.show_axis_x = False; sp.overlay.show_axis_y = False
    sp.overlay.show_cursor = False; sp.overlay.show_object_origins = False; sp.overlay.show_text = False; sp.overlay.show_stats = False
    sp.show_gizmo = False
    sp.lens = lente; r3.view_perspective = 'PERSP'; r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(90 - pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=2)
    reg = [g for g in a.regions if g.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=reg):
        bpy.ops.screen.screenshot_area(filepath=PASTA + nome + ".png")
    sp.shading.show_xray = False; sp.show_gizmo = True
    print("foto", nome)

def render(nome, alvo, dist, yaw, pitch, modo='MATERIAL', lente=35, res=(1400, 1000)):
    """Foto pelo render do viewport (OpenGL): funciona mesmo com a janela minimizada."""
    w, a = area3d(); sp = a.spaces.active; r3 = sp.region_3d
    sp.shading.type = modo
    if modo == 'MATERIAL': sp.shading.use_scene_world = False; sp.shading.use_scene_lights = False
    sp.overlay.show_overlays = False; sp.lens = lente; sp.clip_end = 3000
    r3.view_perspective = 'PERSP'; r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(90 - pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    cena = bpy.context.scene; rx, ry, pc = cena.render.resolution_x, cena.render.resolution_y, cena.render.resolution_percentage
    cena.render.resolution_x, cena.render.resolution_y, cena.render.resolution_percentage = res[0], res[1], 100
    reg = [g for g in a.regions if g.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=reg):
        bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(PASTA + nome + ".png")
    cena.render.resolution_x, cena.render.resolution_y, cena.render.resolution_percentage = rx, ry, pc
    print("render", nome)
