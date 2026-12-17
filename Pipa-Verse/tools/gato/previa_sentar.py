# Prévia: faixas NLA "sentar" (0-32) + "sentado" repetido; toca em loop no viewport. Não muda as ações.
import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Gato_rig"]; ad = arm.animation_data; sc = bpy.context.scene
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None
t1 = ad.nla_tracks.new(); t1.name = "previa"
s1 = t1.strips.new("sentar", 0, bpy.data.actions["sentar"])
s2 = t1.strips.new("sentado", 37, bpy.data.actions["sentado"]); s2.repeat = 2
sc.frame_start = 0; sc.frame_end = int(s2.frame_end)
arm.hide_set(True)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0.0, 0.15)); r3.view_distance = 1.0; r3.view_rotation = Euler((math.radians(80), 0, math.radians(-60))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("prévia tocando 0 ..", sc.frame_end)
