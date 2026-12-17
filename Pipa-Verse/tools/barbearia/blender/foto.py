# Fotos do viewport (ao vivo) para a capa da barbearia: bpy.ops.render.opengl(write_still, view_context) no VIEW_3D.
import bpy, math, os
from mathutils import Vector, Euler, Quaternion
FOTOS = r"D:\Pipa Verse\Pipa-Verse\tools\barbearia\fotos"


def area3d():
    for w in bpy.context.window_manager.windows:
        for a in w.screen.areas:
            if a.type == 'VIEW_3D': return w, a
    return None, None


def olhar(alvo, azim, elev, dist, lente=50):
    w, a = area3d(); sp = a.spaces.active; r3 = sp.region_3d
    sp.overlay.show_bones = False; sp.overlay.show_overlays = False
    sp.shading.type = 'SOLID'; sp.shading.light = 'STUDIO'; sp.shading.color_type = 'MATERIAL'
    sp.lens = lente; r3.view_perspective = 'PERSP'
    r3.view_location = Vector(alvo); r3.view_distance = dist
    r3.view_rotation = Euler((math.radians(90 - elev), 0, math.radians(azim)), 'XYZ').to_quaternion()
    return w, a


def foto(nome, alvo, azim, elev, dist, lente=50):
    w, a = olhar(alvo, azim, elev, dist, lente)
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = 1400, 1400
    sc.render.filepath = os.path.join(FOTOS, nome + ".png")
    reg = [r for r in a.regions if r.type == 'WINDOW'][0]
    with bpy.context.temp_override(window=w, area=a, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=True)
    return sc.render.filepath
