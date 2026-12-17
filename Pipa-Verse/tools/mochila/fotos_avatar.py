# Fotos do avatar com a mochila (lado, trás, 3/4) em tools/mochila/av_<vista>.png
import bpy
from mathutils import Vector
sc = bpy.context.scene; G = bpy.data.objects["Genies"]
w = bpy.context.window_manager.windows[0]; area = [a for a in w.screen.areas if a.type == 'VIEW_3D'][0]; sp = area.spaces.active; rv = sp.region_3d
sp.overlay.show_overlays = False; sp.shading.type = 'MATERIAL'
sc.render.resolution_x, sc.render.resolution_y = 520, 640
alvo = G.matrix_world @ G.pose.bones["Spine2"].head
for nome, d in (("lado", Vector((1, 0.15, 0.05))), ("tras", Vector((0.25, 1, 0.15))), ("frente", Vector((0.3, -1, 0.1))), ("cima", Vector((0.35, 0.5, 1.0)))):
    rv.view_location = alvo; rv.view_distance = 1.3; rv.view_perspective = 'PERSP'
    rv.view_rotation = d.normalized().to_track_quat('Z', 'Y')
    with bpy.context.temp_override(window=w, area=area): bpy.ops.render.opengl(view_context=True)
    bpy.data.images["Render Result"].save_render(r"D:\Pipa Verse\Pipa-Verse\tools\mochila\av_%s.png" % nome)
sp.overlay.show_overlays = True
rv.view_location = alvo; rv.view_distance = 1.6; rv.view_rotation = Vector((0.6, 1, 0.25)).normalized().to_track_quat('Z', 'Y')
