import bpy
sc = bpy.context.scene; w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]
fp = sc.render.filepath; rx, ry = sc.render.resolution_x, sc.render.resolution_y
sc.render.resolution_x, sc.render.resolution_y = 1000, 760
sc.render.filepath = r"D:\Pipa Verse\Pipa-Verse\production\qa\evidence\pedidos_2026-11-23\p01c_remada\tela_final_blender.png"
with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(write_still=True, view_context=True)
sc.render.filepath = fp; sc.render.resolution_x, sc.render.resolution_y = rx, ry
print(bpy.data.filepath, bpy.data.is_dirty, bpy.data.objects['Genies'].animation_data.action.name, sc.frame_current)
