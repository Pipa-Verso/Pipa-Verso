import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.hide_set(True); arm.animation_data.action = bpy.data.actions["jg_encarar"]
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for q in (0, 45, 64):
    sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    c = MW @ P["Jaw_M_042"].head + V((0, -0.08, -0.02))
    for nome, rot in (("fr", (85, 0, 0)), ("esq", (88, 0, 70)), ("dir", (88, 0, -70))):
        r3.view_location = c; r3.view_distance = 0.30; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion()
        sc.render.resolution_x = 400; sc.render.resolution_y = 300; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jeb_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
