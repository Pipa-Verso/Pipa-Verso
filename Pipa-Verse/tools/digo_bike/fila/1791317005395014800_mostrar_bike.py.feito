import bpy, math
from mathutils import Euler, Vector
N = bpy.data.objects["Digo_genies"]; bpy.data.objects["Digo_corpo"].hide_set(False)
sc = bpy.context.scene; a = N.animation_data.action
sc.frame_start, sc.frame_end = int(a.frame_range[0]), int(a.frame_range[1]) - 1; sc.frame_set(0)
for w in bpy.context.window_manager.windows:
    for ar in w.screen.areas:
        if ar.type == 'VIEW_3D':
            sp = ar.spaces[0]; sp.overlay.show_bones = False; sp.shading.type = 'MATERIAL'; r3 = sp.region_3d
            r3.view_location = N.matrix_world.translation + Vector((0, -0.2, 0.85))
            r3.view_rotation = Euler((math.radians(72), 0, math.radians(125))).to_quaternion(); r3.view_distance = 2.2
            with bpy.context.temp_override(window=w, area=ar):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("pedalando na tela:", a.name)
