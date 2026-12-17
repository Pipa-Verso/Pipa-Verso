# Fotos para conferência (render OpenGL da câmera "Cam_foto", Workbench com textura). Uso:
#   g = {}; exec(open(ARQ).read(), g); g["foto"](caminho, alvo=Vector, dist=1.2, az=90, el=10, lente=50, quadro=None, mostrar=[objs])
import bpy, math
from mathutils import Vector, Matrix
sc = bpy.context.scene
def preparar():
    sc.render.engine = 'BLENDER_WORKBENCH'
    sh = sc.display.shading; sh.light = 'STUDIO'; sh.color_type = 'TEXTURE'; sh.show_shadows = False; sh.show_cavity = False
    sc.render.resolution_x = 1280; sc.render.resolution_y = 960; sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    if "Chao_ref" not in bpy.data.objects:
        me = bpy.data.meshes.new("Chao_ref"); s = 30
        me.from_pydata([(-s, -s, 0), (s, -s, 0), (s, s, 0), (-s, s, 0)], [], [(0, 1, 2, 3)])
        ob = bpy.data.objects.new("Chao_ref", me); sc.collection.objects.link(ob)
        m = bpy.data.materials.new("Chao_ref_mat"); m.diffuse_color = (0.55, 0.55, 0.52, 1); me.materials.append(m)
        ob.hide_select = True
    cam = bpy.data.objects.get("Cam_foto")
    if cam is None:
        cam = bpy.data.objects.new("Cam_foto", bpy.data.cameras.new("Cam_foto")); sc.collection.objects.link(cam)
    sc.camera = cam
    return cam
def foto(caminho, alvo, dist=1.2, az=90.0, el=10.0, lente=50.0, quadro=None, clip=0.01):
    cam = preparar(); cam.data.lens = lente; cam.data.clip_start = clip
    if quadro is not None: sc.frame_set(int(quadro))
    a, e = math.radians(az), math.radians(el)
    d = Vector((math.cos(e) * math.cos(a), math.cos(e) * math.sin(a), math.sin(e)))
    cam.location = alvo + d * dist
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    bpy.context.view_layer.update()
    sc.render.filepath = caminho
    bpy.ops.render.opengl(write_still=True, view_context=False)
    return caminho
