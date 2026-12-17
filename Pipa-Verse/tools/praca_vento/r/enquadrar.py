import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            r = [x for x in a.regions if x.type == 'WINDOW'][0]
            sp = a.spaces[0]; sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'; sp.shading.show_cavity = True
            sp.overlay.show_relationship_lines = False
            with bpy.context.temp_override(window=w, area=a, region=r):
                bpy.ops.view3d.view_axis(type='TOP')
                bpy.ops.view3d.view_all()
            r3 = sp.region_3d; r3.view_perspective = 'PERSP'
            from mathutils import Euler, Vector
            r3.view_rotation = Euler((0.95, 0, 0)).to_quaternion(); r3.view_location = Vector((0, -5, 0)); r3.view_distance = 330
print("viewport enquadrado na praça")
