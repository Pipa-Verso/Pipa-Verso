import bpy, math, numpy as np
from mathutils import Vector, Euler
def incluir(l):
    for c in l.children:
        if c.name in ("Digo_novo_original",): c.exclude = False
        incluir(c)
incluir(bpy.context.view_layer.layer_collection)
R = bpy.data.objects["Digo_novo_rig"]; M = bpy.data.objects["Digo_novo_malha"]
R.animation_data_create(); R.animation_data.action = None
for pb in R.pose.bones: pb.matrix_basis.identity()
for o in bpy.context.view_layer.objects: o.hide_set(o.name not in (R.name, M.name)); o.select_set(False)
R.show_in_front = True; R.data.display_type = 'STICK'
bpy.context.view_layer.update()
w, ar = next((w, a) for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D'); sp = ar.spaces.active; r3 = sp.region_3d
sp.shading.type = 'SOLID'; sp.shading.show_xray = True; sp.shading.xray_alpha = 0.45; sp.shading.color_type = 'TEXTURE'; sp.shading.light = 'STUDIO'
sp.overlay.show_overlays = True; sp.overlay.show_bones = True; sp.overlay.show_floor = False; sp.overlay.show_axis_x = sp.overlay.show_axis_y = False
sp.overlay.show_cursor = False; sp.overlay.show_object_origins = False; sp.overlay.show_text = False; sp.overlay.show_stats = False; sp.show_gizmo = False
reg = [g for g in ar.regions if g.type == 'WINDOW'][0]
def foto(n, alvo, dist, yaw, pitch=0):
    r3.view_perspective = 'ORTHO'; r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(90 - pitch), 0, math.radians(yaw)), 'XYZ').to_quaternion()
    bpy.ops.wm.redraw_timer(type='DRAW_WIN_SWAP', iterations=2)
    with bpy.context.temp_override(window=w, area=ar, region=reg): bpy.ops.screen.screenshot_area(filepath=rf"D:/Pipa Verse/Pipa-Verse/tools/digo_novo/fotos/{n}.png")
foto("17_juntas_frente", (0, 0, 0.82), 2.0, 0); foto("17_juntas_lado", (0, 0, 0.82), 2.0, 90)
foto("17_juntas_braco", (0.45, 0, 1.18), 0.75, 0); foto("17_juntas_perna", (0.15, 0, 0.45), 0.9, 0); foto("17_juntas_perna_lado", (0.15, 0, 0.45), 0.9, 90)
sp.shading.show_xray = False; sp.show_gizmo = True
