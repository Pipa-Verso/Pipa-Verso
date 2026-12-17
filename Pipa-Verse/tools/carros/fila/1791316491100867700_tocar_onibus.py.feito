import bpy
from mathutils import Vector
sc = bpy.context.scene
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; rv = sp.region_3d
rv.view_location = Vector((18, 22, 1)); rv.view_distance = 34; rv.view_rotation = Vector((0.75, -0.45, 0.5)).normalized().to_track_quat('Z', 'Y')
sc.frame_set(1)
with bpy.context.temp_override(window=w, area=a, region=r):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando", sc.frame_start, sc.frame_end)
