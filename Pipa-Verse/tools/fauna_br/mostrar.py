import bpy, math
from mathutils import Vector, Euler
ARM = globals().get("ARM", "Capivara_rig"); ACAO = globals().get("ACAO", "cap_andar"); COLN = globals().get("COLN", "Capivara_jogo")
arm = bpy.data.objects[ARM]; ac = bpy.data.actions[ACAO]; arm.animation_data.action = ac; arm.hide_set(True); sc = bpy.context.scene
for c in bpy.data.collections: c.hide_viewport = (c.name != COLN)
bpy.data.objects[ARM.replace("_rig", "")].location = (0, 0, 0)
sc.frame_start = 0; sc.frame_end = int(ac.frame_end)
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas if a.type == 'VIEW_3D'), key=lambda a: a.width * a.height); reg = [r for r in area.regions if r.type == 'WINDOW'][0]; sp = area.spaces[0]; r3 = sp.region_3d
r3.view_perspective = 'PERSP'; r3.view_location = Vector((0, 0, globals().get("ALT_V", 0.28))); r3.view_distance = globals().get("DIST_V", 2.0)
r3.view_rotation = Euler((math.radians(80), 0, math.radians(-60))).to_quaternion(); sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = True
with bpy.context.temp_override(window=win, area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
bpy.ops.wm.save_mainfile(); print("tocando", ACAO, sc.frame_start, sc.frame_end)
