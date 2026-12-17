import bpy, math
from mathutils import Euler
t = bpy.data.objects["Tenis_Vila_1"].matrix_world.translation
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            sp = a.spaces.active; sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'; sp.overlay.show_overlays = True
            r3 = sp.region_3d; r3.view_location = (t.x, t.y, t.z - 0.4); r3.view_distance = 2.5
            r3.view_rotation = Euler((math.radians(85), 0, 0)).to_quaternion()
