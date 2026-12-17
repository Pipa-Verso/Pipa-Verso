import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; MW = arm.matrix_world
arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for ac, q in (("jg_de_lado", 0), ("jg_de_lado", 50), ("jg_de_lado", 100), ("jg_rolar", 36)):
    arm.animation_data.action = bpy.data.actions[ac]; sc.frame_set(q); bpy.context.view_layer.update(); P = arm.pose.bones
    c = (MW @ P["Neck_M_010"].head + MW @ P["Head_M_013"].head) / 2
    for nome, rot in (("a", (70, 0, -40)), ("b", (70, 0, 40)), ("c", (100, 0, -90)), ("d", (30, 0, 180))):
        r3.view_location = c; r3.view_distance = 0.75; r3.view_rotation = Euler([math.radians(x) for x in rot]).to_quaternion()
        sc.render.resolution_x = 420; sc.render.resolution_y = 300; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jcab_{ac}_{q}_{nome}.png"
        with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
