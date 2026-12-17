import bpy, math
arm = bpy.data.objects['Genies']; sc = bpy.context.scene; P = arm.pose.bones
arm.animation_data.action = bpy.data.actions['gesto_apontar']
sc.frame_start, sc.frame_end = 0, 119; sc.frame_set(0)
area = next(a for w in bpy.context.window_manager.windows for a in w.screen.areas if a.type == 'VIEW_3D')
sp = area.spaces.active; rv = sp.region_3d
sp.shading.type = 'SOLID'; sp.overlay.show_overlays = True
fwd = (arm.matrix_world.to_3x3() @ (P['RightToeBase'].head - P['RightFoot'].head)); fwd.z = 0; fwd.normalize()
from mathutils import Quaternion
d = Quaternion((0, 0, 1), math.radians(30)) @ fwd
rv.view_perspective = 'PERSP'; rv.view_distance = 2.6; rv.view_location = arm.matrix_world @ P['Spine2'].head
rv.view_rotation = (-d).to_track_quat('-Z', 'Y')
for o in bpy.context.selected_objects: o.select_set(False)
bpy.ops.wm.save_mainfile()
reg = next(r for r in area.regions if r.type == 'WINDOW')
with bpy.context.temp_override(window=bpy.context.window_manager.windows[0], area=area, region=reg):
    if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando gesto_apontar")
