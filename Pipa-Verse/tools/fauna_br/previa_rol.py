import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Onca_rig"]; ad = arm.animation_data; sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != "Onca_jogo")
for tr in list(ad.nla_tracks): ad.nla_tracks.remove(tr)
ad.action = None; t1 = ad.nla_tracks.new(); t1.name = "previa"; f = 0
for nome, rep in (("on_deitado_APROVADA", 1), ("on_rolar", 1), ("on_de_lado", 1), ("on_desrolar", 1), ("on_deitado_APROVADA", 1)):
    s = t1.strips.new(nome + str(f), f, bpy.data.actions[nome]); s.repeat = rep; f = int(s.frame_end) + 1
sc.frame_start = 0; sc.frame_end = f - 1; arm.hide_set(True)
win = bpy.context.window_manager.windows[0]; area = max((x for x in win.screen.areas if x.type == 'VIEW_3D'), key=lambda x: x.width * x.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_location = Vector((0, 0, 0.25)); r3.view_distance = 3.0; r3.view_rotation = Euler((math.radians(70), 0, math.radians(-125))).to_quaternion(); sp.shading.type = 'MATERIAL'
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
bpy.ops.wm.save_mainfile(); print("prévia 0 ..", sc.frame_end)
