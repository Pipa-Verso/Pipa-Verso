import bpy
N = bpy.data.objects["Digo_genies"]
N.hide_set(False)
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            a.spaces[0].overlay.show_bones = False
            with bpy.context.temp_override(window=w, area=a):
                if not bpy.context.screen.is_animation_playing: bpy.ops.screen.animation_play()
print("tocando")
