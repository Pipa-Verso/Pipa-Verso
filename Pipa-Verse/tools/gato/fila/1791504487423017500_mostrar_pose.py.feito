import bpy, math
from mathutils import Vector, Euler
if bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_cancel(restore_frame=False)
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; arm.hide_set(True)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0.0, 0.08)); r3.view_distance = 0.75; r3.view_rotation = Euler((math.radians(75), 0, math.radians(-60))).to_quaternion(); sp.shading.type = 'MATERIAL'
bpy.ops.wm.save_mainfile(); print("pose deitada parada no viewport")
