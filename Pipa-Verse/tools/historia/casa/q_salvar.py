import bpy
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            s = a.spaces[0]; s.overlay.show_relationship_lines = False; s.overlay.show_extras = False
bpy.ops.wm.save_mainfile(); print("salvo")
