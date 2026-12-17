import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Capivara_rig"]; ad = arm.animation_data; sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != "Capivara_jogo")
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; t1 = ad.nla_tracks.new(); t1.name = "previa"
a = t1.strips.new("parado", 0, bpy.data.actions["cap_parado_APROVADA"]); a.action_frame_end = 47; a.frame_end = 47
b = t1.strips.new("deitar", 48, bpy.data.actions["cap_deitar"]); c = t1.strips.new("deitado", 89, bpy.data.actions["cap_deitado"]); c.repeat = 1.5
sc.frame_start = 0; sc.frame_end = int(c.frame_end); arm.hide_set(True)
win = bpy.context.window_manager.windows[0]
area = max((x for x in win.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0, 0.22)); r3.view_distance = 2.0; r3.view_rotation = Euler((math.radians(78), 0, math.radians(-55))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("prévia 0 ..", sc.frame_end)
