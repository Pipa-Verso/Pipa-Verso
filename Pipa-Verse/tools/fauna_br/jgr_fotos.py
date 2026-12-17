import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for ac, q in globals()["QUADROS"]:
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    c = MW @ P["Spine2_M_07"].head; c.z = 0.15
    for nome, rot, d in globals().get("CAMS", (("costas", (55, 0, -110), 1.9), ("barriga", (60, 0, 70), 1.9), ("cima", (15, 0, -90), 2.0))):
        r3.view_location = c; r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = globals().get("RX", 480); sc.render.resolution_y = globals().get("RY", 330); sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jgr_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
