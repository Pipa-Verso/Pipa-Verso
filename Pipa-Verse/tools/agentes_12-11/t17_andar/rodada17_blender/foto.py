# foto do viewport (OpenGL) pela câmera de lado: FOTO_ARGS = (acao, quadro, arquivo, vista)
import bpy, math
from mathutils import Vector
sc = bpy.context.scene
def foto(acao, f, arq, vista='lado', alvo=None, dist=2.6, alt=None, res=(900, 700)):
    g = bpy.data.objects['Genies']; g.animation_data.action = bpy.data.actions[acao]; sc.frame_set(f)
    cam = bpy.data.objects.get('Cam_foto')
    if cam is None:
        cd = bpy.data.cameras.new('Cam_foto'); cam = bpy.data.objects.new('Cam_foto', cd); sc.collection.objects.link(cam)
    cam.data.lens = 50
    W = g.matrix_world; h = W @ g.pose.bones['Hips'].head
    alvo = Vector(alvo) if alvo else Vector((h.x, h.y, max(0.35, h.z * 0.6)))
    d = {'lado': Vector((1, 0, 0)), 'frente': Vector((0, -1, 0)), 'diag': Vector((0.7, -0.7, 0)).normalized(), 'tras': Vector((0, 1, 0)), 'lado_e': Vector((-1, 0, 0))}[vista]
    pos = alvo + d * dist; pos.z = alt if alt is not None else alvo.z + 0.15
    cam.location = pos; cam.rotation_euler = (alvo - pos).to_track_quat('-Z', 'Y').to_euler()
    sc.camera = cam; sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = arq
    for a in bpy.context.screen.areas:
        if a.type == 'VIEW_3D':
            with bpy.context.temp_override(area=a, region=[r for r in a.regions if r.type == 'WINDOW'][0]):
                a.spaces[0].region_3d.view_perspective = 'CAMERA'
                bpy.ops.render.opengl(write_still=True, view_context=True)
            break
    return arq
