# Deixa o andar tocando em loop no viewport, enquadrado de 3/4, sem os ossos por cima.
import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Galinha_rig"]; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions[globals().get("ACAO", "andar")]
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height)
reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_perspective = 'PERSP'; r3.view_location = Vector((0, 0, 0.2)); r3.view_distance = 1.0
r3.view_rotation = Euler((math.radians(78), 0, math.radians(120))).to_quaternion()
sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'
sc.frame_start = 0; sc.frame_end = int(bpy.data.actions[globals().get("ACAO", "andar")].frame_end)
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando", arm.animation_data.action.name, sc.frame_start, sc.frame_end)
