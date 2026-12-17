import bpy
from mathutils import Vector, Euler
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            for sp in a.spaces:
                if sp.type == 'VIEW_3D':
                    r3 = sp.region_3d; r3.view_perspective = 'PERSP'
                    r3.view_location = Vector((0, 0, 0)); r3.view_distance = 420
                    r3.view_rotation = Euler((0.95, 0, 0.25)).to_quaternion()
                    sp.shading.color_type = 'TEXTURE'; sp.shading.show_shadows = True
bpy.ops.wm.save_mainfile()
c = {}
for col in bpy.context.scene.collection.children:
    print(col.name, len(col.all_objects))
print("salvo", bpy.data.filepath)
