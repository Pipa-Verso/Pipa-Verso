# 2B-reu: enquadrar o viewport (o da direita, o maior) e tirar foto do viewport (OpenGL, como o Eduardo vê)
import bpy, math
from mathutils import Vector, Quaternion
def _area():
    ars = [a for a in bpy.context.screen.areas if a.type == 'VIEW_3D']
    return max(ars, key=lambda a: a.width * a.height)
def vista(alvo, direcao, dist, lente=50):
    """câmera do viewport olhando para 'alvo' vindo de 'direcao' (vetor do alvo para o olho)"""
    a = _area(); s = a.spaces[0]; r = s.region_3d
    r.view_perspective = 'PERSP'; s.lens = lente; s.clip_start = 0.005
    r.view_location = Vector(alvo); r.view_distance = dist
    d = Vector(direcao).normalized()
    r.view_rotation = (-d).to_track_quat('-Z', 'Y')
    s.shading.type = 'MATERIAL'
    for x in a.regions: x.tag_redraw()
def foto(caminho, w=900, h=900):
    a = _area(); sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
    sc.render.image_settings.file_format = 'PNG'; sc.render.filepath = caminho
    reg = [x for x in a.regions if x.type == 'WINDOW'][0]
    with bpy.context.temp_override(area=a, region=reg, space_data=a.spaces[0]):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    return caminho
