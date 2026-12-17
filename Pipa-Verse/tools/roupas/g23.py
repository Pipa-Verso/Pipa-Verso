import bpy
sc = bpy.context.scene; sc.render.filepath = r"D:/Pipa Verse/Pipa-Verse/tools/roupas/fotos/g23_tela.png"
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == 'VIEW_3D':
            with bpy.context.temp_override(window=w, area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                bpy.ops.render.opengl(write_still=True, view_context=True)
            break
