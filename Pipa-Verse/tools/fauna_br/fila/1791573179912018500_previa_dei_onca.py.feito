import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Onca_rig"]; ad = arm.animation_data; sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; t1 = ad.nla_tracks.new(); t1.name = "previa"
a = t1.strips.new("parado", 0, bpy.data.actions["on_parado_APROVADA"])
b = t1.strips.new("deitar", int(a.frame_end) + 1, bpy.data.actions["on_deitar"]); c = t1.strips.new("deitado", int(b.frame_end) + 1, bpy.data.actions["on_deitado"]); c.repeat = 1.5
sc.frame_start = 0; sc.frame_end = int(c.frame_end); arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((x for x in win.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0, 0.35)); r3.view_distance = 3.2; r3.view_rotation = Euler((math.radians(75), 0, math.radians(-55))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
bpy.ops.wm.save_mainfile(); print("prévia 0 ..", sc.frame_end)
