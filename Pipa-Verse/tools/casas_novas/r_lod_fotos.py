# Fotos da comparação de LOD (A perto | B longe atual | C longe nova), câmera CAM_foto, contexto de uma área 3D.
import bpy, os
from mathutils import Vector
R = r"D:\Pipa Verse\Pipa-Verse"
FOTOS = os.path.join(R, "tools", "casas_novas", "fotos_lod")
DX = 22.0
cena = bpy.context.scene; cam = cena.objects["CAM_foto"]
win = bpy.context.window_manager.windows[0]
area = max((a for a in win.screen.areas), key=lambda a: a.width * a.height)
area.type = 'VIEW_3D'
reg = [r for r in area.regions if r.type == 'WINDOW'][0]


def foto(nome, pos, alvo):
    cam.location = pos
    cam.rotation_euler = (Vector(alvo) - Vector(pos)).to_track_quat('-Z', 'Y').to_euler()
    cena.render.filepath = os.path.join(FOTOS, nome + ".png")
    with bpy.context.temp_override(window=win, area=area, region=reg):
        bpy.ops.render.opengl(write_still=True, view_context=False)


centro = Vector((DX, 0, 3))
foto("lod_frente_alto", centro + Vector((0, -55, 38)), centro)
foto("lod_fundos_alto", centro + Vector((0, 55, 38)), centro)
foto("lod_lado_alto", centro + Vector((60, -30, 40)), centro)
sp = area.spaces[0]; sp.shading.type = 'SOLID'; sp.shading.color_type = 'TEXTURE'
with bpy.context.temp_override(window=win, area=area, region=reg):
    bpy.ops.view3d.view_all()
print("fotos em", FOTOS)
