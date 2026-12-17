# chão de referência (só para a prévia; coleção Previa, fica fora da exportação) e vídeo da tela do Blender
import bpy, bmesh, os
from mathutils import Vector
col = bpy.data.collections.get("Previa") or bpy.data.collections.new("Previa")
if col.name not in bpy.context.scene.collection.children: bpy.context.scene.collection.children.link(col)
if not bpy.data.objects.get("Chao_previa"):
    me = bpy.data.meshes.new("Chao_previa"); bm = bmesh.new(); bmesh.ops.create_grid(bm, x_segments=1, y_segments=1, size=60); bm.to_mesh(me); bm.free()
    m = bpy.data.materials.new("Asfalto_previa"); m.use_nodes = True; m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.08, 0.08, 0.085, 1)
    me.materials.append(m); o = bpy.data.objects.new("Chao_previa", me); col.objects.link(o); o.location = (0, 20, -0.002)
sc = bpy.context.scene
sc.render.resolution_x, sc.render.resolution_y = 1280, 720
sc.render.image_settings.media_type = 'VIDEO'
sc.render.ffmpeg.format = 'MPEG4'; sc.render.ffmpeg.codec = 'H264'; sc.render.ffmpeg.constant_rate_factor = 'MEDIUM'
w = bpy.context.window_manager.windows[0]; a = [x for x in w.screen.areas if x.type == 'VIEW_3D'][0]; r = [x for x in a.regions if x.type == 'WINDOW'][0]
sp = a.spaces.active; sp.shading.type = 'MATERIAL'; sp.overlay.show_overlays = False; rv = sp.region_3d; rv.view_perspective = 'PERSP'; sp.lens = 35
def video(nome, loc, dist, d, f0, f1):
    rv.view_location = Vector(loc); rv.view_distance = dist; rv.view_rotation = Vector(d).normalized().to_track_quat('Z', 'Y')
    sc.frame_start, sc.frame_end = f0, f1
    sc.render.filepath = os.path.join(r"D:\Pipa Verse\Pipa-Verse\tools\carros", nome)
    with bpy.context.temp_override(window=w, area=a, region=r): bpy.ops.render.opengl(animation=True, view_context=True)
video("previa_geral_", (6, 14, 1), 42, (0.5, -0.75, 0.45), 1, 372)
video("previa_roda_fusca_", (-1.2, 12, 0.5), 9, (-0.9, -0.2, 0.25), 60, 230)
sc.frame_start, sc.frame_end = 1, 372; sc.frame_set(1)
print(sorted(f for f in os.listdir(r"D:\Pipa Verse\Pipa-Verse\tools\carros") if f.startswith("previa")))
