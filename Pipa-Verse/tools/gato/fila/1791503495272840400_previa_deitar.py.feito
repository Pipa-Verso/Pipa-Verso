import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data; sc = bpy.context.scene
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; t1 = ad.nla_tracks.new(); t1.name = "previa"
a = t1.strips.new("sentar", 0, bpy.data.actions["sentar_APROVADA"])
b = t1.strips.new("deitar", 37, bpy.data.actions["deitar"])
c = t1.strips.new("deitado", 78, bpy.data.actions["deitado"]); c.repeat = 2
sc.frame_start = 0; sc.frame_end = int(c.frame_end); arm.hide_set(True)
win = bpy.context.window_manager.windows[0]
area = max((x for x in win.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, -0.02, 0.12)); r3.view_distance = 1.0; r3.view_rotation = Euler((math.radians(78), 0, math.radians(-55))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("prévia 0 ..", sc.frame_end)
