import bpy, math
from mathutils import Euler
w = bpy.context.window_manager.windows[0]
a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; sp = a.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = True; sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True
rv.view_perspective = 'PERSP'; rv.view_location = (-5, 5, 4); rv.view_distance = 175; sp.lens = 40
rv.view_rotation = Euler([math.radians(v) for v in (55, 0, -45)]).to_quaternion()
bpy.ops.wm.save_mainfile()
