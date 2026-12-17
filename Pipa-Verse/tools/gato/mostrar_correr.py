import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene
arm.animation_data.action = bpy.data.actions["correr"]
sc.frame_start = 0; sc.frame_end = 11; sc.render.fps = 24; sc.frame_set(0)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height)
reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]
r3 = sp.region_3d; r3.view_perspective = 'PERSP'; r3.view_location = Vector((0, -0.04, 0.17)); r3.view_distance = 0.9
r3.view_rotation = Euler([math.radians(a) for a in (82, 0, 90)]).to_quaternion()
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
bpy.ops.wm.save_mainfile()
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando correr 0-11; salvo", bpy.data.filepath)
