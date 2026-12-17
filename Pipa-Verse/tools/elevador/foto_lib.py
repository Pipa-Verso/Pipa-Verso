# Foto do viewport sem trazer o Blender para a frente: posiciona a vista e usa screen.screenshot_area.
import bpy, math, os
from mathutils import Vector, Euler, Quaternion
PASTA = r"D:/Pipa Verse/Pipa-Verse/tools/elevador/fotos/"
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
