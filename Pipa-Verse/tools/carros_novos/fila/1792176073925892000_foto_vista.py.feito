# Foto da janela 3D (modo Material) olhando pela câmera EP_cam
import bpy, os
sc = bpy.context.scene
saida = os.path.join(os.path.dirname(bpy.data.filepath), "..", "..", "tools", "carros_novos", NOME if "NOME" in dir() else "emblema_previa.png")
for w in bpy.context.window_manager.windows:
    for a in w.screen.areas:
        if a.type == "VIEW_3D":
            sp = a.spaces.active
            sp.shading.type = "MATERIAL"
            sp.shading.use_scene_world = True
            sp.overlay.show_overlays = False
            sp.region_3d.view_perspective = "CAMERA"
            reg = [r for r in a.regions if r.type == "WINDOW"][0]
            with bpy.context.temp_override(window=w, area=a, region=reg):
                sc.render.resolution_x = 1200; sc.render.resolution_y = 1200
                bpy.ops.render.opengl(view_context=True)
            bpy.data.images["Render Result"].save_render(os.path.abspath(saida))
            sp.overlay.show_overlays = True
            print("salvo", os.path.abspath(saida))
            break
