import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
arm.animation_data.action = bpy.data.actions[globals().get("AC", "jg_parado_b")]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
for q in globals().get("QS", range(30, 56, 3)):
    sc.frame_set(q); bpy.context.view_layer.update()
    r3.view_location = V((0.0, -0.35, 0.12)); r3.view_distance = 1.0; r3.view_rotation = Euler([math.radians(a) for a in (80, 0, 60)]).to_quaternion()
    sc.render.resolution_x = 500; sc.render.resolution_y = 340; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jp_{q:03d}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
