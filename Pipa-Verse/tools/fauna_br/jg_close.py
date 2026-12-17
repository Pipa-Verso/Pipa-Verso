import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.animation_data.action = bpy.data.actions[globals().get("AC", "jg_andar")]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for q in globals().get("QS", (4, 12, 20, 28)):
    sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    omb = MW @ P["Shoulder_L_0144"].head; qd = MW @ P["Hip_L_0220"].head; cab = MW @ P["Head_M_013"].head
    for nome, rot, alvo, d in (("ombE", (85, 0, 90), omb, 0.8), ("ombD", (85, 0, -90), omb * V((-1, 1, 1)), 0.8), ("quad", (80, 0, 140), qd, 0.8), ("baixo", (125, 0, 90), V((0, 0, 0.25)), 1.6), ("cab", (80, 0, 40), cab, 0.7)):
        r3.view_location = alvo; r3.view_distance = d; r3.view_rotation = Euler([math.radians(a) for a in rot]).to_quaternion()
        sc.render.resolution_x = 520; sc.render.resolution_y = 360; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jc_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
