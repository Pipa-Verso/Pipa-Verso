import bpy, os
from mathutils import Vector
ACAO = globals().get("ACAO", "xl_remar"); QS = globals().get("QS", (0, 10, 20, 30))
G = bpy.data.objects['Genies']; SK = bpy.data.objects['Skate']; sc = bpy.context.scene
G.animation_data.action = bpy.data.actions[ACAO]; SK.animation_data.action = bpy.data.actions[ACAO + '_skate']
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'SOLID'; sc.render.resolution_x, sc.render.resolution_y = 560, 640
PASTA = r"D:\Pipa Verse\Pipa-Verse\tools\skate_anim\fotos"
for q in QS:
    sc.frame_set(q); bpy.context.view_layer.update(); c = G.matrix_world @ G.pose.bones['Hips'].head; c.z -= 0.25
    for nome, dv in (('lado', Vector((1, 0, 0.12))), ('frente', Vector((0, -1, 0.1))), ('tres', Vector((0.8, -0.8, 0.35)))):
        rv.view_location = c; rv.view_distance = 2.6; rv.view_perspective = 'PERSP'; rv.view_rotation = dv.normalized().to_track_quat('Z', 'Y')
        with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
        bpy.data.images['Render Result'].save_render(os.path.join(PASTA, f"{ACAO}_{nome}_{q:02d}.png"))
sp.overlay.show_overlays = True; print("fotos ok")
