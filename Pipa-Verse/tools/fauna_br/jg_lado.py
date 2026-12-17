import bpy, math
from mathutils import Vector as V, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]
ad = arm.animation_data
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = bpy.data.actions[globals().get("AC", "jg_andar")]; arm.hide_set(True)
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
win = bpy.context.window_manager.windows[0]; area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False
for q in globals().get("QS", (0, 8, 16, 24)):
    sc.frame_set(q); bpy.context.view_layer.update()
    r3.view_perspective = 'PERSP'; r3.view_location = V((0, 0.0, 0.38)); r3.view_distance = 2.8; r3.view_rotation = Euler([math.radians(a) for a in (88, 0, -90)]).to_quaternion()
    sc.render.resolution_x = 900; sc.render.resolution_y = 500; sc.render.filepath = rf"D:\Pipa Verse\Pipa-Verse\tools\fauna_br\fotos\jl_{q:03d}.png"
    with bpy.context.temp_override(window=win, area=area, region=reg): bpy.ops.render.opengl(write_still=True, view_context=True)
