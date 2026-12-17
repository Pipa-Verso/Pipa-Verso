import bpy, math
from mathutils import Vector, Euler
arm = bpy.data.objects["Gato_rig"]; sc = bpy.context.scene; ac = bpy.data.actions[globals().get("ACAO", "andar")]
arm.animation_data.action = ac; arm.hide_set(True)
sc.frame_start = 0; sc.frame_end = int(ac.frame_end)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_perspective = 'PERSP'; r3.view_location = Vector((0, 0.03, 0.17)); r3.view_distance = 1.0
r3.view_rotation = Euler((math.radians(80), 0, math.radians(-60))).to_quaternion(); sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True; sp.clip_start = 0.01; sp.clip_end = 100
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando", ac.name, sc.frame_start, sc.frame_end)
