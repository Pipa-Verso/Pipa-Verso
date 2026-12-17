import bpy, math
from mathutils import Vector, Euler
col = bpy.data.collections["Jaguar"]; sc = bpy.context.scene; arm = [o for o in col.all_objects if o.type == 'ARMATURE'][0]; ad = arm.animation_data
for c in bpy.data.collections: c.hide_viewport = (c.name != "Jaguar")
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; t1 = ad.nla_tracks.new(); f = 0
for nome in globals().get("SEQ", ("jg_parado_a", "jg_espreguicar", "jg_parado_b")):
    s = t1.strips.new(nome + str(f), f, bpy.data.actions[nome]); f = int(s.frame_end) + 1
sc.frame_start = 0; sc.frame_end = f - 1; arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((x for x in win.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, -0.2, 0.4)); r3.view_distance = globals().get("DIST_P", 2.8); r3.view_rotation = Euler((math.radians(80), 0, math.radians(globals().get("ROT_P", -55)))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
bpy.ops.wm.save_mainfile(); print("prévia 0 ..", sc.frame_end)
