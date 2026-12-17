import bpy, math
from mathutils import Vector, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
for o in col.all_objects:
    if o.type == 'MESH' and len(o.data.vertices) < 100: o.hide_set(True)
arm.hide_set(True); sc.frame_start = 0; sc.frame_end = 352
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((-0.05, 0, 0.36)); r3.view_distance = 2.6; r3.view_rotation = Euler((math.radians(78), 0, math.radians(-50))).to_quaternion(); sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
bpy.ops.wm.save_mainfile(); print("tocando 0..352")
