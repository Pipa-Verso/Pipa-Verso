import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for ac, q in globals()["QUADROS"]:
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    omb = MW @ P["Shoulder_L_0144"].head; qd = MW @ P["Hip_L_0220"].head
    for nome, rot, alvo, d in (("lado", (85, 0, -90), V((0, 0, 0.25)), 1.5), ("omb", (75, 0, 60), omb, 0.7), ("quad", (75, 0, 120), qd, 0.7), ("baixo", (120, 0, 90), V((0, 0, 0.15)), 1.4), ("fr", (82, 0, 10), V((0, -0.35, 0.2)), 1.0)):
        r3.view_location = alvo; r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 500; sc.render.resolution_y = 340; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jcc_{ac}_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
